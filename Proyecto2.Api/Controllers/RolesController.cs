using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto2.Authorization;
using Proyecto2.Api.Services;
using Proyecto2.Data;
using Proyecto2.Models;

namespace Proyecto2.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = PermissionCodes.ManageRoles)]
public class RolesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RolesController> _logger;
    private readonly IAuditLogger _auditLogger;

    public RolesController(ApplicationDbContext context, ILogger<RolesController> logger, IAuditLogger auditLogger)
    {
        _context = context;
        _logger = logger;
        _auditLogger = auditLogger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<IEnumerable<RoleListDto>>>> GetRoles()
    {
        var roles = await _context.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
                .ThenInclude(rp => rp.Permission)
            .OrderBy(r => r.Name)
            .Select(r => new RoleListDto
            {
                Id = r.Id,
                Name = r.Name,
                Description = r.Description,
                Permissions = r.RolePermissions
                    .Select(rp => rp.Permission!.Code)
                    .Where(code => !string.IsNullOrWhiteSpace(code))
                    .OrderBy(code => code)
                    .ToList()
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<RoleListDto>> { Success = true, Data = roles });
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ApiResponse<RoleDetailDto>>> GetRole(Guid id)
    {
        var role = await _context.Roles
            .AsNoTracking()
            .Include(r => r.RolePermissions)
            .SingleOrDefaultAsync(r => r.Id == id);

        if (role is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El rol solicitado no existe." });
        }

        var dto = new RoleDetailDto
        {
            Id = role.Id,
            Name = role.Name,
            Description = role.Description,
            PermissionIds = role.RolePermissions.Select(rp => rp.PermissionId).ToList()
        };

        return Ok(new ApiResponse<RoleDetailDto> { Success = true, Data = dto });
    }

    [HttpGet("permissions")]
    public async Task<ActionResult<ApiResponse<IEnumerable<PermissionOptionDto>>>> GetPermissions()
    {
        var permissions = await _context.Permissions
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .Select(p => new PermissionOptionDto
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                Description = p.Description
            })
            .ToListAsync();

        return Ok(new ApiResponse<IEnumerable<PermissionOptionDto>> { Success = true, Data = permissions });
    }

    [HttpPost]
    public async Task<IActionResult> CreateRole([FromBody] RoleRequest request)
    {
        Normalize(request);
        var validation = Validate(request);
        if (!validation.Success)
        {
            return BadRequest(validation);
        }

        if (await _context.Roles.AnyAsync(r => r.Name == request.Name!))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe un rol con ese nombre." });
        }

        var permissions = await _context.Permissions
            .Where(p => request.PermissionIds.Contains(p.Id))
            .ToListAsync();

        if (permissions.Count != request.PermissionIds.Count)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "Algún permiso seleccionado no existe." });
        }

        var role = new Role
        {
            Name = request.Name!,
            Description = request.Description
        };

        foreach (var permission in permissions)
        {
            role.RolePermissions.Add(new RolePermission
            {
                PermissionId = permission.Id
            });
        }

        _context.Roles.Add(role);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Rol {Rol} creado vía API.", role.Name);
        await _auditLogger.LogAsync("Roles", "Crear",
            $"Rol {role.Name} creado con permisos: {string.Join(", ", permissions.Select(p => p.Code))}");

        return Ok(new ApiResponse { Success = true, Message = "Rol creado correctamente." });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] RoleRequest request)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new ApiResponse { Success = false, Message = "El identificador del rol es requerido." });
        }

        Normalize(request);
        var validation = Validate(request);
        if (!validation.Success)
        {
            return BadRequest(validation);
        }

        var role = await _context.Roles
            .Include(r => r.RolePermissions)
            .SingleOrDefaultAsync(r => r.Id == id);

        if (role is null)
        {
            return NotFound(new ApiResponse { Success = false, Message = "El rol especificado no existe." });
        }

        if (await _context.Roles.AnyAsync(r => r.Id != id && r.Name == request.Name!))
        {
            return Conflict(new ApiResponse { Success = false, Message = "Ya existe otro rol con ese nombre." });
        }

        role.Name = request.Name!;
        role.Description = request.Description;

        var selectedIds = request.PermissionIds.ToHashSet();
        var toRemove = role.RolePermissions.Where(rp => !selectedIds.Contains(rp.PermissionId)).ToList();
        foreach (var rolePermission in toRemove)
        {
            role.RolePermissions.Remove(rolePermission);
        }

        var currentIds = role.RolePermissions.Select(rp => rp.PermissionId).ToHashSet();
        var missingPermissions = await _context.Permissions
            .Where(p => selectedIds.Contains(p.Id) && !currentIds.Contains(p.Id))
            .ToListAsync();

        foreach (var permission in missingPermissions)
        {
            role.RolePermissions.Add(new RolePermission
            {
                RoleId = role.Id,
                PermissionId = permission.Id
            });
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Rol {Rol} actualizado vía API.", role.Name);
        var selectedPermissionCodes = await _context.Permissions
            .Where(p => selectedIds.Contains(p.Id))
            .Select(p => p.Code)
            .OrderBy(c => c)
            .ToListAsync();

        await _auditLogger.LogAsync("Roles", "Actualizar",
            $"Rol {role.Name} actualizado. Permisos vigentes: {string.Join(", ", selectedPermissionCodes)}");

        return Ok(new ApiResponse { Success = true, Message = "Rol actualizado correctamente." });
    }

    private static void Normalize(RoleRequest request)
    {
        request.Name = (request.Name ?? string.Empty).Trim();
        request.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        request.PermissionIds ??= new List<int>();
    }

    private static ApiResponse Validate(RoleRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return new ApiResponse { Success = false, Message = "El nombre del rol es requerido." };
        }

        if (request.PermissionIds is null || request.PermissionIds.Count == 0)
        {
            return new ApiResponse { Success = false, Message = "Debes seleccionar al menos un permiso." };
        }

        return new ApiResponse { Success = true };
    }
}

public class RoleListDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<string> Permissions { get; set; } = new();
}

public class RoleDetailDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<int> PermissionIds { get; set; } = new();
}

public class PermissionOptionDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class RoleRequest
{
    [Required]
    [StringLength(120)]
    public string? Name { get; set; }

    [StringLength(256)]
    public string? Description { get; set; }

    public List<int> PermissionIds { get; set; } = new();
}
