using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models;

public class Estudiante
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [StringLength(50)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [StringLength(80)]
    public string Apellidos { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string Identificacion { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Date)]
    public DateOnly FechaNacimiento { get; set; }

    [Required]
    [StringLength(60)]
    public string Provincia { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Canton { get; set; } = string.Empty;

    [Required]
    [StringLength(60)]
    public string Distrito { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public Guid CuatrimestreId { get; set; }

    public Cuatrimestre? Cuatrimestre { get; set; }

    public ICollection<EstudianteCurso> EstudianteCursos { get; set; } = new List<EstudianteCurso>();

    public ICollection<Evaluacion> Evaluaciones { get; set; } = new List<Evaluacion>();

    public Docente? Usuario { get; set; }

    public DateTimeOffset RegistradoEnUtc { get; set; } = DateTimeOffset.UtcNow;
}
