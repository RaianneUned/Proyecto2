using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;
using Proyecto2.Models;
using Proyecto2.Api.Services;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ManageEstudiantes)]
public class EstudiantesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EstudiantesController> _logger;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditLogger _auditLogger;

    public EstudiantesController(
        ApplicationDbContext context,
        ILogger<EstudiantesController> logger,
        IPasswordHasher passwordHasher,
        IAuditLogger auditLogger)
    {
        _context = context;
        _logger = logger;
        _passwordHasher = passwordHasher;
        _auditLogger = auditLogger;
    }

    [HttpGet("cuatrimestres")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CuatrimestreOptionDto>>>> GetCuatrimestres()
    {
        var cuatrimestres = await _context.Cuatrimestres
            .AsNoTracking()
            .Include(c => c.Cursos)
            .OrderByDescending(c => c.Anio)
            .ThenBy(c => c.Nombre)
            .Select(c => new CuatrimestreOptionDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Anio = c.Anio,
                Cursos = c.Cursos
                    .OrderBy(course => course.Nombre)
                    .Select(course => new CursoOptionForFormDto
                    {
                        Id = course.Id,
                        Codigo = course.Codigo,
                        Nombre = course.Nombre
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CuatrimestreOptionDto>>
        {
            Success = true,
            Data = cuatrimestres
        });
    }

    [HttpGet("cuatrimestres/{cuatrimestreId:guid}/cursos")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CursoOptionForFormDto>>>> GetCursos(Guid cuatrimestreId)
    {
        var cursos = await _context.Cursos
            .AsNoTracking()
            .Where(c => c.CuatrimestreId == cuatrimestreId)
            .OrderBy(c => c.Nombre)
            .Select(c => new CursoOptionForFormDto
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Nombre = c.Nombre
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CursoOptionForFormDto>>
        {
            Success = true,
            Data = cursos
        });
    }

    [HttpPost]
    public async Task<IActionResult> CrearEstudiante([FromBody] EstudianteCreateRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                ?? "Los datos enviados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        var cuatrimestreId = request.CuatrimestreId!.Value;
        var cuatrimestre = await _context.Cuatrimestres
            .Include(c => c.Cursos)
            .SingleOrDefaultAsync(c => c.Id == cuatrimestreId);

        if (cuatrimestre is null)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El cuatrimestre seleccionado no existe." });
        }

        var selectedCourses = request.CursoIds.Distinct().ToList();
        var validCourseIds = cuatrimestre.Cursos.Select(c => c.Id).ToHashSet();
        if (!selectedCourses.All(id => validCourseIds.Contains(id)))
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Uno o más cursos no pertenecen al cuatrimestre." });
        }

        if (await _context.Estudiantes.AnyAsync(e => e.Identificacion == request.Identificacion))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un estudiante con esa identificación." });
        }

        if (await _context.Estudiantes.AnyAsync(e => e.Email == request.Email))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un estudiante con ese correo electrónico." });
        }

        var estudiante = new Estudiante
        {
            Nombre = request.Nombre.Trim(),
            Apellidos = request.Apellidos.Trim(),
            Identificacion = request.Identificacion.Trim(),
            FechaNacimiento = request.FechaNacimiento!.Value,
            Provincia = request.Provincia.Trim(),
            Canton = request.Canton.Trim(),
            Distrito = request.Distrito.Trim(),
            Email = request.Email.Trim(),
            CuatrimestreId = cuatrimestreId
        };

        foreach (var courseId in selectedCourses)
        {
            estudiante.EstudianteCursos.Add(new EstudianteCurso
            {
                CursoId = courseId
            });
        }

        _context.Estudiantes.Add(estudiante);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Error al guardar el estudiante {Identificacion}", estudiante.Identificacion);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ApiResponse { Success = false, Message = "No fue posible registrar al estudiante. Intenta nuevamente." });
        }

        var credenciales = await CrearUsuarioEstudianteAsync(estudiante);

        await _auditLogger.LogAsync("Estudiantes", "Crear",
            $"Registró al estudiante {estudiante.Nombre} {estudiante.Apellidos} ({estudiante.Identificacion})");

        return Ok(new ApiResponse<StudentCredentialResponse>
        {
            Success = true,
            Message = "Estudiante registrado correctamente.",
            Data = credenciales
        });
    }

    private async Task<StudentCredentialResponse?> CrearUsuarioEstudianteAsync(Estudiante estudiante)
    {
        var existingUser = await _context.Docentes
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.EstudianteId == estudiante.Id);

        if (existingUser is not null)
        {
            return null;
        }

        var baseUserName = NormalizarUserName(estudiante.Identificacion);
        if (string.IsNullOrWhiteSpace(baseUserName))
        {
            var emailPrefix = estudiante.Email?.Split('@').FirstOrDefault();
            baseUserName = NormalizarUserName(emailPrefix ?? $"est{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}");
        }

        var userName = baseUserName;
        var suffix = 1;

        while (await _context.Docentes.AnyAsync(d => d.UserName == userName))
        {
            userName = $"{baseUserName}{suffix++}";
        }

        var temporaryPassword = GenerarContrasenaTemporal();

        var usuario = new Docente
        {
            UserName = userName,
            Email = estudiante.Email,
            PasswordHash = _passwordHasher.HashPassword(temporaryPassword),
            MustChangePassword = true,
            EstudianteId = estudiante.Id,
            FailedAttempts = 0,
            LockoutEndUtc = null
        };

        var rolesEstudiante = await _context.Roles
            .Where(r => r.Name == "Estudiante" || r.Name == "Consulta Historial")
            .ToListAsync();

        if (!rolesEstudiante.Any())
        {
            _logger.LogWarning("No se encontraron los roles base para estudiantes al registrar {Identificacion}", estudiante.Identificacion);
        }
        else
        {
            foreach (var role in rolesEstudiante)
            {
                usuario.DocenteRoles.Add(new DocenteRole
                {
                    RoleId = role.Id
                });
            }
        }

        _context.Docentes.Add(usuario);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Usuario estudiantil {UserName} creado para {Identificacion}", userName, estudiante.Identificacion);

        return new StudentCredentialResponse
        {
            UserName = userName,
            TemporaryPassword = temporaryPassword
        };
    }

    private static string NormalizarUserName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var filtered = new string(value.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        return string.IsNullOrWhiteSpace(filtered) ? string.Empty : filtered;
    }

    private static string GenerarContrasenaTemporal() => "123456";
}

public class CuatrimestreOptionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public List<CursoOptionForFormDto> Cursos { get; set; } = new();
}

public class CursoOptionForFormDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public class EstudianteCreateRequest
{
    [Required]
    [StringLength(50)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Apellidos { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Identificacion { get; set; } = string.Empty;

    [Required]
    public DateOnly? FechaNacimiento { get; set; }

    [Required]
    [StringLength(60)]
    public string Provincia { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Canton { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Distrito { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public Guid? CuatrimestreId { get; set; }

    [MinLength(1, ErrorMessage = "Debes seleccionar al menos un curso.")]
    public List<Guid> CursoIds { get; set; } = new();
}

public class StudentCredentialResponse
{
    public string UserName { get; set; } = string.Empty;
    public string TemporaryPassword { get; set; } = string.Empty;
}
