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

[Authorize(Policy = PermissionCodes.ManageEstudiantes)]
public class EstudiantesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<EstudiantesController> _logger;

    public EstudiantesController(IApiClient apiClient, ILogger<EstudiantesController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Crear()
    {
        var model = new EstudianteFormViewModel();
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CuatrimestreOptionDto>>>("api/estudiantes/cuatrimestres");
            if (response?.Success ?? false)
            {
                model.Cuatrimestres = response.Data?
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
                    .ToList() ?? new List<CuatrimestreOption>();
            }
            else
            {
                model.Cuatrimestres = new List<CuatrimestreOption>();
                TempData["ErrorMessage"] = response?.Message ?? "No fue posible obtener los cuatrimestres.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar cuatrimestres desde el API.");
            model.Cuatrimestres = new List<CuatrimestreOption>();
            TempData["ErrorMessage"] = "No fue posible cargar los cuatrimestres.";
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Cursos(Guid cuatrimestreId)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CursoOptionDto>>>($"api/estudiantes/cuatrimestres/{cuatrimestreId}/cursos");
            if (response?.Success ?? false && response.Data is not null)
            {
                return Json(response.Data.Select(c => new
                {
                    c.Id,
                    c.Codigo,
                    c.Nombre
                }));
            }

            return Json(Array.Empty<object>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cursos del cuatrimestre {CuatrimestreId}", cuatrimestreId);
            return Json(Array.Empty<object>());
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear([FromBody] EstudianteCreateRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos enviados no son válidos.";
            return Json(new { success = false, message = firstError });
        }

        try
        {
            var response = await _apiClient.PostAsync<EstudianteCreateRequest, EstudianteCreateResponse>("api/estudiantes", request);
            if (response?.Success ?? false)
            {
                return Json(new
                {
                    success = true,
                    message = response.Message ?? "Estudiante registrado correctamente.",
                    credentials = response.Data?.Credentials
                });
            }

            return Json(new { success = false, message = response?.Message ?? "No fue posible registrar al estudiante." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al registrar al estudiante vía API.");
            return Json(new { success = false, message = "Ocurrió un error al comunicarse con el API." });
        }
    }
}
