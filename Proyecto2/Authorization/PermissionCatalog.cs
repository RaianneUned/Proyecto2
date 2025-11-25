using System.Collections.Generic;
using System.Linq;

namespace Proyecto2.Authorization;

public static class PermissionCodes
{
    public const string ManageUsers = "users.manage";
    public const string ManageRoles = "roles.manage";
    public const string ManageEvaluaciones = "evaluaciones.manage";
    public const string ManageEstudiantes = "estudiantes.manage";
    public const string ManageCursos = "cursos.manage";
    public const string ViewEstadisticas = "estadisticas.view";
    public const string ViewHistorial = "historial.view";
    public const string ViewAuditLogs = "bitacora.view";
}

public static class PermissionCatalog
{
    public static readonly PermissionDefinition ManageUsers = new(
        PermissionCodes.ManageUsers,
        "Administrar usuarios",
        "Crear y editar usuarios, así como asignar roles.");

    public static readonly PermissionDefinition ManageRoles = new(
        PermissionCodes.ManageRoles,
        "Administrar roles",
        "Crear roles y definir permisos disponibles.");

    public static readonly PermissionDefinition ManageEvaluaciones = new(
        PermissionCodes.ManageEvaluaciones,
        "Gestionar evaluaciones",
        "Registrar o editar evaluaciones de los estudiantes.");

    public static readonly PermissionDefinition ManageEstudiantes = new(
        PermissionCodes.ManageEstudiantes,
        "Gestionar estudiantes",
        "Crear o actualizar expedientes de estudiantes.");

    public static readonly PermissionDefinition ManageCursos = new(
        PermissionCodes.ManageCursos,
        "Gestionar cursos",
        "Crear o actualizar la oferta de cursos disponible en el sistema.");

    public static readonly PermissionDefinition ViewEstadisticas = new(
        PermissionCodes.ViewEstadisticas,
        "Ver estadísticas",
        "Acceder a los reportes y estadísticas consolidadas.");

    public static readonly PermissionDefinition ViewHistorial = new(
        PermissionCodes.ViewHistorial,
        "Ver historial académico",
        "Consultar el historial académico completo de los estudiantes.");

    public static readonly PermissionDefinition ViewAuditLogs = new(
        PermissionCodes.ViewAuditLogs,
        "Ver bitácora",
        "Consultar la bitácora de acciones del sistema.");

    public static IReadOnlyList<PermissionDefinition> All { get; } = new[]
    {
        ManageUsers,
        ManageRoles,
        ManageEvaluaciones,
        ManageEstudiantes,
        ManageCursos,
        ViewEstadisticas,
        ViewHistorial,
        ViewAuditLogs
    };

    public static IReadOnlyDictionary<string, PermissionDefinition> ByCode { get; } =
        All.ToDictionary(p => p.Code);

    private static readonly IReadOnlyList<SystemRoleDefinition> SystemRoles = new[]
    {
        new SystemRoleDefinition(
            "Administrador",
            "Acceso total a todos los módulos del sistema.",
            All.Select(p => p.Code).ToArray()),
        new SystemRoleDefinition(
            "Coordinador Académico",
            "Gestiona cursos, estudiantes y evaluaciones además de consultar reportes.",
            new[]
            {
                PermissionCodes.ManageCursos,
                PermissionCodes.ManageEstudiantes,
                PermissionCodes.ManageEvaluaciones,
                PermissionCodes.ViewEstadisticas,
                PermissionCodes.ViewHistorial,
                PermissionCodes.ViewAuditLogs
            }),
        new SystemRoleDefinition(
            "Docente",
            "Puede gestionar evaluaciones propias y consultar historiales.",
            new[]
            {
                PermissionCodes.ManageEvaluaciones,
                PermissionCodes.ViewHistorial
            }),
        new SystemRoleDefinition(
            "Consulta Historial",
            "Solo permite visualizar el historial académico de los estudiantes asignados.",
            new[]
            {
                PermissionCodes.ViewHistorial
            })
    };

    public static IReadOnlyList<SystemRoleDefinition> GetSystemRoles() => SystemRoles;
}

public record PermissionDefinition(string Code, string Name, string Description);

public record SystemRoleDefinition(string Name, string Description, IReadOnlyCollection<string> Permissions);

public static class CustomClaimTypes
{
    public const string Permission = "permission";
    public const string StudentId = "student_id";
}
