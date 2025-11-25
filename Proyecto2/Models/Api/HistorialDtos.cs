using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class HistorialResponseDto
{
    public HistorialEstudianteApiDto Estudiante { get; set; } = new();
    public List<HistorialChartPointApiDto> Chart { get; set; } = new();
}

public class HistorialEstudianteApiDto
{
    public Guid EstudianteId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<ViewModels.HistorialCuatrimestreDto> Cuatrimestres { get; set; } = new();
}

public class HistorialChartPointApiDto
{
    public string Label { get; set; } = string.Empty;
    public decimal Promedio { get; set; }
}
