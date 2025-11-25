using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ViewHistorial)]
public class HistorialController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public HistorialController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("estudiantes")]
    public async Task<ActionResult<ApiResponse<IEnumerable<EstudianteBusquedaItem>>>> BuscarEstudiantes([FromQuery] string term)
    {
        if (!UsuarioPuedeConsultarOtros())
        {
            return Forbid();
        }

        term = (term ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(term))
        {
            return Ok(new ApiResponse<IEnumerable<EstudianteBusquedaItem>>
            {
                Success = true,
                Data = Array.Empty<EstudianteBusquedaItem>()
            });
        }

        var pattern = $"%{term}%";

        var estudiantes = await _context.Estudiantes
            .AsNoTracking()
            .Where(e =>
                EF.Functions.Like(e.Nombre, pattern) ||
                EF.Functions.Like(e.Apellidos, pattern) ||
                EF.Functions.Like(e.Identificacion, pattern))
            .OrderBy(e => e.Apellidos)
            .ThenBy(e => e.Nombre)
            .Take(15)
            .Select(e => new EstudianteBusquedaItem(
                e.Id,
                $"{e.Nombre} {e.Apellidos}",
                e.Identificacion,
                e.Email))
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<EstudianteBusquedaItem>> { Success = true, Data = estudiantes });
    }

    [HttpGet("estudiantes/{estudianteId:guid}")]
    public async Task<IActionResult> ObtenerHistorial(Guid estudianteId)
    {
        if (estudianteId == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Debes enviar un estudiante válido." });
        }

        var estudiante = await _context.Estudiantes
            .AsNoTracking()
            .Where(e => e.Id == estudianteId)
            .Select(e => new
            {
                e.Id,
                Nombre = $"{e.Nombre} {e.Apellidos}",
                e.Identificacion,
                e.Email
            })
            .SingleOrDefaultAsync();

        if (estudiante is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El estudiante solicitado no existe." });
        }

        var studentClaim = User.FindFirstValue(CustomClaimTypes.StudentId);
        if (!UsuarioPuedeConsultarOtros())
        {
            if (string.IsNullOrWhiteSpace(studentClaim) ||
                !Guid.TryParse(studentClaim, out var studentId) ||
                studentId != estudianteId)
            {
                return Forbid();
            }
        }

        var evaluaciones = await _context.Evaluaciones
            .AsNoTracking()
            .Where(ev => ev.EstudianteId == estudianteId)
            .Select(ev => new
            {
                ev.CuatrimestreId,
                CuatrimestreNombre = ev.Cuatrimestre!.Nombre,
                ev.Cuatrimestre.Anio,
                ev.CursoId,
                CursoCodigo = ev.Curso!.Codigo,
                CursoNombre = ev.Curso.Nombre,
                ev.Nota,
                ev.Estado,
                ev.RegistradaEnUtc
            })
            .ToListAsync();

        evaluaciones = evaluaciones
            .OrderBy(ev => ev.RegistradaEnUtc)
            .ToList();

        var cuatrimestres = evaluaciones
            .GroupBy(ev => new { ev.CuatrimestreId, ev.CuatrimestreNombre, ev.Anio })
            .OrderBy(g => g.Key.Anio)
            .ThenBy(g => g.Key.CuatrimestreNombre)
            .Select(g => new HistorialCuatrimestreDto
            {
                CuatrimestreId = g.Key.CuatrimestreId,
                Nombre = g.Key.CuatrimestreNombre,
                Anio = g.Key.Anio,
                Cursos = g.OrderBy(c => c.CursoNombre)
                    .Select(c => new HistorialCursoDto
                    {
                        CursoId = c.CursoId,
                        Codigo = c.CursoCodigo,
                        Nombre = c.CursoNombre,
                        Nota = c.Nota,
                        Estado = c.Estado,
                        FechaRegistro = c.RegistradaEnUtc
                    })
                    .ToList()
            })
            .ToList();

        var chartPoints = cuatrimestres
            .Select(ct =>
            {
                var notas = ct.Cursos.Where(c => c.Nota.HasValue).Select(c => c.Nota!.Value).ToList();
                var promedio = notas.Count == 0 ? 0m : Math.Round(notas.Average(), 2, MidpointRounding.AwayFromZero);
                return new HistorialChartPointApiDto
                {
                    Label = $"{ct.Nombre} {ct.Anio}",
                    Promedio = promedio
                };
            })
            .ToList();

        var dto = new HistorialEstudianteApiDto
        {
            EstudianteId = estudiante.Id,
            NombreCompleto = estudiante.Nombre,
            Identificacion = estudiante.Identificacion,
            Email = estudiante.Email,
            Cuatrimestres = cuatrimestres
        };

        return Ok(new ApiResponse<HistorialResponse>
        {
            Success = true,
            Data = new HistorialResponse
            {
                Estudiante = dto,
                Chart = chartPoints
            }
        });
    }

    private bool UsuarioPuedeConsultarOtros()
    {
        return User.HasClaim(CustomClaimTypes.Permission, PermissionCodes.ManageEstudiantes)
               || User.HasClaim(CustomClaimTypes.Permission, PermissionCodes.ManageEvaluaciones)
               || User.HasClaim(CustomClaimTypes.Permission, PermissionCodes.ManageUsers)
               || User.HasClaim(ClaimTypes.Role, "Administrador")
               || User.HasClaim(ClaimTypes.Role, "Docente");
    }
}

public class HistorialCuatrimestreDto
{
    public Guid CuatrimestreId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public List<HistorialCursoDto> Cursos { get; set; } = new();
}

public class HistorialCursoDto
{
    public Guid CursoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public decimal? Nota { get; set; }
    public string Estado { get; set; } = string.Empty;
    public DateTimeOffset FechaRegistro { get; set; }
}

public class HistorialChartPointApiDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Promedio { get; set; }
}

public class HistorialEstudianteApiDto
{
    public Guid EstudianteId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<HistorialCuatrimestreDto> Cuatrimestres { get; set; } = new();
}

public class HistorialResponse
{
    public HistorialEstudianteApiDto Estudiante { get; set; } = default!;
    public List<HistorialChartPointApiDto> Chart { get; set; } = new();
}
