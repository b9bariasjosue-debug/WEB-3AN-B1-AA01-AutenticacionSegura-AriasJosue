using System.ComponentModel.DataAnnotations;

namespace CapaNegocio.Modelos;

public class CorreoModelo
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "Escribe un correo válido.")]
    public string Correo { get; set; } = string.Empty;
}
