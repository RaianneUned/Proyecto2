using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Models;
using Proyecto2.Data;
using Proyecto2.Api.Services;
using Proyecto2.Authorization;

namespace Proyecto2.Api.Seed;

public static class SeedData
{
    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var passwordHasher = services.GetRequiredService<IPasswordHasher>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        await EnsurePermissionsAsync(context, logger);
        var systemRoles = await EnsureSystemRolesAsync(context, logger);

        var docenteSection = configuration.GetSection("DefaultDocente");
        var userName = docenteSection.GetValue<string>("UserName");
        var email = docenteSection.GetValue<string>("Email");
        var password = docenteSection.GetValue<string>("Password");

        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("DefaultDocente configuration is missing. Skipping seed.");
            await SeedCuatrimestresYCursosAsync(context, logger);
            return;
        }

        var existingUser = await context.Docentes
            .Include(d => d.DocenteRoles)
            .SingleOrDefaultAsync(d => d.UserName == userName);

        if (existingUser != null)
        {
            var updated = false;

            if (!string.IsNullOrWhiteSpace(email) && !string.Equals(existingUser.Email, email, StringComparison.OrdinalIgnoreCase))
            {
                existingUser.Email = email;
                updated = true;
            }

            if (!passwordHasher.VerifyPassword(existingUser.PasswordHash, password))
            {
                existingUser.PasswordHash = passwordHasher.HashPassword(password);
                updated = true;
            }

            if (existingUser.FailedAttempts != 0 || existingUser.LockoutEndUtc is not null)
            {
                existingUser.FailedAttempts = 0;
                existingUser.LockoutEndUtc = null;
                updated = true;
            }

            var roleIds = systemRoles.Select(r => r.Id).ToHashSet();
            var missingRoles = systemRoles.Where(r => !existingUser.DocenteRoles.Any(dr => dr.RoleId == r.Id)).ToList();
            foreach (var role in missingRoles)
            {
                existingUser.DocenteRoles.Add(new DocenteRole
                {
                    RoleId = role.Id
                });
                updated = true;
            }

            if (updated)
            {
                await context.SaveChangesAsync();
                logger.LogInformation("Usuario por defecto actualizado.");
            }
        }
        else
        {
            var docente = new Docente
            {
                UserName = userName,
                Email = email,
                PasswordHash = passwordHasher.HashPassword(password),
                FailedAttempts = 0,
                LockoutEndUtc = null
            };

            foreach (var role in systemRoles)
            {
                docente.DocenteRoles.Add(new DocenteRole { RoleId = role.Id });
            }

            context.Docentes.Add(docente);
            await context.SaveChangesAsync();
            logger.LogInformation("Usuario por defecto creado.");
        }

        await SeedCuatrimestresYCursosAsync(context, logger);
        await EnsureStudentConsultaHistorialRoleAsync(context, logger);
    }

    private static async Task EnsurePermissionsAsync(ApplicationDbContext context, ILogger logger)
    {
        var existing = await context.Permissions.AsNoTracking().Select(p => p.Code).ToListAsync();
        var toAdd = PermissionCatalog.All.Where(p => !existing.Contains(p.Code, StringComparer.OrdinalIgnoreCase));
        foreach (var permission in toAdd)
        {
            context.Permissions.Add(new Permission
            {
                Code = permission.Code,
                Name = permission.Name,
                Description = permission.Description
            });
        }

        if (context.ChangeTracker.HasChanges())
        {
            await context.SaveChangesAsync();
            logger.LogInformation("Permisos actualizados.");
        }
    }

    private static async Task<IList<Role>> EnsureSystemRolesAsync(ApplicationDbContext context, ILogger logger)
    {
        var roles = await context.Roles.Include(r => r.RolePermissions).ToListAsync();
        var systemRoles = PermissionCatalog.GetSystemRoles();
        foreach (var roleDefinition in systemRoles)
        {
            var role = roles.SingleOrDefault(r => string.Equals(r.Name, roleDefinition.Name, StringComparison.OrdinalIgnoreCase));
            if (role is null)
            {
                role = new Role
                {
                    Id = Guid.NewGuid(),
                    Name = roleDefinition.Name,
                    Description = roleDefinition.Description,
                    IsSystem = true,
                    CreatedAtUtc = DateTimeOffset.UtcNow
                };
                context.Roles.Add(role);
                roles.Add(role);
                logger.LogInformation("Rol {Role} creado.", roleDefinition.Name);
            }

            var permissionCodes = roleDefinition.Permissions.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var permissions = await context.Permissions
                .Where(p => permissionCodes.Contains(p.Code))
                .ToListAsync();

            foreach (var permission in permissions)
            {
                if (!role.RolePermissions.Any(rp => rp.PermissionId == permission.Id))
                {
                    role.RolePermissions.Add(new RolePermission
                    {
                        PermissionId = permission.Id
                    });
                }
            }
        }

        await context.SaveChangesAsync();
        return roles;
    }

    private static async Task SeedCuatrimestresYCursosAsync(ApplicationDbContext context, ILogger logger)
    {
        if (!await context.Cuatrimestres.AnyAsync())
        {
            var cuatrimestres = new List<Cuatrimestre>();
            var now = DateTime.UtcNow.Year;
            for (var year = now - 1; year <= now; year++)
            {
                for (var trimester = 1; trimester <= 3; trimester++)
                {
                    cuatrimestres.Add(new Cuatrimestre
                    {
                        Id = Guid.NewGuid(),
                        Nombre = $"Cuatrimestre {trimester}",
                        Anio = year
                    });
                }
            }

            await context.Cuatrimestres.AddRangeAsync(cuatrimestres);
            await context.SaveChangesAsync();
            logger.LogInformation("Semillas de cuatrimestres creadas.");
        }

        if (await context.Cursos.AnyAsync())
        {
            return;
        }

        var cuatrimestresDisponibles = await context.Cuatrimestres
            .OrderByDescending(c => c.Anio)
            .ThenBy(c => c.Nombre)
            .ToListAsync();

        if (cuatrimestresDisponibles.Count == 0)
        {
            logger.LogWarning("No se encontraron cuatrimestres para asociar cursos de ejemplo.");
            return;
        }

        Cuatrimestre? TomarCuatrimestre(int preferenciaTrim)
        {
            var now = DateTime.UtcNow.Year;
            var preferido = cuatrimestresDisponibles.FirstOrDefault(c =>
                c.Anio == now && c.Nombre.Contains(preferenciaTrim.ToString(), StringComparison.OrdinalIgnoreCase));

            return preferido ?? cuatrimestresDisponibles.ElementAtOrDefault(preferenciaTrim - 1) ?? cuatrimestresDisponibles.First();
        }

        var cursos = new List<Curso>
        {
            new()
            {
                Codigo = "MAT101",
                Nombre = "Matemática Básica",
                Descripcion = "Fundamentos de aritmética, álgebra y razonamiento lógico.",
                Creditos = 4,
                CuatrimestreId = (TomarCuatrimestre(1) ?? cuatrimestresDisponibles.First()).Id,
                Horarios = new List<CursoHorario>
                {
                    new() { Dia = DayOfWeek.Monday, HoraInicio = new TimeSpan(8, 0, 0), HoraFin = new TimeSpan(9, 30, 0) },
                    new() { Dia = DayOfWeek.Wednesday, HoraInicio = new TimeSpan(8, 0, 0), HoraFin = new TimeSpan(9, 30, 0) }
                }
            },
            new()
            {
                Codigo = "PRO201",
                Nombre = "Programación I",
                Descripcion = "Introducción práctica al desarrollo de software con C#.",
                Creditos = 5,
                CuatrimestreId = (TomarCuatrimestre(2) ?? cuatrimestresDisponibles.First()).Id,
                Horarios = new List<CursoHorario>
                {
                    new() { Dia = DayOfWeek.Tuesday, HoraInicio = new TimeSpan(10, 0, 0), HoraFin = new TimeSpan(12, 0, 0) },
                    new() { Dia = DayOfWeek.Thursday, HoraInicio = new TimeSpan(10, 0, 0), HoraFin = new TimeSpan(12, 0, 0) }
                }
            },
            new()
            {
                Codigo = "HIS105",
                Nombre = "Historia General",
                Descripcion = "Panorama histórico mundial con enfoque crítico.",
                Creditos = 3,
                CuatrimestreId = cuatrimestresDisponibles.Last().Id,
                Horarios = new List<CursoHorario>
                {
                    new() { Dia = DayOfWeek.Friday, HoraInicio = new TimeSpan(9, 0, 0), HoraFin = new TimeSpan(11, 0, 0) }
                }
            }
        };

        await context.Cursos.AddRangeAsync(cursos);
        await context.SaveChangesAsync();
        logger.LogInformation("Semillas de cursos creadas ({Count}).", cursos.Count);
    }

    private static async Task EnsureStudentConsultaHistorialRoleAsync(ApplicationDbContext context, ILogger logger)
    {
        var consultaRole = await context.Roles
            .AsNoTracking()
            .SingleOrDefaultAsync(r => r.Name == "Consulta Historial");

        if (consultaRole is null)
        {
            return;
        }

        var docentes = await context.Docentes
            .Include(d => d.DocenteRoles)
            .Where(d => d.EstudianteId != null && !d.DocenteRoles.Any(dr => dr.RoleId == consultaRole.Id))
            .ToListAsync();

        if (!docentes.Any())
        {
            return;
        }

        foreach (var docente in docentes)
        {
            docente.DocenteRoles.Add(new DocenteRole
            {
                RoleId = consultaRole.Id
            });
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Rol 'Consulta Historial' asignado a {Count} estudiantes existentes.", docentes.Count);
    }
}
