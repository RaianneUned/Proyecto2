using System;

namespace Proyecto2.Models.Api;

public class AuditLogItemDto
{
    public DateTimeOffset FechaUtc { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? IpAddress { get; set; }
}
