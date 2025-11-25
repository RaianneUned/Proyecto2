using System;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models;

public class CursoHorario
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid CursoId { get; set; }

    public Curso? Curso { get; set; }

    [Required]
    public DayOfWeek Dia { get; set; }

    [Required]
    public TimeSpan HoraInicio { get; set; }

    [Required]
    public TimeSpan HoraFin { get; set; }
}
