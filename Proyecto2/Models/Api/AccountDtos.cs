using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class LoginRequest
{
    public string? UserName { get; set; }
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
    public Guid DocenteId { get; set; }
    public string CurrentPassword { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}
