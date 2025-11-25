using System.ComponentModel.DataAnnotations;
using System.Linq;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Data;
using Proyecto2.Models;
using Proyecto2.Api.Services;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountController : ControllerBase
{
    private readonly IDocenteAuthService _authService;
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IAuditLogger _auditLogger;
    private readonly ILogger<AccountController> _logger;

    public AccountController(
        IDocenteAuthService authService,
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        IAuditLogger auditLogger,
        ILogger<AccountController> logger)
    {
        _authService = authService;
        _context = context;
        _passwordHasher = passwordHasher;
        _auditLogger = auditLogger;
        _logger = logger;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos ingresados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        var userName = request.UserName?.Trim() ?? string.Empty;
        request.UserName = userName;

        var result = await _authService.SignInAsync(userName, request.Password);
        if (!result.Succeeded || result.Docente is null)
        {
            var message = string.IsNullOrWhiteSpace(result.Message)
                ? "Usuario o contraseña incorrectos."
                : result.Message;

            if (result.IsLockedOut)
            {
                _logger.LogWarning("La cuenta del docente {UserName} está bloqueada temporalmente.", request.UserName);
            }
            else
            {
                _logger.LogWarning("Intento de autenticación fallido para docente {UserName}.", request.UserName);
            }

            return StatusCode(result.IsLockedOut ? StatusCodes.Status423Locked : StatusCodes.Status401Unauthorized,
                new ApiResponse { Success = false, Message = message, LockedOut = result.IsLockedOut });
        }

        var docente = result.Docente;
        var redirectUrl = string.IsNullOrWhiteSpace(request.ReturnUrl)
            ? (docente.EstudianteId.HasValue ? "/Historial" : "/")
            : request.ReturnUrl!;

        await _auditLogger.LogAsync("Cuenta", "Inicio de sesión");

        var response = new LoginResponse
        {
            DocenteId = docente.Id,
            UserName = docente.UserName,
            Email = docente.Email,
            MustChangePassword = docente.MustChangePassword,
            EsEstudiante = docente.EstudianteId.HasValue,
            EstudianteId = docente.EstudianteId,
            Roles = docente.DocenteRoles
                .Select(dr => dr.Role)
                .Where(r => r is not null)
                .Select(r => r!.Name ?? string.Empty)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            Permisos = docente.DocenteRoles
                .Select(dr => dr.Role)
                .Where(role => role is not null)
                .SelectMany(role => role!.RolePermissions)
                .Select(rp => rp.Permission?.Code ?? string.Empty)
                .Where(code => !string.IsNullOrWhiteSpace(code))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList(),
            RedirectUrl = redirectUrl
        };

        return Ok(new ApiResponse<LoginResponse> { Success = true, Data = response });
    }

    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                             ?? "Los datos ingresados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        var docente = await _context.Docentes.SingleOrDefaultAsync(d => d.Id == request.DocenteId);
        if (docente is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El usuario especificado no existe." });
        }

        if (!_passwordHasher.VerifyPassword(docente.PasswordHash, request.CurrentPassword))
        {
            return BadRequest(new ApiResponse { Success = false, Message = "La contraseña actual no es válida." });
        }

        if (!string.Equals(request.NewPassword, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Las contraseñas no coinciden." });
        }

        docente.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        docente.MustChangePassword = false;
        docente.FailedAttempts = 0;
        docente.LockoutEndUtc = null;

        _context.Docentes.Update(docente);
        await _context.SaveChangesAsync();

        await _auditLogger.LogAsync("Cuenta", "Cambio de contraseña");

        return Ok(new ApiResponse { Success = true, Message = "Contraseña actualizada correctamente." });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _auditLogger.LogAsync("Cuenta", "Cierre de sesión");
        return Ok(new ApiResponse { Success = true, Message = "Sesión finalizada." });
    }

    public class LoginRequest
    {
        [Required(ErrorMessage = "El usuario es requerido.")]
        public string? UserName { get; set; }

        [Required(ErrorMessage = "La contraseña es requerida.")]
        public string Password { get; set; } = string.Empty;

        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class LoginResponse
    {
        public Guid DocenteId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public bool MustChangePassword { get; set; }
        public bool EsEstudiante { get; set; }
        public Guid? EstudianteId { get; set; }
        public List<string> Roles { get; set; } = new();
        public List<string> Permisos { get; set; } = new();
        public string RedirectUrl { get; set; } = "/";
    }

    public class ChangePasswordRequest
    {
        [Required]
        public Guid DocenteId { get; set; }

        [Required(ErrorMessage = "La contraseña actual es requerida.")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "La nueva contraseña es requerida.")]
        [MinLength(6, ErrorMessage = "La nueva contraseña debe tener al menos 6 caracteres.")]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirma la nueva contraseña.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

}
