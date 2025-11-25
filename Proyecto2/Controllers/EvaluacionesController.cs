using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto2.Authorization;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[Authorize(Policy = PermissionCodes.ManageEvaluaciones)]
public class EvaluacionesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<EvaluacionesController> _logger;

    public EvaluacionesController(IApiClient apiClient, ILogger<EvaluacionesController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new EvaluacionPageViewModel();
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<EvaluacionPageOptionsDto>>("api/evaluaciones/opciones");
            if (response?.Success ?? false && response.Data is not null)
            {
                model = new EvaluacionPageViewModel
                {
                    TipoParticipacionOptions = response.Data.TipoParticipacion,
                    EstadoOptions = response.Data.Estados
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener opciones de evaluaciones.");
        }

    return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> BuscarEstudiantes(string term)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<EstudianteBusquedaDto>>>($"api/evaluaciones/estudiantes?term={Uri.EscapeDataString(term ?? string.Empty)}");
            if (response?.Success ?? false)
            {
                var data = response.Data?.Select(e => new EstudianteBusquedaItem(e.Id, e.NombreCompleto, e.Identificacion, e.Email ?? string.Empty)) ?? Array.Empty<EstudianteBusquedaItem>();
                return Json(data);
            }

            return Json(Array.Empty<EstudianteBusquedaItem>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar estudiantes.");
            return Json(Array.Empty<EstudianteBusquedaItem>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> DetallesEstudiante(Guid id)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<EstudianteDetalleApiDto>>($"api/evaluaciones/estudiantes/{id}");
            if (!(response?.Success ?? false) || response.Data is null)
            {
                return Json(null);
            }

            var dto = MapEstudianteDetalle(response.Data);
            return Json(dto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener detalles de estudiante {EstudianteId}", id);
            return Json(null);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar([FromBody] EvaluacionRegistroRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos enviados no son válidos.";
            return Json(new { success = false, message = firstError });
        }

        var docenteIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(docenteIdClaim) || !Guid.TryParse(docenteIdClaim, out var docenteId))
        {
            return Json(new { success = false, message = "No fue posible identificar al docente autenticado." });
        }

        try
        {
            var response = await _apiClient.PostAsync<EvaluacionRegistroRequest, EvaluacionRegistroResponseDto>("api/evaluaciones", request);
            if (!(response?.Success ?? false))
            {
                return Json(new { success = false, message = response?.Message ?? "No fue posible registrar la evaluación." });
            }

            return Json(new
            {
                success = true,
                message = response.Message ?? "Evaluación registrada correctamente.",
                evaluacion = response.Data?.Evaluacion,
                curso = response.Data?.Curso
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar evaluación.");
            return Json(new { success = false, message = "Ocurrió un error al comunicarse con el API." });
        }
    }

    private static EstudianteDetalleDto MapEstudianteDetalle(EstudianteDetalleApiDto apiDto)
    {
        var cursos = apiDto.Cursos.Select(c => new CursoEvaluacionDto(
            c.CursoId,
            c.Codigo,
            c.Nombre,
            c.Evaluacion is null ? null : MapEvaluacionResumen(c.Evaluacion)
        )).ToList();

        return new EstudianteDetalleDto(
            apiDto.EstudianteId,
            apiDto.CuatrimestreId,
            apiDto.NombreCompleto,
            apiDto.Identificacion,
            apiDto.Email ?? string.Empty,
            apiDto.CuatrimestreNombre ?? string.Empty,
            cursos,
            apiDto.UltimaEvaluacion is null ? null : MapEvaluacionResumen(apiDto.UltimaEvaluacion));
    }

    private static EvaluacionResumenDto MapEvaluacionResumen(EvaluacionResumenApiDto dto) => new(
        dto.EvaluacionId,
        dto.CursoId,
        dto.Nota,
        dto.TipoParticipacion,
        dto.Estado,
        dto.Observaciones,
        dto.RegistradaEnUtc);
}
