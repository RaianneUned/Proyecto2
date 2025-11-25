using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.ViewModels;

public class EstudianteFormViewModel
{
    public IList<CuatrimestreOption> Cuatrimestres { get; set; } = new List<CuatrimestreOption>();
}

public class CuatrimestreOption
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public IList<CursoOption> Cursos { get; set; } = new List<CursoOption>();
}

public class CursoOption
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public class EstudianteCreateRequest
{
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
    public DateOnly? FechaNacimiento { get; set; }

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
    public Guid? CuatrimestreId { get; set; }

    [MinLength(1, ErrorMessage = "Debes seleccionar al menos un curso.")]
    public IList<Guid> CursoIds { get; set; } = new List<Guid>();
}
