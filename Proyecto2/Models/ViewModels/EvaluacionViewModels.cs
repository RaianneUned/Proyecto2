using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.ViewModels;

public class EvaluacionPageViewModel
{
    public IReadOnlyList<string> TipoParticipacionOptions { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> EstadoOptions { get; init; } = Array.Empty<string>();

    public decimal NotaMinima { get; init; } = 0m;

    public decimal NotaMaxima { get; init; } = 100m;
}

public record EstudianteBusquedaItem(Guid Id, string NombreCompleto, string Identificacion, string Email);

public record CursoEvaluacionDto(Guid Id, string Codigo, string Nombre, EvaluacionResumenDto? EvaluacionActual);

public record EstudianteDetalleDto(
    Guid Id,
    Guid CuatrimestreId,
    string NombreCompleto,
    string Identificacion,
    string Email,
    string CuatrimestreNombre,
    IReadOnlyList<CursoEvaluacionDto> Cursos,
    EvaluacionResumenDto? UltimaEvaluacion);

public record EvaluacionResumenDto(
    Guid Id,
    Guid CursoId,
    decimal Nota,
    string TipoParticipacion,
    string Estado,
    string? Observaciones,
    DateTimeOffset RegistradaEnUtc);

public class EvaluacionRegistroRequest
{
    [Required]
    public Guid EstudianteId { get; set; }

    [Required]
    public Guid CursoId { get; set; }

    [Required]
    public Guid CuatrimestreId { get; set; }

    [Range(0, 100, ErrorMessage = "La nota debe estar entre 0 y 100.")]
    public decimal Nota { get; set; }

    [Required]
    [StringLength(100)]
    public string TipoParticipacion { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string Estado { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Observaciones { get; set; }
}
