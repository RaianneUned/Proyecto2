using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models;

public class Curso
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    [StringLength(20)]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, 30)]
    public int Creditos { get; set; }

    [Required]
    public Guid CuatrimestreId { get; set; }

    public Cuatrimestre? Cuatrimestre { get; set; }

    public Guid? CreadoPorId { get; set; }

    public Docente? CreadoPor { get; set; }

    public DateTimeOffset CreadoEnUtc { get; set; } = DateTimeOffset.UtcNow;

    public Guid? ActualizadoPorId { get; set; }

    public Docente? ActualizadoPor { get; set; }

    public DateTimeOffset? ActualizadoEnUtc { get; set; }

    public ICollection<EstudianteCurso> EstudianteCursos { get; set; } = new List<EstudianteCurso>();

    public ICollection<Evaluacion> Evaluaciones { get; set; } = new List<Evaluacion>();

    public ICollection<CursoHorario> Horarios { get; set; } = new List<CursoHorario>();

    public ICollection<CursoDocente> DocentesAsignados { get; set; } = new List<CursoDocente>();
}
