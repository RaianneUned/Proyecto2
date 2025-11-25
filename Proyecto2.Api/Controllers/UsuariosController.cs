using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Data;
using Proyecto2.Models;
using Proyecto2.Api.Services;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ManageUsers)]
public class UsuariosController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<UsuariosController> _logger;
    private readonly IAuditLogger _auditLogger;

    public UsuariosController(
        ApplicationDbContext context,
        IPasswordHasher passwordHasher,
        ILogger<UsuariosController> logger,
        IAuditLogger auditLogger)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _logger = logger;
        _auditLogger = auditLogger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<UsuarioListDto>>>> GetUsuarios()
    {
        var usuarios = await _context.Docentes
            .AsNoTracking()
            .Include(d => d.DocenteRoles)
                .ThenInclude(dr => dr.Role)
            .OrderBy(d => d.UserName)
            .Select(d => new UsuarioListDto
            {
                Id = d.Id,
                UserName = d.UserName,
                Email = d.Email,
                Roles = d.DocenteRoles
                    .Where(dr => dr.Role != null && !string.IsNullOrWhiteSpace(dr.Role.Name))
                    .Select(dr => dr.Role!.Name!)
                    .ToList()
            })
            .ToListAsync();

        foreach (var usuario in usuarios)
        {
            usuario.Roles = usuario.Roles
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(r => r)
                .ToList();
        }

        return Ok(new ApiResponse<IEnumerable<UsuarioListDto>>
        {
            Success = true,
            Data = usuarios
        });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<UsuarioDetailDto>>> GetUsuario(Guid id)
    {
        var docente = await _context.Docentes
            .AsNoTracking()
            .Include(d => d.DocenteRoles)
                .ThenInclude(dr => dr.Role)
            .SingleOrDefaultAsync(d => d.Id == id);

        if (docente is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El usuario solicitado no existe." });
        }

        var result = new UsuarioDetailDto
        {
            Id = docente.Id,
            UserName = docente.UserName,
            Email = docente.Email,
            RoleIds = docente.DocenteRoles.Select(dr => dr.RoleId).ToList()
        };

        return Ok(new ApiResponse<UsuarioDetailDto> { Success = true, Data = result });
    }

    [HttpGet("roles")]
    public async Task<ActionResult<ApiResponse<IEnumerable<RoleOptionDto>>>> GetRoleOptions()
    {
        var roles = await _context.Roles
            .AsNoTracking()
            .OrderBy(r => r.Name)
            .Select(r => new RoleOptionDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<RoleOptionDto>> { Success = true, Data = roles });
    }

    [HttpPost]
    public async Task<IActionResult> CreateUsuario([FromBody] UsuarioCreateRequest request)
    {
        Normalize(request);

        var validation = ValidateRequest(request, requirePassword: true);
        if (!validation.Success)
        {
            return BadRequest(validation);
        }

        if (await _context.Docentes.AnyAsync(d => d.UserName == request.UserName))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un usuario con ese nombre." });
        }

        var roles = await _context.Roles
            .Where(r => request.RoleIds.Contains(r.Id))
            .ToListAsync();

        if (roles.Count != request.RoleIds.Count)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Algunos roles seleccionados no existen." });
        }

        var docente = new Docente
        {
            UserName = request.UserName!,
            Email = request.Email,
            PasswordHash = _passwordHasher.HashPassword(request.Password!),
            FailedAttempts = 0,
            LockoutEndUtc = null
        };

        foreach (var role in roles)
        {
            docente.DocenteRoles.Add(new DocenteRole
            {
                RoleId = role.Id
            });
        }

        _context.Docentes.Add(docente);
        RegistrarBitacora(docente.Id, docente.UserName ?? string.Empty, roles.Select(r => r.Name), Array.Empty<string>());

        await _context.SaveChangesAsync();
        _logger.LogInformation("Usuario {Usuario} creado vía API.", docente.UserName);
        await _auditLogger.LogAsync("Usuarios", "Crear",
            $"Usuario {docente.UserName} creado con roles: {string.Join(", ", roles.Select(r => r.Name))}");

        return Ok(new ApiResponse { Success = true, Message = "Usuario creado correctamente." });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateUsuario(Guid id, [FromBody] UsuarioUpdateRequest request)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El identificador del usuario es requerido." });
        }

        Normalize(request);

        var validation = ValidateRequest(request, requirePassword: false);
        if (!validation.Success)
        {
            return BadRequest(validation);
        }

        var docente = await _context.Docentes
            .Include(d => d.DocenteRoles)
                .ThenInclude(dr => dr.Role)
            .SingleOrDefaultAsync(d => d.Id == id);

        if (docente is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El usuario especificado no existe." });
        }

        if (await _context.Docentes.AnyAsync(d => d.Id != docente.Id && d.UserName == request.UserName))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe otro usuario con ese nombre." });
        }

        docente.UserName = request.UserName!;
        docente.Email = request.Email;

        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            docente.PasswordHash = _passwordHasher.HashPassword(request.Password);
            docente.FailedAttempts = 0;
            docente.LockoutEndUtc = null;
        }

        var selectedRoleIds = request.RoleIds.ToHashSet();
        var rolesToRemove = docente.DocenteRoles
            .Where(dr => !selectedRoleIds.Contains(dr.RoleId))
            .ToList();

        var removedRoleNames = rolesToRemove
            .Select(dr => dr.Role?.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name!)
            .ToList();

        foreach (var docenteRole in rolesToRemove)
        {
            docente.DocenteRoles.Remove(docenteRole);
        }

        var currentRoleIds = docente.DocenteRoles.Select(dr => dr.RoleId).ToHashSet();
        var rolesToAdd = await _context.Roles
            .Where(r => selectedRoleIds.Contains(r.Id) && !currentRoleIds.Contains(r.Id))
            .ToListAsync();

        foreach (var role in rolesToAdd)
        {
            docente.DocenteRoles.Add(new DocenteRole
            {
                RoleId = role.Id,
                DocenteId = docente.Id
            });
        }

        RegistrarBitacora(docente.Id, docente.UserName ?? string.Empty, rolesToAdd.Select(r => r.Name), removedRoleNames);

        await _context.SaveChangesAsync();
        _logger.LogInformation("Usuario {Usuario} actualizado vía API.", docente.UserName);
        var agregadoTexto = rolesToAdd.Any() ? $"Roles agregados: {string.Join(", ", rolesToAdd.Select(r => r.Name))}" : null;
        var removidoTexto = removedRoleNames.Any() ? $"Roles removidos: {string.Join(", ", removedRoleNames)}" : null;
        var descripcion = string.Join(" | ", new[] { agregadoTexto, removidoTexto }.Where(s => !string.IsNullOrWhiteSpace(s)));
        await _auditLogger.LogAsync("Usuarios", "Actualizar",
            string.IsNullOrWhiteSpace(descripcion)
                ? $"Usuario {docente.UserName} actualizado."
                : $"Usuario {docente.UserName} actualizado. {descripcion}");

        return Ok(new ApiResponse { Success = true, Message = "Usuario actualizado correctamente." });
    }

    private static void Normalize(UsuarioBaseRequest request)
    {
        request.UserName = (request.UserName ?? string.Empty).Trim();
        request.Email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
        request.RoleIds ??= new List<Guid>();
    }

    private ApiResponse ValidateRequest(UsuarioBaseRequest request, bool requirePassword)
    {
        if (string.IsNullOrWhiteSpace(request.UserName))
        {
            return new ApiResponse { Success = false, Message = "El nombre de usuario es requerido." };
        }

        if (request.RoleIds is null || request.RoleIds.Count == 0)
        {
            return new ApiResponse { Success = false, Message = "Debes seleccionar al menos un rol." };
        }

        var needsPasswordValidation = requirePassword || !string.IsNullOrWhiteSpace(request.Password);
        if (!needsPasswordValidation)
        {
            return ApiResponseSuccess();
        }

        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return new ApiResponse { Success = false, Message = "Debes ingresar una contraseña." };
        }

        if (request.Password.Length < 6)
        {
            return new ApiResponse { Success = false, Message = "La contraseña debe tener al menos 6 caracteres." };
        }

        if (!string.Equals(request.Password, request.ConfirmPassword, StringComparison.Ordinal))
        {
            return new ApiResponse { Success = false, Message = "La confirmación de contraseña no coincide." };
        }

        return ApiResponseSuccess();

        static ApiResponse ApiResponseSuccess() => new() { Success = true };
    }

    private void RegistrarBitacora(Guid targetId, string targetUserName, IEnumerable<string?> addedRoles, IEnumerable<string?> removedRoles)
    {
        var addedList = addedRoles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!.Trim())
            .ToList();

        var removedList = removedRoles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r!.Trim())
            .ToList();

        if (!addedList.Any() && !removedList.Any())
        {
            return;
        }

        Guid? actorId = null;
        var actorClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(actorClaim, out var parsed))
        {
            actorId = parsed;
        }

        var detailsParts = new List<string>();
        if (addedList.Any())
        {
            detailsParts.Add($"Roles agregados: {string.Join(", ", addedList)}");
        }

        if (removedList.Any())
        {
            detailsParts.Add($"Roles removidos: {string.Join(", ", removedList)}");
        }

        _context.RoleChangeLogs.Add(new RoleChangeLog
        {
            ActorDocenteId = actorId,
            ActorUserName = User.Identity?.Name ?? "sistema",
            TargetDocenteId = targetId,
            TargetUserName = targetUserName,
            Details = string.Join(" | ", detailsParts),
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
    }
}

public class UsuarioListDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<string> Roles { get; set; } = new();
}

public class UsuarioDetailDto
{
    public Guid Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public List<Guid> RoleIds { get; set; } = new();
}

public class RoleOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public abstract class UsuarioBaseRequest
{
    [Required(ErrorMessage = "El nombre de usuario es requerido.")]
    public string? UserName { get; set; }

    [EmailAddress(ErrorMessage = "El correo no es válido.")]
    public string? Email { get; set; }

    public string? Password { get; set; }

    public string? ConfirmPassword { get; set; }

    public List<Guid> RoleIds { get; set; } = new();
}

public class UsuarioCreateRequest : UsuarioBaseRequest
{
}

public class UsuarioUpdateRequest : UsuarioBaseRequest
{
}
