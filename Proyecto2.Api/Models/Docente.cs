using System;
using System.Collections.Generic;

namespace Proyecto2.Models;

public class Docente
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string UserName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string? Email { get; set; }

    public int FailedAttempts { get; set; }

    public DateTimeOffset? LockoutEndUtc { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public bool MustChangePassword { get; set; }

    public Guid? EstudianteId { get; set; }

    public Estudiante? Estudiante { get; set; }

    public ICollection<Evaluacion> Evaluaciones { get; set; } = new List<Evaluacion>();

    public ICollection<DocenteRole> DocenteRoles { get; set; } = new List<DocenteRole>();

    public ICollection<Curso> CursosCreados { get; set; } = new List<Curso>();

    public ICollection<CursoDocente> CursosAsignados { get; set; } = new List<CursoDocente>();
}
