using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.Api;

public class UsuarioDetailDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}

public class RoleOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public abstract class UsuarioBaseRequest
{
    public string? UserName { get; set; }
    public string? Email { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}

public class UsuarioCreateRequest : UsuarioBaseRequest
{
}

public class UsuarioUpdateRequest : UsuarioBaseRequest
{
}
