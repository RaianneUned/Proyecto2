using System;
using System.Collections.Generic;

namespace Proyecto2.Models.ViewModels;

public class HistorialCursoDto
{
    public Guid CursoId { get; set; }

    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public decimal? Nota { get; set; }

    public string Estado { get; set; } = string.Empty;

    public DateTimeOffset? FechaRegistro { get; set; }
}

public class HistorialCuatrimestreDto
{
    public Guid CuatrimestreId { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public int Anio { get; set; }

    public List<HistorialCursoDto> Cursos { get; set; } = new();
}

public class HistorialEstudianteDto
{
    public Guid EstudianteId { get; set; }

    public string NombreCompleto { get; set; } = string.Empty;

    public string Identificacion { get; set; } = string.Empty;

    public string? Email { get; set; }

    public List<HistorialCuatrimestreDto> Cuatrimestres { get; set; } = new();
}

public class HistorialChartPointDto
{
    public string Label { get; set; } = string.Empty;

    public decimal Promedio { get; set; }
}
