using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models;

public class Cuatrimestre
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [StringLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [Range(2000, 2100)]
    public int Anio { get; set; }

    public ICollection<Curso> Cursos { get; set; } = new List<Curso>();
    public ICollection<Estudiante> Estudiantes { get; set; } = new List<Estudiante>();
    public ICollection<Evaluacion> Evaluaciones { get; set; } = new List<Evaluacion>();
}
