using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Proyecto2.Data;
using Proyecto2.Models;

namespace Proyecto2.Api.Services;

public interface IAuditLogger
{
    Task LogAsync(string modulo, string accion, string? descripcion = null);
}

public class AuditLogger : IAuditLogger
{
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuditLogger(ApplicationDbContext context, IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task LogAsync(string modulo, string accion, string? descripcion = null)
    {
        try
        {
            var httpContext = _httpContextAccessor.HttpContext;
            var user = httpContext?.User;
            Guid? userId = null;
            string userName = "api";
            if (user?.Identity?.IsAuthenticated ?? false)
            {
                var idClaim = user.FindFirstValue(ClaimTypes.NameIdentifier);
                if (Guid.TryParse(idClaim, out var parsed))
                {
                    userId = parsed;
                }
                userName = user.Identity?.Name ?? userName;
            }

            var ip = httpContext?.Connection.RemoteIpAddress?.ToString();

            var log = new AuditLog
            {
                UsuarioId = userId,
                UsuarioNombre = userName,
                Accion = accion,
                Modulo = modulo,
                Descripcion = descripcion,
                IpAddress = ip,
                FechaUtc = DateTimeOffset.UtcNow
            };

            _context.AuditLogs.Add(log);
            await _context.SaveChangesAsync();
        }
        catch
        {
            // evitar que un fallo de bitácora afecte la operación principal
        }
    }
}
