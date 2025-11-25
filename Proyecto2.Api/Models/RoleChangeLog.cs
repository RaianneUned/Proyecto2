using System;

namespace Proyecto2.Models;

public class RoleChangeLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ActorDocenteId { get; set; }

    public string ActorUserName { get; set; } = string.Empty;

    public Guid TargetDocenteId { get; set; }

    public string TargetUserName { get; set; } = string.Empty;

    public string Details { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
