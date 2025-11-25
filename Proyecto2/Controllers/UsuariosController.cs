using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Proyecto2.Authorization;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[Authorize(Policy = PermissionCodes.ManageUsers)]
public class UsuariosController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<UsuariosController> _logger;

    public UsuariosController(
        IApiClient apiClient,
        ILogger<UsuariosController> logger)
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
        var model = new UsuarioFormViewModel();
        await PopulateRoleOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UsuarioFormViewModel model)
    {
        await PopulateRoleOptionsAsync(model);
        NormalizeModel(model);

        ValidatePassword(model);
        ValidateRoles(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new UsuarioCreateRequest
        {
            UserName = model.UserName?.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            Password = model.Password,
            ConfirmPassword = model.ConfirmPassword,
            RoleIds = model.SelectedRoleIds
        };

        try
        {
            var response = await _apiClient.PostAsync("api/usuarios", request);
            if (!(response?.Success ?? false))
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible crear el usuario.");
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear usuario vía API.");
            ModelState.AddModelError(string.Empty, "Ocurrió un error al comunicarse con el API.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Usuario creado correctamente.";
        return RedirectToAction("Index", "Security");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var usuario = await GetUsuarioAsync(id);
        if (usuario is null)
        {
            return NotFound();
        }

        var model = new UsuarioFormViewModel
        {
            Id = usuario.Id,
            UserName = usuario.UserName,
            Email = usuario.Email,
            SelectedRoleIds = usuario.RoleIds.ToList()
        };

        await PopulateRoleOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, UsuarioFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await PopulateRoleOptionsAsync(model);
        NormalizeModel(model);

        ValidatePassword(model);
        ValidateRoles(model);

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var request = new UsuarioUpdateRequest
        {
            UserName = model.UserName,
            Email = model.Email,
            Password = model.Password,
            ConfirmPassword = model.ConfirmPassword,
            RoleIds = model.SelectedRoleIds
        };

        try
        {
            var response = await _apiClient.PutAsync($"api/usuarios/{id}", request);
            if (!(response?.Success ?? false))
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible actualizar el usuario.");
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar el usuario {UsuarioId}", id);
            ModelState.AddModelError(string.Empty, "Ocurrió un error al comunicarse con el API.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Usuario actualizado correctamente.";
        return RedirectToAction("Index", "Security");
    }

    private async Task PopulateRoleOptionsAsync(UsuarioFormViewModel model)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<RoleListDto>>>("api/roles");
            if (response?.Data is null)
            {
                model.RoleOptions = new List<RoleOptionViewModel>();
                if (!(response?.Success ?? false))
                {
                    TempData["ErrorMessage"] = response?.Message ?? "No fue posible obtener los roles.";
                }
                return;
            }

            model.RoleOptions = response.Data
                .Select(r => new RoleOptionViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    Description = r.Description
                })
                .OrderBy(r => r.Name)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener roles desde el API.");
            model.RoleOptions = new List<RoleOptionViewModel>();
            TempData["ErrorMessage"] = "No fue posible cargar los roles.";
        }
    }

    private void NormalizeModel(UsuarioFormViewModel model)
    {
        model.UserName = (model.UserName ?? string.Empty).Trim();
        model.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        model.SelectedRoleIds ??= new List<Guid>();
    }

    private void ValidatePassword(UsuarioFormViewModel model)
    {
        var requiresValidation = model.RequirePassword || !string.IsNullOrWhiteSpace(model.Password);
        if (!requiresValidation)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Debes ingresar una contraseña.");
        }
        else if (model.Password.Length < 6)
        {
            ModelState.AddModelError(nameof(model.Password), "La contraseña debe tener al menos 6 caracteres.");
        }

        if (!string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.ConfirmPassword), "La confirmación no coincide.");
        }
    }

    private void ValidateRoles(UsuarioFormViewModel model)
    {
        if (model.SelectedRoleIds is null || !model.SelectedRoleIds.Any())
        {
            ModelState.AddModelError(nameof(model.SelectedRoleIds), "Debes seleccionar al menos un rol.");
        }
    }

    private async Task<UsuarioDetailDto?> GetUsuarioAsync(Guid id)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<UsuarioDetailDto>>($"api/usuarios/{id}");
            if (response?.Success ?? false)
            {
                return response.Data;
            }

            _logger.LogWarning("API devolvió error al consultar usuario {UsuarioId}: {Message}", id, response?.Message);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar usuario {UsuarioId}", id);
            return null;
        }
    }
}
