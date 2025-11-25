using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.ViewModels;

public class RoleListItemViewModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public List<string> Permissions { get; set; } = new();
}

public class RolesIndexViewModel
{
    public List<RoleListItemViewModel> Roles { get; set; } = new();
}

public class RoleFormViewModel
{
    public Guid? Id { get; set; }

    [Required]
    [StringLength(120)]
    [Display(Name = "Nombre")]
    public string Name { get; set; } = string.Empty;

    [StringLength(256)]
    [Display(Name = "Descripción")]
    public string? Description { get; set; }

    [Display(Name = "Permisos disponibles")]
    public List<int> SelectedPermissionIds { get; set; } = new();

    public List<PermissionOptionViewModel> PermissionOptions { get; set; } = new();
}

public class PermissionOptionViewModel
{
    public int Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}

public class UsuarioListItemViewModel
{
    public Guid Id { get; set; }

    public string UserName { get; set; } = string.Empty;

    public string? Email { get; set; }

    public List<string> Roles { get; set; } = new();
}

public class UsuariosIndexViewModel
{
    public List<UsuarioListItemViewModel> Usuarios { get; set; } = new();
}

public class SecurityDashboardViewModel
{
    public List<UsuarioListItemViewModel> Usuarios { get; set; } = new();

    public List<RoleListItemViewModel> Roles { get; set; } = new();

    public bool CanManageUsers { get; set; }

    public bool CanManageRoles { get; set; }
}

public class RoleOptionViewModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}

public class UsuarioFormViewModel
{
    public Guid? Id { get; set; }

    [Required]
    [StringLength(256)]
    [Display(Name = "Nombre de usuario")]
    public string UserName { get; set; } = string.Empty;

    [EmailAddress]
    [Display(Name = "Correo electrónico")]
    public string? Email { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Contraseña")]
    public string? Password { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contraseña")]
    public string? ConfirmPassword { get; set; }

    [Display(Name = "Roles asignados")]
    public List<Guid> SelectedRoleIds { get; set; } = new();

    public List<RoleOptionViewModel> RoleOptions { get; set; } = new();

    public bool RequirePassword => !Id.HasValue;
}
