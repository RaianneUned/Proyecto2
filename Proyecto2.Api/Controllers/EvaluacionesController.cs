using System.ComponentModel.DataAnnotations;
using System.Linq;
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
[Authorize(Policy = PermissionCodes.ManageEvaluaciones)]
public class EvaluacionesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EvaluacionesController> _logger;
    private readonly IAuditLogger _auditLogger;

    private static readonly string[] TipoParticipacionOptions =
    {
        "Participación en clase",
        "Proyecto",
        "Investigación",
        "Examen",
        "Tutoría"
    };

    private static readonly string[] EstadoOptions =
    {
        "Aprobado",
        "Reprobado",
        "Pendiente"
    };

    public EvaluacionesController(ApplicationDbContext context, ILogger<EvaluacionesController> logger, IAuditLogger auditLogger)
    {
        _context = context;
        _logger = logger;
        _auditLogger = auditLogger;
    }

    [HttpGet("opciones")]
    public ActionResult<ApiResponse<EvaluacionPageOptions>> GetOpciones()
    {
        return Ok(new ApiResponse<EvaluacionPageOptions>
        {
            Success = true,
            Data = new EvaluacionPageOptions
            {
                TipoParticipacion = TipoParticipacionOptions,
                Estados = EstadoOptions
            }
        });
    }

    [HttpGet("estudiantes")]
    public async Task<ActionResult<ApiResponse<IEnumerable<EstudianteBusquedaItem>>>> BuscarEstudiantes([FromQuery] string term)
    {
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

        var results = await _context.Estudiantes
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

        return Ok(new ApiResponse<IEnumerable<EstudianteBusquedaItem>>
        {
            Success = true,
            Data = results
        });
    }

    [HttpGet("estudiantes/{id:guid}")]
    public async Task<ActionResult<ApiResponse<EstudianteDetalleDto>>> DetallesEstudiante(Guid id)
    {
        var estudiante = await _context.Estudiantes
            .AsNoTracking()
            .Include(e => e.Cuatrimestre)
            .Include(e => e.EstudianteCursos)
                .ThenInclude(ec => ec.Curso)
            .SingleOrDefaultAsync(e => e.Id == id);

        if (estudiante is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El estudiante solicitado no existe." });
        }

        var evaluaciones = await _context.Evaluaciones
            .AsNoTracking()
            .Where(ev => ev.EstudianteId == estudiante.Id && ev.CuatrimestreId == estudiante.CuatrimestreId)
            .ToListAsync();

        var cursos = estudiante.EstudianteCursos
            .OrderBy(ec => ec.Curso!.Nombre)
            .Select(ec =>
            {
                var evaluacion = evaluaciones.FirstOrDefault(ev => ev.CursoId == ec.CursoId);
                return new CursoEvaluacionDto(
                    ec.CursoId,
                    ec.Curso!.Codigo,
                    ec.Curso.Nombre,
                    evaluacion is null
                        ? null
                        : new EvaluacionResumenDto(
                            evaluacion.Id,
                            evaluacion.CursoId,
                            evaluacion.Nota,
                            evaluacion.TipoParticipacion,
                            evaluacion.Estado,
                            evaluacion.Observaciones,
                            evaluacion.RegistradaEnUtc));
            })
            .ToList();

        var ultimaEvaluacion = evaluaciones
            .OrderByDescending(ev => ev.RegistradaEnUtc)
            .FirstOrDefault();

        var dto = new EstudianteDetalleDto(
            estudiante.Id,
            estudiante.CuatrimestreId,
            $"{estudiante.Nombre} {estudiante.Apellidos}",
            estudiante.Identificacion,
            estudiante.Email,
            $"{estudiante.Cuatrimestre?.Nombre} {estudiante.Cuatrimestre?.Anio}",
            cursos,
            ultimaEvaluacion is null
                ? null
                : new EvaluacionResumenDto(
                    ultimaEvaluacion.Id,
                    ultimaEvaluacion.CursoId,
                    ultimaEvaluacion.Nota,
                    ultimaEvaluacion.TipoParticipacion,
                    ultimaEvaluacion.Estado,
                    ultimaEvaluacion.Observaciones,
                    ultimaEvaluacion.RegistradaEnUtc));

    return Ok(new ApiResponse<EstudianteDetalleDto> { Success = true, Data = dto });
    }

    [HttpPost]
    public async Task<IActionResult> Registrar([FromBody] EvaluacionRegistroRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos enviados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        var docenteIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(docenteIdClaim) || !Guid.TryParse(docenteIdClaim, out var docenteId))
        {
            return Unauthorized(new ApiResponse { Success = false, Message = "No fue posible identificar al docente autenticado." });
        }

        var estudiante = await _context.Estudiantes
            .Include(e => e.EstudianteCursos)
            .SingleOrDefaultAsync(e => e.Id == request.EstudianteId);

        if (estudiante is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El estudiante seleccionado no existe." });
        }

        if (estudiante.CuatrimestreId != request.CuatrimestreId)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El cuatrimestre no coincide con el del estudiante." });
        }

        var cursoAsignado = estudiante.EstudianteCursos.Any(ec => ec.CursoId == request.CursoId);
        if (!cursoAsignado)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El estudiante no está inscrito en el curso seleccionado." });
        }

        var curso = await _context.Cursos
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == request.CursoId);

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso seleccionado no existe." });
        }

        if (curso.CuatrimestreId != request.CuatrimestreId)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El curso no pertenece al cuatrimestre indicado." });
        }

        var evaluacion = await _context.Evaluaciones
            .SingleOrDefaultAsync(ev =>
                ev.EstudianteId == request.EstudianteId &&
                ev.CursoId == request.CursoId &&
                ev.CuatrimestreId == request.CuatrimestreId);

        var fechaRegistro = DateTimeOffset.UtcNow;
        var mensaje = evaluacion is null
            ? "Evaluación registrada correctamente."
            : "Evaluación actualizada correctamente.";

        if (evaluacion is null)
        {
            evaluacion = new Evaluacion
            {
                EstudianteId = request.EstudianteId,
                CursoId = request.CursoId,
                CuatrimestreId = request.CuatrimestreId,
                DocenteId = docenteId,
                Nota = Math.Round(request.Nota, 2, MidpointRounding.AwayFromZero),
                Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim(),
                TipoParticipacion = request.TipoParticipacion.Trim(),
                Estado = request.Estado.Trim(),
                RegistradaEnUtc = fechaRegistro
            };

            _context.Evaluaciones.Add(evaluacion);
        }
        else
        {
            evaluacion.Nota = Math.Round(request.Nota, 2, MidpointRounding.AwayFromZero);
            evaluacion.Observaciones = string.IsNullOrWhiteSpace(request.Observaciones) ? null : request.Observaciones.Trim();
            evaluacion.TipoParticipacion = request.TipoParticipacion.Trim();
            evaluacion.Estado = request.Estado.Trim();
            evaluacion.DocenteId = docenteId;
            evaluacion.RegistradaEnUtc = fechaRegistro;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Error al registrar la evaluación del estudiante {EstudianteId}", request.EstudianteId);
            return StatusCode(StatusCodes.Status500InternalServerError,
                new ApiResponse { Success = false, Message = "No fue posible guardar la evaluación. Intenta nuevamente." });
        }

        var evaluacionDto = new EvaluacionResumenDto(
            evaluacion.Id,
            evaluacion.CursoId,
            evaluacion.Nota,
            evaluacion.TipoParticipacion,
            evaluacion.Estado,
            evaluacion.Observaciones,
            evaluacion.RegistradaEnUtc);

        await _auditLogger.LogAsync("Evaluaciones",
            evaluacion is null ? "Crear" : "Actualizar",
            $"Estudiante {estudiante.Nombre} {estudiante.Apellidos} - Curso {curso.Codigo}. Nota: {evaluacion.Nota} Estado: {evaluacion.Estado}");

        return Ok(new ApiResponse<EvaluacionRegistroResponse>
        {
            Success = true,
            Message = mensaje,
            Data = new EvaluacionRegistroResponse
            {
                Evaluacion = evaluacionDto,
                Curso = new CursoSimpleDto(curso.Id, curso.Nombre, curso.Codigo)
            }
        });
    }
}

public record EvaluacionPageOptions
{
    public string[] TipoParticipacion { get; set; } = Array.Empty<string>();
    public string[] Estados { get; set; } = Array.Empty<string>();
}

public record EstudianteBusquedaItem(Guid Id, string NombreCompleto, string Identificacion, string? Email);

public record EvaluacionRegistroResponse
{
    public EvaluacionResumenDto? Evaluacion { get; set; }
    public CursoSimpleDto Curso { get; set; } = default!;
}

public record CursoSimpleDto(Guid Id, string Nombre, string Codigo);

public record EstudianteDetalleDto(
    Guid EstudianteId,
    Guid CuatrimestreId,
    string NombreCompleto,
    string Identificacion,
    string? Email,
    string? CuatrimestreNombre,
    IList<CursoEvaluacionDto> Cursos,
    EvaluacionResumenDto? UltimaEvaluacion);

public record CursoEvaluacionDto(
    Guid CursoId,
    string Codigo,
    string Nombre,
    EvaluacionResumenDto? Evaluacion);

public record EvaluacionResumenDto(
    Guid EvaluacionId,
    Guid CursoId,
    decimal Nota,
    string TipoParticipacion,
    string Estado,
    string? Observaciones,
    DateTimeOffset RegistradaEnUtc);

public class EvaluacionRegistroRequest
{
    [Required]
    public Guid EstudianteId { get; set; }

    [Required]
    public Guid CuatrimestreId { get; set; }

    [Required]
    public Guid CursoId { get; set; }

    [Range(0, 100)]
    public decimal Nota { get; set; }

    [Required]
    [StringLength(100)]
    public string TipoParticipacion { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Estado { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Observaciones { get; set; }
}
