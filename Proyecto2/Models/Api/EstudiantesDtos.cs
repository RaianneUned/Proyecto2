using System;
using System.Collections.Generic;

namespace Proyecto2.Models.Api;

public class CuatrimestreOptionDto
{
    public Guid Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Anio { get; set; }
    public List<CursoOptionDto> Cursos { get; set; } = new();
}

public class CursoOptionDto
{
    public Guid Id { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public class EstudianteCreateResponse
{
    public StudentCredentialDto? Credentials { get; set; }
}

public class StudentCredentialDto
{
    public string UserName { get; set; } = string.Empty;
    public string TemporaryPassword { get; set; } = string.Empty;
}
