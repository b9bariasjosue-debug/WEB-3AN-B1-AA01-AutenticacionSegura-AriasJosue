using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace CapaDatos.Entidades;

/// <summary>Usuario propio de AUTOS WEB basado en ASP.NET Core Identity.</summary>
public class Usuario : IdentityUser
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(120)]
    public string NombreCompleto { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}
