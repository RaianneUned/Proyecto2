using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;
using Proyecto2.Models;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ViewAuditLogs)]
public class BitacoraController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public BitacoraController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<AuditLogItemDto>>>> GetLogs([FromQuery] AuditLogFilterDto filter)
    {
        var query = _context.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Usuario))
        {
            var usuario = filter.Usuario.Trim();
            query = query.Where(log => EF.Functions.Like(log.UsuarioNombre, $"%{usuario}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.Accion))
        {
            var accion = filter.Accion.Trim();
            query = query.Where(log => EF.Functions.Like(log.Accion, $"%{accion}%"));
        }

        if (!string.IsNullOrWhiteSpace(filter.Modulo))
        {
            var modulo = filter.Modulo.Trim();
            query = query.Where(log => EF.Functions.Like(log.Modulo, $"%{modulo}%"));
        }

        if (filter.Desde.HasValue)
        {
            var desdeUtc = filter.Desde.Value.ToDateTime(TimeOnly.MinValue);
            query = query.Where(log => log.FechaUtc >= desdeUtc);
        }

        if (filter.Hasta.HasValue)
        {
            var hasta = filter.Hasta.Value.ToDateTime(TimeOnly.MinValue).AddDays(1);
            query = query.Where(log => log.FechaUtc < hasta);
        }

        var registros = await query
            .OrderByDescending(log => log.FechaUtc)
            .Take(500)
            .Select(log => new AuditLogItemDto
            {
                FechaUtc = log.FechaUtc,
                Usuario = log.UsuarioNombre,
                Accion = log.Accion,
                Modulo = log.Modulo,
                Descripcion = log.Descripcion,
                IpAddress = log.IpAddress
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<AuditLogItemDto>>
        {
            Success = true,
            Data = registros
        });
    }

    [HttpPost]
    public async Task<IActionResult> CrearRegistro([FromBody] AuditLogCreateRequest request)
    {
        if (!ModelState.IsValid)
        {
            var firstError = ModelState.Values.SelectMany(v => v.Errors).FirstOrDefault()?.ErrorMessage
                ?? "Los datos enviados no son válidos.";
            return BadRequest(new ApiResponse { Success = false, Message = firstError });
        }

        Guid? usuarioId = null;
        var usuarioNombre = "Sistema";
        if (User.Identity?.IsAuthenticated ?? false)
        {
            if (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var parsed))
            {
                usuarioId = parsed;
            }

            usuarioNombre = User.Identity?.Name ?? usuarioNombre;
        }

        var log = new AuditLog
        {
            UsuarioId = usuarioId,
            UsuarioNombre = usuarioNombre,
            Modulo = request.Modulo.Trim(),
            Accion = request.Accion.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(request.Descripcion) ? null : request.Descripcion.Trim(),
            FechaUtc = DateTimeOffset.UtcNow,
            IpAddress = string.IsNullOrWhiteSpace(request.IpAddress)
                ? HttpContext.Connection.RemoteIpAddress?.ToString()
                : request.IpAddress
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();

        return Ok(new ApiResponse { Success = true, Message = "Registro creado en la bitácora." });
    }
}

public class AuditLogFilterDto
{
    public string? Usuario { get; set; }
    public string? Accion { get; set; }
    public string? Modulo { get; set; }
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
}

public class AuditLogItemDto
{
    public DateTimeOffset FechaUtc { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? IpAddress { get; set; }
}

public class AuditLogCreateRequest
{
    [Required(ErrorMessage = "El módulo es requerido.")]
    [StringLength(100)]
    public string Modulo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La acción es requerida.")]
    [StringLength(150)]
    public string Accion { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    [StringLength(100)]
    public string? IpAddress { get; set; }
}
