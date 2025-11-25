using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Proyecto2.Models.ViewModels;

public class AuditLogFilterViewModel
{
    [Display(Name = "Usuario")]
    public string? Usuario { get; set; }

    [Display(Name = "Acción")]
    public string? Accion { get; set; }

    [Display(Name = "Módulo")]
    public string? Modulo { get; set; }

    [Display(Name = "Desde")]
    [DataType(DataType.Date)]
    public DateTime? Desde { get; set; }

    [Display(Name = "Hasta")]
    [DataType(DataType.Date)]
    public DateTime? Hasta { get; set; }

    public IList<AuditLogItemViewModel> Registros { get; set; } = new List<AuditLogItemViewModel>();
}

public class AuditLogItemViewModel
{
    public DateTimeOffset FechaUtc { get; set; }
    public string Usuario { get; set; } = string.Empty;
    public string Accion { get; set; } = string.Empty;
    public string Modulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? IpAddress { get; set; }
}
