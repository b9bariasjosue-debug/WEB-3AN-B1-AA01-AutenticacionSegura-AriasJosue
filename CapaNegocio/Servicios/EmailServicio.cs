using CapaNegocio.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Mail;

namespace CapaNegocio.Servicios;

/// <summary>Envía correo real por SMTP. Las credenciales se leen de User Secrets o variables de entorno.</summary>
public class EmailServicio : IEmailServicio
{
    private readonly IConfiguration _configuracion;

    public EmailServicio(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string contenidoHtml)
    {
        var servidor = _configuracion["Correo:Servidor"];
        var usuario = _configuracion["Correo:Usuario"];
        var clave = _configuracion["Correo:Clave"];
        var remitente = _configuracion["Correo:NombreRemitente"] ?? "AUTOS WEB";
        var puerto = int.TryParse(_configuracion["Correo:Puerto"], out var valor) ? valor : 587;

        if (string.IsNullOrWhiteSpace(servidor) ||
            string.IsNullOrWhiteSpace(usuario) ||
            string.IsNullOrWhiteSpace(clave))
        {
            throw new InvalidOperationException(
                "El servicio de correo no está configurado. Consulta el README para registrar Gmail mediante User Secrets.");
        }

        using var mensaje = new MailMessage
        {
            From = new MailAddress(usuario, remitente),
            Subject = asunto,
            Body = contenidoHtml,
            IsBodyHtml = true
        };
        mensaje.To.Add(destinatario);

        using var cliente = new SmtpClient(servidor, puerto)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(usuario, clave),
            Timeout = 20000
        };

        await cliente.SendMailAsync(mensaje);
    }
}
