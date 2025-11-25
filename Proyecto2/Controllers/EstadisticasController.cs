using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto2.Authorization;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[Authorize(Policy = PermissionCodes.ViewEstadisticas)]
public class EstadisticasController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<EstadisticasController> _logger;

    public EstadisticasController(IApiClient apiClient, ILogger<EstadisticasController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = new EstadisticasPageViewModel();
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CuatrimestreEstadisticaDto>>>("api/estadisticas/cuatrimestres");
            if (response?.Success ?? false && response.Data is not null)
            {
                model.Cuatrimestres = response.Data
                    .Select(c => new CuatrimestreOption
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Anio = c.Anio,
                        Cursos = c.Cursos.Select(course => new CursoOption
                        {
                            Id = course.Id,
                            Codigo = course.Codigo,
                            Nombre = course.Nombre
                        }).ToList()
                    })
                    .ToList();
            }
            else
            {
                ViewBag.ErrorMessage = response?.Message ?? "No fue posible obtener los cuatrimestres.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cuatrimestres para estadísticas.");
            ViewBag.ErrorMessage = "No fue posible cargar los cuatrimestres.";
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Cursos(Guid cuatrimestreId)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CursoEstadisticaDto>>>($"api/estadisticas/cuatrimestres/{cuatrimestreId}/cursos");
            if (response?.Success ?? false && response.Data is not null)
            {
                return Json(response.Data.Select(c => new
                {
                    c.Id,
                    c.Codigo,
                    c.Nombre
                }));
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar cursos para el cuatrimestre {CuatrimestreId}", cuatrimestreId);
        }

        return Json(Array.Empty<object>());
    }

    [HttpGet]
    public async Task<IActionResult> Resumen(Guid cuatrimestreId, Guid cursoId)
    {
        if (cuatrimestreId == Guid.Empty || cursoId == Guid.Empty)
        {
            return Json(new { success = false, message = "Debes seleccionar un cuatrimestre y un curso válidos." });
        }

        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<EstadisticasResumenResponseDto>>($"api/estadisticas/resumen?cuatrimestreId={cuatrimestreId}&cursoId={cursoId}");
            if (!(response?.Success ?? false) || response.Data is null)
            {
                return Json(new { success = false, message = response?.Message ?? "No fue posible obtener el resumen." });
            }

            return Json(new
            {
                success = true,
                curso = response.Data.Curso,
                resumen = response.Data.Resumen
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener resumen para curso {CursoId}", cursoId);
            return Json(new { success = false, message = "Ocurrió un error al comunicarse con el API." });
        }
    }
}
