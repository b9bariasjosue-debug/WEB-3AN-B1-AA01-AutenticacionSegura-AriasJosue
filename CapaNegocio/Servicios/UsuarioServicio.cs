using CapaDatos.Entidades;
using CapaNegocio.Interfaces;
using CapaNegocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using System.Security.Claims;
using System.Text;

namespace CapaNegocio.Servicios;

/// <summary>Reglas de registro, autenticación, recuperación, perfil y validación de cuenta.</summary>
public class UsuarioServicio
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly RoleManager<IdentityRole> _gestorRoles;
    private readonly SignInManager<Usuario> _gestorSesion;
    private readonly IEmailServicio _emailServicio;

    public UsuarioServicio(
        UserManager<Usuario> gestorUsuarios,
        RoleManager<IdentityRole> gestorRoles,
        SignInManager<Usuario> gestorSesion,
        IEmailServicio emailServicio)
    {
        _gestorUsuarios = gestorUsuarios;
        _gestorRoles = gestorRoles;
        _gestorSesion = gestorSesion;
        _emailServicio = emailServicio;
    }

    public async Task<IdentityResult> RegistrarClienteAsync(RegistroModelo modelo)
    {
        var correo = modelo.Correo.Trim();
        if (await _gestorUsuarios.FindByEmailAsync(correo) is not null)
        {
            return IdentityResult.Failed(new IdentityError
            {
                Code = "DuplicateEmail",
                Description = "Este correo ya está registrado."
            });
        }

        if (!await _gestorRoles.RoleExistsAsync("Cliente"))
        {
            var rol = await _gestorRoles.CreateAsync(new IdentityRole("Cliente"));
            if (!rol.Succeeded) return rol;
        }

        var usuario = new Usuario
        {
            UserName = correo,
            Email = correo,
            NombreCompleto = modelo.NombreCompleto.Trim(),
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        var creado = await _gestorUsuarios.CreateAsync(usuario, modelo.Contrasena);
        if (!creado.Succeeded) return creado;

        var asignado = await _gestorUsuarios.AddToRoleAsync(usuario, "Cliente");
        if (!asignado.Succeeded)
        {
            await _gestorUsuarios.DeleteAsync(usuario);
            return asignado;
        }

        return IdentityResult.Success;
    }

    public async Task<ResultadoLoginModelo> IniciarSesionAsync(LoginModelo modelo)
    {
        var correo = modelo.Correo.Trim();
        var usuario = await _gestorUsuarios.FindByEmailAsync(correo);

        // Si el correo no existe, mostramos un mensaje genérico.
        if (usuario is null)
        {
            return new ResultadoLoginModelo
            {
                Mensaje = "Correo o contraseña incorrectos."
            };
        }

        // Verificar si el administrador deshabilitó la cuenta.
        if (!usuario.Activo)
        {
            return new ResultadoLoginModelo
            {
                Mensaje = "Tu cuenta ha sido deshabilitada. Comunícate con el administrador."
            };
        }

        // Verificar si la cuenta ya está bloqueada.
        if (await _gestorUsuarios.IsLockedOutAsync(usuario))
        {
            var finBloqueo = await _gestorUsuarios.GetLockoutEndDateAsync(usuario);

            var minutos = finBloqueo.HasValue
                ? Math.Max(1, (int)Math.Ceiling(
                    (finBloqueo.Value - DateTimeOffset.UtcNow).TotalMinutes))
                : 1;

            return new ResultadoLoginModelo
            {
                Mensaje = $"Tu cuenta está bloqueada temporalmente. Intenta nuevamente en {minutos} minuto(s)."
            };
        }

        var resultado = await _gestorSesion.PasswordSignInAsync(
            usuario.UserName!,
            modelo.Contrasena,
            modelo.Recordarme,
            lockoutOnFailure: true
        );

        if (resultado.IsLockedOut)
        {
            var finBloqueo = await _gestorUsuarios.GetLockoutEndDateAsync(usuario);

            var minutos = finBloqueo.HasValue
                ? Math.Max(1, (int)Math.Ceiling(
                    (finBloqueo.Value - DateTimeOffset.UtcNow).TotalMinutes))
                : 1;

            return new ResultadoLoginModelo
            {
                Mensaje = $"Tu cuenta está bloqueada temporalmente. Intenta nuevamente en {minutos} minuto(s)."
            };
        }

        if (!resultado.Succeeded)
        {
            return new ResultadoLoginModelo
            {
                Mensaje = "Correo o contraseña incorrectos."
            };
        }

        return new ResultadoLoginModelo
        {
            Correcto = true,
            EsAdministrador = await _gestorUsuarios.IsInRoleAsync(usuario, "Administrador")
        };
    }

    public Task CerrarSesionAsync() => _gestorSesion.SignOutAsync();

    public async Task SolicitarRecuperacionAsync(
        string correo,
        Func<string, string, string> construirEnlace)
    {
        var usuario = await _gestorUsuarios.FindByEmailAsync(correo.Trim());
        if (usuario is null || !usuario.Activo) return;

        var token = await _gestorUsuarios.GeneratePasswordResetTokenAsync(usuario);
        var tokenSeguro = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var enlace = construirEnlace(usuario.Email!, tokenSeguro);

        var html = $"""
            <div style="font-family:Arial,sans-serif;max-width:620px;margin:auto;color:#241a1d">
              <h1 style="color:#781b32">AUTOS WEB</h1>
              <h2>Restablecimiento de contraseña</h2>
              <p>Recibimos una solicitud para cambiar la contraseña de tu cuenta.</p>
              <p><a href="{enlace}" style="display:inline-block;padding:14px 22px;background:#781b32;color:#fff;text-decoration:none;border-radius:8px">Crear nueva contraseña</a></p>
              <p>El enlace tiene vencimiento y solo puede utilizarse una vez. Si no solicitaste este cambio, ignora este mensaje.</p>
            </div>
            """;

        await _emailServicio.EnviarAsync(usuario.Email!, "Recuperación de contraseña - AUTOS WEB", html);
    }

    public async Task<IdentityResult> RestablecerContrasenaAsync(RestablecerModelo modelo)
    {
        var usuario = await _gestorUsuarios.FindByEmailAsync(modelo.Correo.Trim());
        if (usuario is null || !usuario.Activo)
            return IdentityResult.Failed(new IdentityError { Description = "El enlace no es válido o ha vencido." });

        try
        {
            var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(modelo.Token));
            return await _gestorUsuarios.ResetPasswordAsync(usuario, token, modelo.NuevaContrasena);
        }
        catch (FormatException)
        {
            return IdentityResult.Failed(new IdentityError { Description = "El enlace no es válido o ha vencido." });
        }
    }

    public async Task<PerfilModelo?> ObtenerPerfilAsync(ClaimsPrincipal principal)
    {
        var usuario = await _gestorUsuarios.GetUserAsync(principal);
        if (usuario is null) return null;

        return new PerfilModelo
        {
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Email ?? string.Empty,
            FechaRegistro = usuario.FechaRegistro,
            Activo = usuario.Activo
        };
    }

    public async Task<IdentityResult> CambiarContrasenaAsync(
        ClaimsPrincipal principal, CambiarContrasenaModelo modelo)
    {
        var usuario = await _gestorUsuarios.GetUserAsync(principal);
        if (usuario is null || !usuario.Activo)
            return IdentityResult.Failed(new IdentityError { Description = "No se encontró una cuenta activa." });

        var resultado = await _gestorUsuarios.ChangePasswordAsync(
            usuario, modelo.ContrasenaActual, modelo.NuevaContrasena);

        if (resultado.Succeeded)
        {
            // Mantiene la sesión actual con el nuevo sello y revoca las demás sesiones.
            await _gestorSesion.RefreshSignInAsync(usuario);
        }

        return resultado;
    }

}
