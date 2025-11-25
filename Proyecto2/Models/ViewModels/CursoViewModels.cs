using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.ViewModels;

public class CursoHorarioInput
{
    public DayOfWeek? Dia { get; set; }

    public TimeSpan? HoraInicio { get; set; }

    public TimeSpan? HoraFin { get; set; }
}

public abstract class CursoFormBase
{
    [Required]
    [StringLength(20)]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required]
    [StringLength(500)]
    [Display(Name = "Descripción")]
    public string Descripcion { get; set; } = string.Empty;

    [Range(1, 30, ErrorMessage = "Los créditos deben estar entre 1 y 30.")]
    [Display(Name = "Créditos")]
    public int Creditos { get; set; }

    [Required]
    [Display(Name = "Cuatrimestre")]
    public Guid CuatrimestreId { get; set; }

    public IList<CuatrimestreOption> Cuatrimestres { get; set; } = new List<CuatrimestreOption>();

    public bool TieneEstudiantes { get; set; }

    public IList<CursoHorarioInput> Horarios { get; set; } = new List<CursoHorarioInput>();
}

public class CursoCreateViewModel : CursoFormBase
{
}

public class CursoEditViewModel : CursoFormBase
{
    public Guid Id { get; set; }
}

public class CursoListItemViewModel
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Cuatrimestre { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public bool TieneEstudiantes { get; set; }
    public IList<CursoHorarioViewModel> Horarios { get; set; } = new List<CursoHorarioViewModel>();
    public IList<string> DocentesAsignados { get; set; } = new List<string>();
}

public record CursoHorarioViewModel(DayOfWeek Dia, TimeSpan HoraInicio, TimeSpan HoraFin);

public class CursoGestionViewModel
{
    public IList<CursoResumenOption> Cursos { get; set; } = new List<CursoResumenOption>();

    public Guid? CursoIdSeleccionado { get; set; }

    public IList<CursoDocenteItemViewModel> DocentesAsignados { get; set; } = new List<CursoDocenteItemViewModel>();

    public IList<DocenteOptionViewModel> DocentesDisponibles { get; set; } = new List<DocenteOptionViewModel>();

    public CursoDocenteForm NuevaAsignacion { get; set; } = new();
}

public class CursoResumenOption
{
    public Guid Id { get; set; }
    public string Texto { get; set; } = string.Empty;
}

public class CursoDocenteItemViewModel
{
    public Guid DocenteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class DocenteOptionViewModel
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class CursoDocenteForm
{
    [Required]
    public Guid CursoId { get; set; }

    [Required]
    public Guid DocenteId { get; set; }
}
