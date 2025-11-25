using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Proyecto2.Authorization;
using Proyecto2.Models;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[AllowAnonymous]
public class AccountController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<AccountController> _logger;
    private readonly IConfiguration _configuration;

    public AccountController(
        IApiClient apiClient,
        ILogger<AccountController> logger,
        IConfiguration configuration)
    {
        _apiClient = apiClient;
        _logger = logger;
        _configuration = configuration;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl ?? Url.Action("Index", "Home");
        return View(new LoginViewModel());
    }

    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        returnUrl = string.IsNullOrWhiteSpace(returnUrl)
            ? Url.Action("Index", "Home")
            : returnUrl;
        returnUrl ??= "/";
        var isAjax = string.Equals(Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);

        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos ingresados no son válidos.";

            if (isAjax)
            {
                return Json(new { success = false, message = firstError });
            }

            ViewBag.LoginError = firstError;
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        var userName = (model.UserName ?? string.Empty).Trim();
        model.UserName = userName;

        var request = new LoginRequest
        {
            UserName = userName,
            Password = model.Password,
            RememberMe = model.RememberMe,
            ReturnUrl = returnUrl
        };

        try
        {
            var response = await _apiClient.PostAsync<LoginRequest, LoginResponse>("api/account/login", request);
            if (!(response?.Success ?? false) || response.Data is null)
            {
                var message = response?.Message ?? "Usuario o contraseña incorrectos.";
                if (isAjax)
                {
                    return Json(new { success = false, message });
                }

                ViewBag.LoginError = message;
                ViewData["ReturnUrl"] = returnUrl;
                return View(model);
            }

            var docente = response.Data;

            var redirectUrl = string.IsNullOrWhiteSpace(docente.RedirectUrl)
                ? returnUrl
                : docente.RedirectUrl;

            if (docente.EsEstudiante && string.IsNullOrWhiteSpace(redirectUrl))
            {
                redirectUrl = Url.Action("Index", "Historial");
            }

            await IssueAuthCookieAsync(docente, model.RememberMe);

            if (docente.MustChangePassword)
            {
                var changePasswordUrl = Url.Action("ChangePassword", "Account");
                if (isAjax)
                {
                    return Json(new { success = true, redirectUrl = changePasswordUrl });
                }

                return LocalRedirect(changePasswordUrl!);
            }

            if (isAjax)
            {
                return Json(new { success = true, redirectUrl });
            }

            return LocalRedirect(redirectUrl ?? "/");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al iniciar sesión vía API.");
            var message = "No fue posible validar las credenciales. Intenta nuevamente.";

            if (isAjax)
            {
                return Json(new { success = false, message });
            }

            ViewBag.LoginError = message;
            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        try
        {
            await _apiClient.PostAsync<object>("api/account/logout", new { });
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Error al notificar logout en el API.");
        }

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login", "Account");
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        return View();
    }

    [Authorize]
    [HttpGet]
    public IActionResult ChangePassword()
    {
        return View(new ChangePasswordViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userIdClaim) || !Guid.TryParse(userIdClaim, out var docenteId))
        {
            ModelState.AddModelError(string.Empty, "No fue posible identificar al usuario actual.");
            return View(model);
        }

        var request = new ChangePasswordRequest
        {
            DocenteId = docenteId,
            CurrentPassword = model.CurrentPassword,
            NewPassword = model.NewPassword,
            ConfirmPassword = model.ConfirmPassword
        };

        try
        {
            var response = await _apiClient.PostAsync("api/account/change-password", request);
            if (!(response?.Success ?? false))
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible actualizar la contraseña.");
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cambiar la contraseña vía API.");
            ModelState.AddModelError(string.Empty, "Ocurrió un error al comunicarse con el API.");
            return View(model);
        }

        TempData["SuccessMessage"] = "Contraseña actualizada correctamente.";
        return RedirectToAction("Index", "Home");
    }

    private async Task IssueAuthCookieAsync(LoginResponse docente, bool rememberMe)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, docente.DocenteId.ToString()),
            new Claim(ClaimTypes.Name, docente.UserName),
            new Claim(ClaimTypes.Email, docente.Email ?? string.Empty)
        };

        foreach (var roleName in docente.Roles ?? Enumerable.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(roleName))
            {
                claims.Add(new Claim(ClaimTypes.Role, roleName));
            }
        }

        if (docente.EstudianteId.HasValue)
        {
            claims.Add(new Claim(CustomClaimTypes.StudentId, docente.EstudianteId.Value.ToString()));
        }

        foreach (var code in docente.Permisos ?? Enumerable.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(code))
            {
                claims.Add(new Claim(CustomClaimTypes.Permission, code));
            }
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var authOptions = _configuration.GetSection("AuthenticationOptions");
        var sessionTimeout = authOptions.GetValue<double?>("SessionTimeoutMinutes") ?? 60;
        var expiresUtc = DateTimeOffset.UtcNow.AddMinutes(sessionTimeout);

        var properties = new AuthenticationProperties
        {
            IsPersistent = rememberMe,
            ExpiresUtc = expiresUtc
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, properties);
    }
}
