using System;

namespace Proyecto2.Models;

public class AuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? UsuarioId { get; set; }

    public string UsuarioNombre { get; set; } = string.Empty;

    public string Accion { get; set; } = string.Empty;

    public string Modulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public string? IpAddress { get; set; }

    public DateTimeOffset FechaUtc { get; set; } = DateTimeOffset.UtcNow;
}
