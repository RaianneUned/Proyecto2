using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto2.Authorization;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[Authorize(Policy = PermissionCodes.ManageRoles)]
public class RolesController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<RolesController> _logger;

    public RolesController(IApiClient apiClient, ILogger<RolesController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return RedirectToAction("Index", "Security");
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new RoleFormViewModel();
        await PopulatePermissionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleFormViewModel model)
    {
        await PopulatePermissionsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new RoleRequest
        {
            Name = model.Name?.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            PermissionIds = model.SelectedPermissionIds
        };

        var response = await _apiClient.PostAsync("api/roles", request);
        if (!(response?.Success ?? false))
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible crear el rol.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Rol creado correctamente.";
        return RedirectToAction("Index", "Security");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var role = await GetRoleAsync(id);
        if (role is null)
        {
            return NotFound();
        }

        var model = new RoleFormViewModel
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            SelectedPermissionIds = role.PermissionIds.ToList()
        };

        await PopulatePermissionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, RoleFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await PopulatePermissionsAsync(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new RoleRequest
        {
            Name = model.Name?.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            PermissionIds = model.SelectedPermissionIds
        };

        var response = await _apiClient.PutAsync($"api/roles/{id}", request);
        if (!(response?.Success ?? false))
        {
            ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible actualizar el rol.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Rol actualizado correctamente.";
        return RedirectToAction("Index", "Security");
    }

    private async Task PopulatePermissionsAsync(RoleFormViewModel model)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<PermissionOptionDto>>>("api/roles/permissions");
            if (response?.Success ?? false && response.Data is not null)
            {
                model.PermissionOptions = response.Data
                    .Select(p => new PermissionOptionViewModel
                    {
                        Id = p.Id,
                        Code = p.Code,
                        Name = p.Name,
                        Description = p.Description
                    })
                    .OrderBy(p => p.Name)
                    .ToList();
            }
            else
            {
                model.PermissionOptions = new List<PermissionOptionViewModel>();
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible obtener los permisos.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener permisos desde el API.");
            model.PermissionOptions = new List<PermissionOptionViewModel>();
            ModelState.AddModelError(string.Empty, "No fue posible cargar los permisos.");
        }
    }

    private async Task<RoleDetailDto?> GetRoleAsync(Guid id)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<RoleDetailDto>>($"api/roles/{id}");
            if (response?.Success ?? false)
            {
                return response.Data;
            }

            _logger.LogWarning("API devolvió error al consultar rol {RoleId}: {Message}", id, response?.Message);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar rol {RoleId}", id);
            return null;
        }
    }
}
