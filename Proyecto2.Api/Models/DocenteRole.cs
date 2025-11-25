using System;

namespace Proyecto2.Models;

public class DocenteRole
{
    public Guid DocenteId { get; set; }

    public Docente Docente { get; set; } = null!;

    public Guid RoleId { get; set; }

    public Role Role { get; set; } = null!;
}
