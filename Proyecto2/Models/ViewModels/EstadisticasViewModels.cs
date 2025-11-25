using System;
using System.Collections.Generic;

namespace Proyecto2.Models.ViewModels;

public class EstadisticasPageViewModel
{
    public IList<CuatrimestreOption> Cuatrimestres { get; set; } = new List<CuatrimestreOption>();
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
