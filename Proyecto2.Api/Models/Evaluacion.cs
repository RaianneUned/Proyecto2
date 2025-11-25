using System;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models;

public class Evaluacion
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid EstudianteId { get; set; }

    public Estudiante? Estudiante { get; set; }

    [Required]
    public Guid CursoId { get; set; }

    public Curso? Curso { get; set; }

    [Required]
    public Guid CuatrimestreId { get; set; }

    public Cuatrimestre? Cuatrimestre { get; set; }

    [Required]
    public Guid DocenteId { get; set; }

    public Docente? Docente { get; set; }

    [Range(0, 100, ErrorMessage = "La nota debe estar entre 0 y 100.")]
    public decimal Nota { get; set; }

    [StringLength(1000)]
    public string? Observaciones { get; set; }

    [Required]
    [StringLength(100)]
    public string TipoParticipacion { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Estado { get; set; } = string.Empty;

    public DateTimeOffset RegistradaEnUtc { get; set; } = DateTimeOffset.UtcNow;
}
