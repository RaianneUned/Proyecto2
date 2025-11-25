using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto2.Authorization;
using Proyecto2.Models.Api;
using Proyecto2.Models.ViewModels;
using Proyecto2.Services.Api;

namespace Proyecto2.Controllers;

[Authorize(Policy = PermissionCodes.ManageCursos)]
public class CursosController : Controller
{
    private readonly IApiClient _apiClient;
    private readonly ILogger<CursosController> _logger;

    public CursosController(IApiClient apiClient, ILogger<CursosController> logger)
    {
        _apiClient = apiClient;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cursosView = new List<CursoListItemViewModel>();
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CursoListItemDto>>>("api/cursos");
            if (response?.Success ?? false)
            {
                cursosView = response.Data?.Select(MapCursoListItem)!.ToList() ?? new List<CursoListItemViewModel>();
            }
            else
            {
                ViewBag.ErrorMessage = response?.Message ?? "No fue posible obtener los cursos.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cursos desde el API.");
            ViewBag.ErrorMessage = "Ocurrió un error al consultar los cursos.";
        }

        if (TempData["SuccessMessage"] is string success)
        {
            ViewBag.SuccessMessage = success;
        }

        if (TempData["ErrorMessage"] is string error)
        {
            ViewBag.ErrorMessage = error;
        }

        return View(cursosView);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model = new CursoCreateViewModel();
        await PopularCuatrimestresAsync(model);
        AsegurarHorarios(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CursoCreateViewModel model)
    {
        await PopularCuatrimestresAsync(model);
        var horarios = ObtenerHorariosValidos(model);

        if (!ModelState.IsValid)
        {
            AsegurarHorarios(model);
            return View(model);
    }

        var request = new CursoCreateRequest
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Creditos = model.Creditos,
            CuatrimestreId = model.CuatrimestreId,
            Horarios = horarios.Select(h => new CursoHorarioRequestDto
            {
                Dia = h.Dia,
                HoraInicio = h.HoraInicio,
                HoraFin = h.HoraFin
            }).ToList()
        };

        try
        {
            var response = await _apiClient.PostAsync<CursoCreateRequest>("api/cursos", request);
            if (!(response?.Success ?? false))
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible crear el curso.");
                AsegurarHorarios(model);
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear curso");
            ModelState.AddModelError(string.Empty, "Ocurrió un error al comunicarse con el API.");
            AsegurarHorarios(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Curso creado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var curso = await ObtenerCursoAsync(id);
        if (curso is null)
        {
            return NotFound();
        }

        var model = new CursoEditViewModel
        {
            Id = curso.Id,
            Codigo = curso.Codigo,
            Nombre = curso.Nombre,
            Descripcion = curso.Descripcion,
            Creditos = curso.Creditos,
            CuatrimestreId = curso.CuatrimestreId,
            TieneEstudiantes = curso.TieneEstudiantes,
            Horarios = curso.Horarios.Select(h => new CursoHorarioInput
            {
                Dia = h.Dia,
                HoraInicio = h.HoraInicio,
                HoraFin = h.HoraFin
            }).ToList()
        };

        await PopularCuatrimestresAsync(model);
        AsegurarHorarios(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, CursoEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        await PopularCuatrimestresAsync(model);
        var horarios = ObtenerHorariosValidos(model);

        if (!ModelState.IsValid)
        {
            AsegurarHorarios(model);
            return View(model);
        }

        var request = new CursoEditRequest
        {
            Codigo = model.Codigo,
            Nombre = model.Nombre,
            Descripcion = model.Descripcion,
            Creditos = model.Creditos,
            CuatrimestreId = model.CuatrimestreId,
            Horarios = horarios.Select(h => new CursoHorarioRequestDto
            {
                Dia = h.Dia,
                HoraInicio = h.HoraInicio,
                HoraFin = h.HoraFin
            }).ToList()
        };

        try
        {
            var response = await _apiClient.PutAsync($"api/cursos/{id}", request);
            if (!(response?.Success ?? false))
            {
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible actualizar el curso.");
                AsegurarHorarios(model);
                return View(model);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al actualizar curso {CursoId}", id);
            ModelState.AddModelError(string.Empty, "Ocurrió un error al comunicarse con el API.");
            AsegurarHorarios(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "Curso actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            TempData["ErrorMessage"] = "El curso seleccionado no es válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var response = await _apiClient.DeleteAsync($"api/cursos/{id}");
            if (!(response?.Success ?? false))
            {
                TempData["ErrorMessage"] = response?.Message ?? "No fue posible eliminar el curso.";
            }
            else
            {
                TempData["SuccessMessage"] = response.Message ?? "Curso eliminado correctamente.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar curso {CursoId}", id);
            TempData["ErrorMessage"] = "Ocurrió un error al comunicarse con el API.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Gestion(Guid? id)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<CursoGestionResponseDto>>(
                id.HasValue ? $"api/cursos/gestion?cursoId={id}" : "api/cursos/gestion");
            if (!(response?.Success ?? false) || response.Data is null)
            {
                TempData["ErrorMessage"] = response?.Message ?? "No fue posible cargar la gestión de cursos.";
                return RedirectToAction(nameof(Index));
            }

            var viewModel = new CursoGestionViewModel
            {
                Cursos = response.Data.Cursos.Select(c => new CursoResumenOption
                {
                    Id = c.Id,
                    Texto = c.Texto
                }).ToList(),
                CursoIdSeleccionado = response.Data.CursoSeleccionado,
                DocentesAsignados = response.Data.DocentesAsignados.Select(d => new CursoDocenteItemViewModel
                {
                    DocenteId = d.DocenteId,
                    Nombre = d.Nombre,
                    Email = d.Email
                }).ToList(),
                DocentesDisponibles = response.Data.DocentesDisponibles.Select(d => new DocenteOptionViewModel
                {
                    Id = d.Id,
                    Nombre = d.Nombre
                }).ToList(),
                NuevaAsignacion = new CursoDocenteForm { CursoId = response.Data.CursoSeleccionado }
            };

            if (TempData["SuccessMessage"] is string success)
            {
                ViewBag.SuccessMessage = success;
            }

            if (TempData["ErrorMessage"] is string error)
            {
                ViewBag.ErrorMessage = error;
            }

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar gestión de cursos.");
            TempData["ErrorMessage"] = "No fue posible cargar la gestión de cursos.";
            return RedirectToAction(nameof(Index));
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AsignarDocente([Bind(Prefix = "NuevaAsignacion")] CursoDocenteForm form)
    {
        if (form.CursoId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Selecciona un curso válido antes de asignar docentes.";
            return RedirectToAction(nameof(Index));
    }

        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Selecciona un docente válido.";
            return RedirectToAction(nameof(Gestion), new { id = form.CursoId });
        }

        var request = new AsignarDocenteRequestDto
        {
            DocenteId = form.DocenteId
        };

        try
        {
            var response = await _apiClient.PostAsync($"api/cursos/{form.CursoId}/docentes", request);
            if (!(response?.Success ?? false))
            {
                TempData["ErrorMessage"] = response?.Message ?? "No fue posible asignar el docente.";
                return RedirectToAction(nameof(Gestion), new { id = form.CursoId });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al asignar docente al curso {CursoId}", form.CursoId);
            TempData["ErrorMessage"] = "Ocurrió un error al comunicarse con el API.";
            return RedirectToAction(nameof(Gestion), new { id = form.CursoId });
        }

        TempData["SuccessMessage"] = "Docente asignado correctamente.";
        return RedirectToAction(nameof(Gestion), new { id = form.CursoId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuitarDocente(Guid cursoId, Guid docenteId)
    {
        if (cursoId == Guid.Empty || docenteId == Guid.Empty)
        {
            TempData["ErrorMessage"] = "Selecciona un curso/docente válido.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var response = await _apiClient.DeleteAsync($"api/cursos/{cursoId}/docentes/{docenteId}");
            if (!(response?.Success ?? false))
            {
                TempData["ErrorMessage"] = response?.Message ?? "No fue posible quitar el docente del curso.";
            }
            else
            {
                TempData["SuccessMessage"] = "Docente eliminado del curso.";
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al quitar docente {DocenteId} del curso {CursoId}", docenteId, cursoId);
            TempData["ErrorMessage"] = "Ocurrió un error al comunicarse con el API.";
        }

        return RedirectToAction(nameof(Gestion), new { id = cursoId });
    }

    private async Task PopularCuatrimestresAsync(CursoFormBase model)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<IEnumerable<CursoCuatrimestreDto>>>("api/cursos/cuatrimestres");
            if (response?.Success ?? false && response.Data is not null)
            {
                model.Cuatrimestres = response.Data
                    .Select(c => new CuatrimestreOption
                    {
                        Id = c.Id,
                        Nombre = c.Nombre,
                        Anio = c.Anio
                    })
                    .ToList();
            }
            else
            {
                model.Cuatrimestres = new List<CuatrimestreOption>();
                ModelState.AddModelError(string.Empty, response?.Message ?? "No fue posible cargar los cuatrimestres.");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener cuatrimestres desde el API.");
            model.Cuatrimestres = new List<CuatrimestreOption>();
            ModelState.AddModelError(string.Empty, "No fue posible cargar los cuatrimestres.");
        }
    }

    private async Task<CursoDetailDto?> ObtenerCursoAsync(Guid id)
    {
        try
        {
            var response = await _apiClient.GetAsync<ApiResponse<CursoDetailDto>>($"api/cursos/{id}");
            if (response?.Success ?? false)
            {
                return response.Data;
            }
            _logger.LogWarning("El API devolvió error al consultar el curso {CursoId}: {Message}", id, response?.Message);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al consultar el curso {CursoId}", id);
            return null;
        }
    }

    private static CursoListItemViewModel MapCursoListItem(CursoListItemDto dto) => new()
    {
        Id = dto.Id,
        Codigo = dto.Codigo,
        Nombre = dto.Nombre,
        Cuatrimestre = dto.Cuatrimestre,
        Creditos = dto.Creditos,
        TieneEstudiantes = dto.TieneEstudiantes,
        Horarios = dto.Horarios.Select(h => new CursoHorarioViewModel(h.Dia, h.HoraInicio, h.HoraFin)).ToList(),
        DocentesAsignados = dto.DocentesAsignados
    };

    private List<CursoHorarioInput> ObtenerHorariosValidos(CursoFormBase model)
    {
        var list = new List<CursoHorarioInput>();
        if (model.Horarios is null)
        {
            model.Horarios = new List<CursoHorarioInput>();
            return list;
        }

        for (var i = 0; i < model.Horarios.Count; i++)
        {
            var horario = model.Horarios[i];
            if (horario is null)
            {
                continue;
            }

            var tieneDatos = horario.Dia.HasValue || horario.HoraInicio.HasValue || horario.HoraFin.HasValue;
            if (!tieneDatos)
            {
                continue;
            }

            if (!horario.Dia.HasValue || !horario.HoraInicio.HasValue || !horario.HoraFin.HasValue)
            {
                ModelState.AddModelError(string.Empty, "Completa todos los campos de cada horario agregado.");
                continue;
            }

            if (horario.HoraInicio >= horario.HoraFin)
            {
                ModelState.AddModelError(string.Empty, "Cada horario debe tener la hora de inicio menor a la hora de fin.");
                continue;
            }

            list.Add(new CursoHorarioInput
            {
                Dia = horario.Dia,
                HoraInicio = horario.HoraInicio,
                HoraFin = horario.HoraFin
            });
        }

        return list;
    }

    private static void AsegurarHorarios(CursoFormBase model)
    {
        if (model.Horarios is null || model.Horarios.Count == 0)
        {
            model.Horarios = new List<CursoHorarioInput>
            {
                new CursoHorarioInput()
            };
        }
    }
}
