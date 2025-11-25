using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class CuatrimestreEstadisticaDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public List<CursoEstadisticaDto> Cursos { get; set; } = new();
}

public class CursoEstadisticaDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public class EstadisticasResumenResponseDto
{
    public CursoEstadisticaDto Curso { get; set; } = new();
    public EstadisticasResumenDto Resumen { get; set; } = new(Guid.Empty, Guid.Empty, 0, 0, 0, 0, 0, 0, 0, 0, 0);
}

public record EstadisticasResumenDto(
    Guid CuatrimestreId,
    Guid CursoId,
    int TotalInscritos,
    int TotalParticipantes,
    decimal PorcentajeParticipacion,
    int TotalAprobados,
    int TotalReprobados,
    int TotalPendientes,
    decimal PorcentajeAprobados,
    decimal PorcentajeReprobados,
    decimal PorcentajePendientes);
