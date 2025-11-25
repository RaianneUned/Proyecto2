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

[Authorize(Policy = PermissionCodes.ViewHistorial)]
public class HistorialController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<HistorialController> _logger;

    public HistorialController(IApiClient apiClient, ILogger<HistorialController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var canSearch = UsuarioPuedeConsultarOtros();
        var studentId = User.FindFirstValue(CustomClaimTypes.StudentId);
        ViewBag.AllowSearch = canSearch;
        ViewBag.StudentId = studentId;
        return View();
    }

    [HttpGet]
    public async Task<IActionResult> BuscarEstudiantes(string term)
    {
        if (!UsuarioPuedeConsultarOtros())
        {
            return Forbid();
        }

        term = (term ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(term))
        {
            return Json(Array.Empty<EstudianteBusquedaItem>());
        }

        var pattern = $"%{term}%";

        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<EstudianteBusquedaDto>>>($"api/historial/estudiantes?term={Uri.EscapeDataString(term)}");
            if (response?.Success ?? false && response.Data is not null)
            {
                var items = response.Data.Select(e => new EstudianteBusquedaItem(e.Id, e.NombreCompleto, e.Identificacion, e.Email ?? string.Empty)).ToList();
                return Json(items);
            }
            return Json(Array.Empty<EstudianteBusquedaItem>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al buscar estudiantes para historial.");
            return Json(Array.Empty<EstudianteBusquedaItem>());
        }
    }

    [HttpGet]
    public async Task<IActionResult> Estudiante(Guid estudianteId)
    {
        if (estudianteId == Guid.Empty)
        {
            return BadRequest();
        }

        var studentClaim = User.FindFirstValue(CustomClaimTypes.StudentId);
        if (!UsuarioPuedeConsultarOtros())
        {
            if (string.IsNullOrWhiteSpace(studentClaim) || !Guid.TryParse(studentClaim, out var studentId) || studentId != estudianteId)
            {
                return Forbid();
            }
        }

        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<HistorialResponseDto>>($"api/historial/estudiantes/{estudianteId}");
            if (!(response?.Success ?? false) || response.Data is null)
            {
                return Json(new { success = false, message = response?.Message ?? "No fue posible obtener el historial." });
            }

            var dto = new HistorialEstudianteDto
            {
                EstudianteId = response.Data.Estudiante.EstudianteId,
                NombreCompleto = response.Data.Estudiante.NombreCompleto,
                Identificacion = response.Data.Estudiante.Identificacion,
                Email = response.Data.Estudiante.Email,
                Cuatrimestres = response.Data.Estudiante.Cuatrimestres
            };

            return Json(new
            {
                success = true,
                estudiante = dto,
                chart = response.Data.Chart.Select(c => new HistorialChartPointDto { Label = c.Label, Promedio = c.Promedio })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener historial del estudiante {EstudianteId}", estudianteId);
            return Json(new { success = false, message = "Ocurrió un error al comunicarse con el API." });
        }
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
