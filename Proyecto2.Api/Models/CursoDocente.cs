using System;

namespace Proyecto2.Models;

public class CursoDocente
{
    public Guid CursoId { get; set; }

    public Curso? Curso { get; set; }

    public Guid DocenteId { get; set; }

    public Docente? Docente { get; set; }

    public DateTimeOffset AsignadoEnUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? AsignadoPorId { get; set; }
}
