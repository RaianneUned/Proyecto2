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

[Authorize(Policy = PermissionCodes.ViewAuditLogs)]
public class BitacoraController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<BitacoraController> _logger;

    public BitacoraController(IApiClient apiClient, ILogger<BitacoraController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] AuditLogFilterViewModel filter)
    {
        try
        {
            var queryParams = new List<string>();
            if (!string.IsNullOrWhiteSpace(filter.Usuario))
            {
                queryParams.Add($"usuario={Uri.EscapeDataString(filter.Usuario)}");
            }
            if (!string.IsNullOrWhiteSpace(filter.Accion))
            {
                queryParams.Add($"accion={Uri.EscapeDataString(filter.Accion)}");
            }
            if (!string.IsNullOrWhiteSpace(filter.Modulo))
            {
                queryParams.Add($"modulo={Uri.EscapeDataString(filter.Modulo)}");
            }
            if (filter.Desde.HasValue)
            {
                queryParams.Add($"desde={filter.Desde.Value:yyyy-MM-dd}");
            }
            if (filter.Hasta.HasValue)
            {
                queryParams.Add($"hasta={filter.Hasta.Value:yyyy-MM-dd}");
            }

            var url = "api/bitacora";
            if (queryParams.Count > 0)
            {
                url += "?" + string.Join("&", queryParams);
            }

            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<AuditLogItemDto>>>(url);
            if (response?.Success ?? false)
            {
                filter.Registros = response.Data?
                    .Select(log => new AuditLogItemViewModel
                    {
                        FechaUtc = log.FechaUtc,
                        Usuario = log.Usuario,
                        Accion = log.Accion,
                        Modulo = log.Modulo,
                        Descripcion = log.Descripcion,
                        IpAddress = log.IpAddress
                    })
                    .ToList() ?? new List<AuditLogItemViewModel>();
            }
            else
            {
                ViewBag.ErrorMessage = response?.Message ?? "No fue posible obtener los registros de la bitácora.";
                filter.Registros = new List<AuditLogItemViewModel>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar bitácora.");
            ViewBag.ErrorMessage = "Ocurrió un error al comunicarse con el API.";
            filter.Registros = new List<AuditLogItemViewModel>();
        }

        return View(filter);
    }
}
