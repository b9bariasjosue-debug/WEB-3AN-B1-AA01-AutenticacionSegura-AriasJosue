namespace CapaNegocio.Modelos;

public class UsuarioAdminModelo
{
    public string Id { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Rol { get; set; } = "Cliente";
    public bool Activo { get; set; }
    public DateTime FechaRegistro { get; set; }
}
