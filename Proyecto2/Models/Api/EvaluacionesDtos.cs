using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class EvaluacionPageOptionsDto
{
    public string[] TipoParticipacion { get; set; } = Array.Empty<string>();
    public string[] Estados { get; set; } = Array.Empty<string>();
}

public record EstudianteBusquedaDto(Guid Id, string NombreCompleto, string Identificacion, string? Email);

public record EvaluacionRegistroResponseDto
{
    public EvaluacionResumenApiDto? Evaluacion { get; set; }
    public CursoSimpleDto Curso { get; set; } = default!;
}

public record CursoSimpleDto(Guid Id, string Nombre, string Codigo);

public record EstudianteDetalleApiDto(
    Guid EstudianteId,
    Guid CuatrimestreId,
    string NombreCompleto,
    string Identificacion,
    string? Email,
    string? CuatrimestreNombre,
    IList<CursoEvaluacionApiDto> Cursos,
    EvaluacionResumenApiDto? UltimaEvaluacion);

public record CursoEvaluacionApiDto(
    Guid CursoId,
    string Codigo,
    string Nombre,
    EvaluacionResumenApiDto? Evaluacion);

public record EvaluacionResumenApiDto(
    Guid EvaluacionId,
    Guid CursoId,
    decimal Nota,
    string TipoParticipacion,
    string Estado,
    string? Observaciones,
    DateTimeOffset RegistradaEnUtc);
