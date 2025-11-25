using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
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
[Authorize(Policy = PermissionCodes.ManageCursos)]
public class CursosController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IAuditLogger _auditLogger;
    private readonly ILogger<CursosController> _logger;

    public CursosController(
        ApplicationDbContext context,
        IAuditLogger auditLogger,
        ILogger<CursosController> logger)
    {
        _context = context;
        _auditLogger = auditLogger;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CursoListItemDto>>> GetCursos()
    {
        var cursos = await _context.Cursos
            .AsNoTracking()
            .Include(c => c.Cuatrimestre)
            .Include(c => c.DocentesAsignados)
                .ThenInclude(cd => cd.Docente)
            .Include(c => c.Horarios)
            .OrderByDescending(c => c.CreadoEnUtc)
            .Select(c => new CursoListItemDto
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Nombre = c.Nombre,
                Cuatrimestre = c.Cuatrimestre == null
                    ? "Sin cuatrimestre"
                    : $"{c.Cuatrimestre.Nombre} {c.Cuatrimestre.Anio}",
                Creditos = c.Creditos,
                TieneEstudiantes = c.EstudianteCursos.Any(),
                Horarios = c.Horarios
                    .OrderBy(h => h.Dia)
                    .ThenBy(h => h.HoraInicio)
                    .Select(h => new CursoHorarioResponse
                    {
                        Dia = h.Dia,
                        HoraInicio = h.HoraInicio,
                        HoraFin = h.HoraFin
                    })
                    .ToList(),
                DocentesAsignados = c.DocentesAsignados
                    .Select(cd => cd.Docente!.UserName)
                    .OrderBy(n => n)
                    .ToList()
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CursoListItemDto>>
        {
            Success = true,
            Data = cursos
        });
    }

    [HttpGet("cuatrimestres")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CursoCuatrimestreDto>>>> GetCuatrimestres()
    {
        var cuatrimestres = await _context.Cuatrimestres
            .AsNoTracking()
            .OrderByDescending(c => c.Anio)
            .ThenBy(c => c.Nombre)
            .Select(c => new CursoCuatrimestreDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Anio = c.Anio
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CursoCuatrimestreDto>>
        {
            Success = true,
            Data = cuatrimestres
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CursoDetailDto>> GetCurso(Guid id)
    {
        var curso = await _context.Cursos
            .AsNoTracking()
            .Include(c => c.Horarios)
            .SingleOrDefaultAsync(c => c.Id == id);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso solicitado no existe." });
        }

        var tieneEstudiantes = await _context.EstudianteCursos.AnyAsync(ec => ec.CursoId == id);

        var detail = new CursoDetailDto
        {
            Id = curso.Id,
            Codigo = curso.Codigo,
            Nombre = curso.Nombre,
            Descripcion = curso.Descripcion,
            Creditos = curso.Creditos,
            CuatrimestreId = curso.CuatrimestreId,
            TieneEstudiantes = tieneEstudiantes,
            Horarios = curso.Horarios
                .OrderBy(h => h.Dia)
                .ThenBy(h => h.HoraInicio)
                .Select(h => new CursoHorarioResponse
                {
                    Dia = h.Dia,
                    HoraInicio = h.HoraInicio,
                    HoraFin = h.HoraFin
                })
                .ToList()
        };

        return Ok(new ApiResponse<CursoDetailDto> { Success = true, Data = detail });
    }

    [HttpPost]
    public async Task<IActionResult> CreateCurso([FromBody] CursoCreateRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos enviados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        request.Codigo = (request.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        request.Nombre = (request.Nombre ?? string.Empty).Trim();
        request.Descripcion = (request.Descripcion ?? string.Empty).Trim();

        if (!await _context.Cuatrimestres.AnyAsync(c => c.Id == request.CuatrimestreId))
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El cuatrimestre seleccionado no existe." });
        }

        if (await _context.Cursos.AnyAsync(c => c.Codigo == request.Codigo))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un curso con ese código." });
        }

        var (okHorarios, errorHorarios, horariosValidos) = ValidarHorarios(request.Horarios);
        if (!okHorarios)
        {
            return BadRequest(new ApiResponse { Success = false, Message = errorHorarios });
        }

        var curso = new Curso
        {
            Codigo = request.Codigo,
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Creditos = request.Creditos,
            CuatrimestreId = request.CuatrimestreId,
            CreadoEnUtc = DateTimeOffset.UtcNow,
            CreadoPorId = ObtenerUsuarioActual()
        };

        foreach (var horario in horariosValidos)
        {
            curso.Horarios.Add(new CursoHorario
            {
                Dia = horario.Dia!.Value,
                HoraInicio = horario.HoraInicio!.Value,
                HoraFin = horario.HoraFin!.Value
            });
        }

        _context.Cursos.Add(curso);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Curso {Codigo} creado vía API.", curso.Codigo);
        await _auditLogger.LogAsync("Cursos", "Crear", $"Curso {curso.Codigo} - {curso.Nombre}");

        return CreatedAtAction(nameof(GetCurso), new { id = curso.Id }, new ApiResponse<CursoDetailDto>
        {
            Success = true,
            Data = new CursoDetailDto
            {
                Id = curso.Id,
                Codigo = curso.Codigo,
                Nombre = curso.Nombre,
                Descripcion = curso.Descripcion,
                Creditos = curso.Creditos,
                CuatrimestreId = curso.CuatrimestreId,
                TieneEstudiantes = false,
                Horarios = curso.Horarios.Select(h => new CursoHorarioResponse
                {
                    Dia = h.Dia,
                    HoraInicio = h.HoraInicio,
                    HoraFin = h.HoraFin
                }).ToList()
            },
            Message = "Curso creado correctamente."
        });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCurso(Guid id, [FromBody] CursoEditRequest request)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El identificador de curso es requerido." });
        }

        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos enviados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        var curso = await _context.Cursos
            .Include(c => c.Horarios)
            .Include(c => c.EstudianteCursos)
            .SingleOrDefaultAsync(c => c.Id == id);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso especificado no existe." });
        }

        request.Codigo = (request.Codigo ?? string.Empty).Trim().ToUpperInvariant();
        request.Nombre = (request.Nombre ?? string.Empty).Trim();
        request.Descripcion = (request.Descripcion ?? string.Empty).Trim();

        if (!await _context.Cuatrimestres.AnyAsync(c => c.Id == request.CuatrimestreId))
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El cuatrimestre seleccionado no existe." });
        }

        var codigoEnUso = await _context.Cursos.AnyAsync(c =>
            c.Codigo == request.Codigo && c.Id != id);
        if (codigoEnUso)
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un curso con ese código." });
        }

        var tieneEstudiantes = curso.EstudianteCursos.Any();
        if (tieneEstudiantes && !string.Equals(curso.Codigo, request.Codigo, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new ApiResponse
            {
                Success = false,
                Message = "No puedes cambiar el código de un curso con estudiantes inscritos."
            });
        }

        var (okHorarios, errorHorarios, horariosValidos) = ValidarHorarios(request.Horarios);
        if (!okHorarios)
        {
            return BadRequest(new ApiResponse { Success = false, Message = errorHorarios });
        }

        curso.Nombre = request.Nombre;
        curso.Descripcion = request.Descripcion;
        curso.Creditos = request.Creditos;
        curso.CuatrimestreId = request.CuatrimestreId;

        if (!tieneEstudiantes)
        {
            curso.Codigo = request.Codigo;
        }

        _context.CursoHorarios.RemoveRange(curso.Horarios);
        foreach (var horario in horariosValidos)
        {
            _context.CursoHorarios.Add(new CursoHorario
            {
                CursoId = curso.Id,
                Dia = horario.Dia!.Value,
                HoraInicio = horario.HoraInicio!.Value,
                HoraFin = horario.HoraFin!.Value
            });
        }

        curso.ActualizadoEnUtc = DateTimeOffset.UtcNow;
        curso.ActualizadoPorId = ObtenerUsuarioActual();

        await _context.SaveChangesAsync();

        _logger.LogInformation("Curso {Codigo} actualizado vía API.", curso.Codigo);
        await _auditLogger.LogAsync("Cursos", "Editar", $"Curso {curso.Codigo} - {curso.Nombre}");

        return Ok(new ApiResponse { Success = true, Message = "Curso actualizado correctamente." });
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCurso(Guid id)
    {
        var curso = await _context.Cursos
            .Include(c => c.EstudianteCursos)
            .SingleOrDefaultAsync(c => c.Id == id);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso especificado no existe." });
        }

        if (curso.EstudianteCursos.Any())
        {
            return BadRequest(new ApiResponse { Success = false, Message = "No puedes eliminar un curso con estudiantes inscritos." });
        }

        _context.Cursos.Remove(curso);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Curso {Codigo} eliminado vía API.", curso.Codigo);
        await _auditLogger.LogAsync("Cursos", "Eliminar", $"Curso {curso.Codigo} - {curso.Nombre}");

        return Ok(new ApiResponse { Success = true, Message = "Curso eliminado correctamente." });
    }

    [HttpGet("gestion")]
    public async Task<IActionResult> GetGestion([FromQuery] Guid? cursoId = null)
    {
        var cursos = await _context.Cursos
            .AsNoTracking()
            .OrderBy(c => c.Nombre)
            .Select(c => new CursoOptionDto
            {
                Id = c.Id,
                Texto = $"{c.Codigo} - {c.Nombre}"
            })
            .ToListAsync();

        if (cursos.Count == 0)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Debes registrar un curso antes de administrar asignaciones." });
        }

        var cursoSeleccionadoId = cursoId ?? cursos.First().Id;

        var curso = await _context.Cursos
            .AsNoTracking()
            .Include(c => c.DocentesAsignados)
                .ThenInclude(cd => cd.Docente)
            .SingleOrDefaultAsync(c => c.Id == cursoSeleccionadoId);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso seleccionado no existe." });
        }

        var docentes = await _context.Docentes
            .AsNoTracking()
            .OrderBy(d => d.UserName)
            .Select(d => new DocenteOptionDto
            {
                Id = d.Id,
                Nombre = string.IsNullOrWhiteSpace(d.Email) ? d.UserName : $"{d.UserName} ({d.Email})"
            })
            .ToListAsync();

        var response = new CursoGestionResponse
        {
            Cursos = cursos,
            CursoSeleccionado = cursoSeleccionadoId,
            DocentesAsignados = curso.DocentesAsignados
                .Select(cd => new CursoDocenteItemDto
                {
                    DocenteId = cd.DocenteId,
                    Nombre = cd.Docente?.UserName ?? "Usuario",
                    Email = cd.Docente?.Email
                })
                .OrderBy(d => d.Nombre)
                .ToList(),
            DocentesDisponibles = docentes
        };

        return Ok(new ApiResponse<CursoGestionResponse> { Success = true, Data = response });
    }

    [HttpPost("{cursoId:guid}/docentes")]
    public async Task<IActionResult> AsignarDocente(Guid cursoId, [FromBody] AsignarDocenteRequest request)
    {
        if (cursoId == Guid.Empty || request.DocenteId == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Selecciona un curso y un docente válidos." });
        }

        var curso = await _context.Cursos
            .Include(c => c.Horarios)
            .SingleOrDefaultAsync(c => c.Id == cursoId);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso no existe." });
        }

        if (!curso.Horarios.Any())
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Debes agregar al menos un horario antes de asignar docentes." });
        }

        var docente = await _context.Docentes.SingleOrDefaultAsync(d => d.Id == request.DocenteId);
        if (docente is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El docente seleccionado no existe." });
        }

        var asignado = await _context.CursoDocentes.AnyAsync(cd => cd.CursoId == cursoId && cd.DocenteId == request.DocenteId);
        if (asignado)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El docente ya está asignado a este curso." });
        }

        var conflictosIds = await _context.CursoDocentes
            .Where(cd => cd.DocenteId == request.DocenteId)
            .Select(cd => cd.CursoId)
            .ToListAsync();

        if (conflictosIds.Any())
        {
            var horariosDocente = await _context.CursoHorarios
                .Where(h => conflictosIds.Contains(h.CursoId))
                .ToListAsync();

            var tieneConflicto = horariosDocente.Any(h =>
                curso.Horarios.Any(ch =>
                    h.Dia == ch.Dia &&
                    ((ch.HoraInicio >= h.HoraInicio && ch.HoraInicio < h.HoraFin) ||
                     (ch.HoraFin > h.HoraInicio && ch.HoraFin <= h.HoraFin))));

            if (tieneConflicto)
            {
                return BadRequest(new ApiResponse { Success = false, Message = "El docente tiene conflicto de horario con otro curso." });
            }
        }

        _context.CursoDocentes.Add(new CursoDocente
        {
            CursoId = cursoId,
            DocenteId = request.DocenteId,
            AsignadoPorId = ObtenerUsuarioActual()
        });

        await _context.SaveChangesAsync();
        await _auditLogger.LogAsync("Cursos", "Asignar docente", $"Docente {docente.UserName} asignado al curso {curso.Codigo}");

        return Ok(new ApiResponse { Success = true, Message = "Docente asignado correctamente." });
    }

    [HttpDelete("{cursoId:guid}/docentes/{docenteId:guid}")]
    public async Task<IActionResult> QuitarDocente(Guid cursoId, Guid docenteId)
    {
        if (cursoId == Guid.Empty || docenteId == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Selecciona un curso y docente válidos." });
        }

        var asignacion = await _context.CursoDocentes.SingleOrDefaultAsync(cd => cd.CursoId == cursoId && cd.DocenteId == docenteId);
        if (asignacion is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "La asignación seleccionada no existe." });
        }

        var docente = await _context.Docentes
            .AsNoTracking()
            .SingleOrDefaultAsync(d => d.Id == docenteId);

        _context.CursoDocentes.Remove(asignacion);
        await _context.SaveChangesAsync();

        await _auditLogger.LogAsync("Cursos", "Quitar docente", docente is null
            ? $"Docente removido del curso {cursoId}"
            : $"Docente {docente.UserName} removido del curso {cursoId}");

        return Ok(new ApiResponse { Success = true, Message = "Docente eliminado del curso." });
    }

    private (bool Success, string? Message, List<CursoHorarioRequest> Horarios) ValidarHorarios(List<CursoHorarioRequest>? horarios)
    {
        var list = new List<CursoHorarioRequest>();
        if (horarios is null || horarios.Count == 0)
        {
            return (false, "Agrega al menos un horario válido.", list);
        }

        foreach (var horario in horarios)
        {
            if (horario is null)
            {
                continue;
            }

            var tieneDatos = horario.Dia.HasValue || horario.HoraInicio.HasValue || horario.HoraFin.HasValue;
            if (!tieneDatos)
            {
                continue;
            }

            if (!horario.Dia.HasValue || !horario.HoraInicio.HasValue || !horario.HoraFin.HasValue)
            {
                return (false, "Completa todos los campos de cada horario agregado.", list);
            }

            if (horario.HoraInicio >= horario.HoraFin)
            {
                return (false, "La hora de inicio debe ser menor a la hora de fin.", list);
            }

            list.Add(new CursoHorarioRequest
            {
                Dia = horario.Dia,
                HoraInicio = horario.HoraInicio,
                HoraFin = horario.HoraFin
            });
        }

        if (list.Count == 0)
        {
            return (false, "Agrega al menos un horario válido.", list);
        }

        return (true, null, list);
    }

    private Guid? ObtenerUsuarioActual()
    {
        var docenteIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(docenteIdClaim, out var docenteId) ? docenteId : null;
    }
}

public class CursoListItemDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Cuatrimestre { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public bool TieneEstudiantes { get; set; }
    public List<CursoHorarioResponse> Horarios { get; set; } = new();
    public List<string> DocentesAsignados { get; set; } = new();
}

public class CursoDetailDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public Guid CuatrimestreId { get; set; }
    public bool TieneEstudiantes { get; set; }
    public List<CursoHorarioResponse> Horarios { get; set; } = new();
}

public class CursoCuatrimestreDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
}

public class CursoHorarioResponse
{
    public DayOfWeek Dia { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
}

public class CursoHorarioRequest
{
    public DayOfWeek? Dia { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
}

public class CursoCreateRequest
{
    [Required(ErrorMessage = "El código es requerido.")]
    [StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es requerido.")]
    [StringLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "La descripción es requerida.")]
    [StringLength(500)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, 30, ErrorMessage = "Los créditos deben estar entre 1 y 30.")]
    public int Creditos { get; set; }

    [Required(ErrorMessage = "Selecciona un cuatrimestre válido.")]
    public Guid CuatrimestreId { get; set; }

    public List<CursoHorarioRequest>? Horarios { get; set; }
}

public class CursoEditRequest : CursoCreateRequest
{
}

public class CursoOptionDto
{
    public Guid Id { get; set; }
    public string Texto { get; set; } = string.Empty;
}

public class DocenteOptionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class CursoDocenteItemDto
{
    public Guid DocenteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class CursoGestionResponse
{
    public List<CursoOptionDto> Cursos { get; set; } = new();
    public Guid CursoSeleccionado { get; set; }
    public List<CursoDocenteItemDto> DocentesAsignados { get; set; } = new();
    public List<DocenteOptionDto> DocentesDisponibles { get; set; } = new();
}

public class AsignarDocenteRequest
{
    [Required]
    public Guid DocenteId { get; set; }
}
