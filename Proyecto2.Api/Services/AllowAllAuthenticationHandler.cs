using System;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Proyecto2.Authorization;
using Proyecto2.Data;
using Microsoft.EntityFrameworkCore;

namespace Proyecto2.Api.Services;

public class AllowAllAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly ApplicationDbContext _context;

    public AllowAllAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        ISystemClock clock,
        ApplicationDbContext context) : base(options, logger, encoder, clock)
    {
        _context = context;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var docente = _context.Docentes
            .AsNoTracking()
            .OrderBy(d => d.CreatedAtUtc)
            .Select(d => new { d.Id, d.UserName })
            .FirstOrDefault();

        var docenteId = docente?.Id ?? Guid.Empty;
        var docenteNombre = string.IsNullOrWhiteSpace(docente?.UserName) ? "dev-user" : docente!.UserName!;

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, docenteNombre),
            new Claim(ClaimTypes.NameIdentifier, docenteId.ToString())
        };
        // Agregar todos los permisos para simplificar pruebas en desarrollo.
        foreach (var p in PermissionCatalog.All)
        {
            claims.Add(new Claim(CustomClaimTypes.Permission, p.Code));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
