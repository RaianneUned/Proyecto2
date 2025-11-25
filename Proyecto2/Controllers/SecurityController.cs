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

[Authorize]
public class SecurityController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<SecurityController> _logger;

    public SecurityController(IApiClient apiClient, ILogger<SecurityController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var canManageUsers = User.HasClaim(CustomClaimTypes.Permission, PermissionCodes.ManageUsers);
        var canManageRoles = User.HasClaim(CustomClaimTypes.Permission, PermissionCodes.ManageRoles);

        if (!canManageUsers && !canManageRoles)
        {
            return Forbid();
        }

        var usuarios = new List<UsuarioListItemViewModel>();
        var roles = new List<RoleListItemViewModel>();

        if (canManageUsers)
        {
            try
            {
                var usuariosResponse = await _apiClient.GetAsync<ApiResponse<IEnumerable<UsuarioListDto>>>("api/usuarios");
                if (usuariosResponse?.Data is not null)
                {
                    usuarios = usuariosResponse.Data
                        .Select(u => new UsuarioListItemViewModel
                        {
                            Id = u.Id,
                            UserName = u.UserName,
                            Email = u.Email,
                            Roles = u.Roles.OrderBy(r => r).ToList()
                        })
                        .ToList();
                }
                else if (!(usuariosResponse?.Success ?? false))
                {
                    TempData["ErrorMessage"] = usuariosResponse?.Message ?? "No fue posible obtener la lista de usuarios.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar usuarios desde el API.");
                TempData["ErrorMessage"] = "No fue posible cargar los usuarios.";
            }
        }

        if (canManageRoles)
        {
            try
            {
                var rolesResponse = await _apiClient.GetAsync<ApiResponse<IEnumerable<RoleListDto>>>("api/roles");
                if (rolesResponse?.Data is not null)
                {
                    roles = rolesResponse.Data
                        .Select(r => new RoleListItemViewModel
                        {
                            Id = r.Id,
                            Name = r.Name,
                            Description = r.Description,
                            Permissions = r.Permissions.OrderBy(p => p).ToList()
                        })
                        .ToList();
                }
                else if (!(rolesResponse?.Success ?? false))
                {
                    TempData["ErrorMessage"] = rolesResponse?.Message ?? "No fue posible obtener los roles.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al consultar roles desde el API.");
                TempData["ErrorMessage"] = "No fue posible cargar los roles.";
            }
        }

        var viewModel = new SecurityDashboardViewModel
        {
            Usuarios = usuarios,
            Roles = roles,
            CanManageUsers = canManageUsers,
            CanManageRoles = canManageRoles
        };

        return View(viewModel);
    }
}
