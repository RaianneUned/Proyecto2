using System.Linq;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ViewEstadisticas)]
public class EstadisticasController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EstadisticasController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("cuatrimestres")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CuatrimestreEstadisticaDto>>>> GetCuatrimestres()
    {
        var cuatrimestres = await _context.Cuatrimestres
            .AsNoTracking()
            .OrderByDescending(c => c.Anio)
            .ThenBy(c => c.Nombre)
            .Select(c => new CuatrimestreEstadisticaDto
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Anio = c.Anio,
                Cursos = c.Cursos
                    .OrderBy(course => course.Nombre)
                    .Select(course => new CursoEstadisticaDto
                    {
                        Id = course.Id,
                        Codigo = course.Codigo,
                        Nombre = course.Nombre
                    })
                    .ToList()
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CuatrimestreEstadisticaDto>>
        {
            Success = true,
            Data = cuatrimestres
        });
    }

    [HttpGet("cuatrimestres/{cuatrimestreId:guid}/cursos")]
    public async Task<ActionResult<ApiResponse<IEnumerable<CursoEstadisticaDto>>>> GetCursos(Guid cuatrimestreId)
    {
        var cursos = await _context.Cursos
            .AsNoTracking()
            .Where(c => c.CuatrimestreId == cuatrimestreId)
            .OrderBy(c => c.Nombre)
            .Select(c => new CursoEstadisticaDto
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Nombre = c.Nombre
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<CursoEstadisticaDto>>
        {
            Success = true,
            Data = cursos
        });
    }

    [HttpGet("resumen")]
    public async Task<IActionResult> ObtenerResumen([FromQuery] Guid cuatrimestreId, [FromQuery] Guid cursoId)
    {
        if (cuatrimestreId == Guid.Empty || cursoId == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Debes seleccionar un cuatrimestre y un curso válidos." });
        }

        var curso = await _context.Cursos
            .AsNoTracking()
            .Where(c => c.Id == cursoId && c.CuatrimestreId == cuatrimestreId)
            .Select(c => new CursoEstadisticaDto
            {
                Id = c.Id,
                Codigo = c.Codigo,
                Nombre = c.Nombre
            })
            .SingleOrDefaultAsync();

        if (curso is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El curso seleccionado no pertenece al cuatrimestre indicado." });
        }

        var totalInscritos = await _context.EstudianteCursos
            .AsNoTracking()
            .Where(ec => ec.CursoId == cursoId && ec.Estudiante!.CuatrimestreId == cuatrimestreId)
            .CountAsync();

        var evaluacionesQuery = _context.Evaluaciones
            .AsNoTracking()
            .Where(ev => ev.CursoId == cursoId && ev.CuatrimestreId == cuatrimestreId);

        var totalParticipantes = await evaluacionesQuery
            .Select(ev => ev.EstudianteId)
            .Distinct()
            .CountAsync();

        var conteoPorEstado = await evaluacionesQuery
            .GroupBy(ev => ev.Estado)
            .Select(g => new
            {
                Estado = g.Key,
                Conteo = g.Count()
            })
            .ToListAsync();

        int ObtenerConteo(string estado)
        {
            var item = conteoPorEstado.FirstOrDefault(x => x.Estado == estado);
            return item?.Conteo ?? 0;
        }

        var totalAprobados = ObtenerConteo("Aprobado");
        var totalReprobados = ObtenerConteo("Reprobado");
        var totalPendientes = ObtenerConteo("Pendiente");

        decimal participationPct = totalInscritos == 0
            ? 0m
            : Math.Round((decimal)totalParticipantes / totalInscritos * 100m, 2, MidpointRounding.AwayFromZero);

        decimal aprobadosPct = totalInscritos == 0
            ? 0m
            : Math.Round((decimal)totalAprobados / totalInscritos * 100m, 2, MidpointRounding.AwayFromZero);

        decimal reprobadosPct = totalInscritos == 0
            ? 0m
            : Math.Round((decimal)totalReprobados / totalInscritos * 100m, 2, MidpointRounding.AwayFromZero);

        decimal pendientesPct = totalInscritos == 0
            ? 0m
            : Math.Round((decimal)totalPendientes / totalInscritos * 100m, 2, MidpointRounding.AwayFromZero);

        var resumen = new EstadisticasResumenDto(
            cuatrimestreId,
            cursoId,
            totalInscritos,
            totalParticipantes,
            participationPct,
            totalAprobados,
            totalReprobados,
            totalPendientes,
            aprobadosPct,
            reprobadosPct,
            pendientesPct);

        return Ok(new ApiResponse<EstadisticasResumenResponse>
        {
            Success = true,
            Data = new EstadisticasResumenResponse
            {
                Curso = curso,
                Resumen = resumen
            }
        });
    }
}

public class CuatrimestreEstadisticaDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public List<CursoEstadisticaDto> Cursos { get; set; } = new();
}

public class CursoEstadisticaDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public record EstadisticasResumenDto(
    Guid CuatrimestreId,
    Guid CursoId,
    int TotalInscritos,
    int TotalParticipantes,
    decimal PorcentajeParticipacion,
    int TotalAprobados,
    int TotalReprobados,
    int TotalPendientes,
    decimal PorcentajeAprobados,
    decimal PorcentajeReprobados,
    decimal PorcentajePendientes);

public class EstadisticasResumenResponse
{
    public CursoEstadisticaDto Curso { get; set; } = default!;
    public EstadisticasResumenDto Resumen { get; set; } = default!;
}
