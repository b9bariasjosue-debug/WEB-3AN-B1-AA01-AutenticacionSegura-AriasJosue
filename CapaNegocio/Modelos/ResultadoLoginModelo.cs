namespace CapaNegocio.Modelos;

public class ResultadoLoginModelo
{
    public bool Correcto { get; set; }
    public bool EsAdministrador { get; set; }
    public string Mensaje { get; set; } = string.Empty;
}