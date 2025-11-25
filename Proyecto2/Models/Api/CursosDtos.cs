using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class CursoListItemDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Cuatrimestre { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public bool TieneEstudiantes { get; set; }
    public List<CursoHorarioResponseDto> Horarios { get; set; } = new();
    public List<string> DocentesAsignados { get; set; } = new();
}

public class CursoDetailDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public Guid CuatrimestreId { get; set; }
    public bool TieneEstudiantes { get; set; }
    public List<CursoHorarioResponseDto> Horarios { get; set; } = new();
}

public class CursoHorarioResponseDto
{
    public DayOfWeek Dia { get; set; }
    public TimeSpan HoraInicio { get; set; }
    public TimeSpan HoraFin { get; set; }
}

public class CursoCuatrimestreDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
}

public class CursoCreateRequest
{
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Creditos { get; set; }
    public Guid CuatrimestreId { get; set; }
    public List<CursoHorarioRequestDto> Horarios { get; set; } = new();
}

public class CursoEditRequest : CursoCreateRequest
{
}

public class CursoHorarioRequestDto
{
    public DayOfWeek? Dia { get; set; }
    public TimeSpan? HoraInicio { get; set; }
    public TimeSpan? HoraFin { get; set; }
}

public class CursoGestionResponseDto
{
    public List<CursoResumenOptionDto> Cursos { get; set; } = new();
    public Guid CursoSeleccionado { get; set; }
    public List<CursoDocenteItemDto> DocentesAsignados { get; set; } = new();
    public List<DocenteOptionDto> DocentesDisponibles { get; set; } = new();
}

public class CursoResumenOptionDto
{
    public Guid Id { get; set; }
    public string Texto { get; set; } = string.Empty;
}

public class CursoDocenteItemDto
{
    public Guid DocenteId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Email { get; set; }
}

public class DocenteOptionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class AsignarDocenteRequestDto
{
    public Guid DocenteId { get; set; }
}
