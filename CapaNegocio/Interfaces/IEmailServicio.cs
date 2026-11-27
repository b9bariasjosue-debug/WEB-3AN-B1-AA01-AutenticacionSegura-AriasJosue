namespace CapaNegocio.Interfaces;

public interface IEmailServicio
{
    Task EnviarAsync(string destinatario, string asunto, string contenidoHtml);
}
