using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Data;
using Proyecto2.Models;

namespace Proyecto2.Api.Services;

public interface IDocenteAuthService
{
    Task<DocenteSignInResult> SignInAsync(string userName, string password);
}

public class DocenteAuthService : IDocenteAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<DocenteAuthService> _logger;
    private readonly IPasswordHasher _passwordHasher;
    private readonly int _maxFailedAttempts;
    private readonly TimeSpan _lockoutDuration;

    public DocenteAuthService(
        ApplicationDbContext context,
        ILogger<DocenteAuthService> logger,
        IPasswordHasher passwordHasher,
        int maxFailedAttempts,
        TimeSpan lockoutDuration)
    {
        _context = context;
        _logger = logger;
        _passwordHasher = passwordHasher;
        _maxFailedAttempts = Math.Max(1, maxFailedAttempts);
        _lockoutDuration = lockoutDuration < TimeSpan.Zero ? TimeSpan.Zero : lockoutDuration;
    }

    public async Task<DocenteSignInResult> SignInAsync(string userName, string password)
    {
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
        {
            return DocenteSignInResult.Invalid("Usuario o contraseña incorrectos.");
        }

        var docente = await _context.Docentes
            .Include(d => d.DocenteRoles)
                .ThenInclude(dr => dr.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
            .SingleOrDefaultAsync(d => d.UserName == userName);

        if (docente is null)
        {
            return DocenteSignInResult.Invalid("Usuario o contraseña incorrectos.");
        }

        var utcNow = DateTimeOffset.UtcNow;

        if (docente.LockoutEndUtc is not null && docente.LockoutEndUtc > utcNow)
        {
            var remaining = docente.LockoutEndUtc.Value - utcNow;
            return DocenteSignInResult.LockedOut($"La cuenta está bloqueada temporalmente. Intenta nuevamente en {Math.Ceiling(remaining.TotalMinutes)} minuto(s).");
        }

        if (!_passwordHasher.VerifyPassword(docente.PasswordHash, password))
        {
            docente.FailedAttempts += 1;

            if (docente.FailedAttempts >= _maxFailedAttempts)
            {
                docente.LockoutEndUtc = utcNow.Add(_lockoutDuration);
                docente.FailedAttempts = 0;
            }

            await _context.SaveChangesAsync();

            return docente.LockoutEndUtc is not null && docente.LockoutEndUtc > utcNow
                ? DocenteSignInResult.LockedOut("La cuenta está bloqueada temporalmente por múltiples intentos. Intenta más tarde.")
                : DocenteSignInResult.Invalid("Usuario o contraseña incorrectos.");
        }

        docente.FailedAttempts = 0;
        docente.LockoutEndUtc = null;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Docente {UserName} autenticado correctamente.", userName);

        return DocenteSignInResult.Success(docente);
    }
}

public record DocenteSignInResult(bool Succeeded, bool IsLockedOut, Docente? Docente, string Message)
{
    public static DocenteSignInResult Success(Docente docente) => new(true, false, docente, string.Empty);
    public static DocenteSignInResult Invalid(string message) => new(false, false, null, message);
    public static DocenteSignInResult LockedOut(string message) => new(false, true, null, message);
}
