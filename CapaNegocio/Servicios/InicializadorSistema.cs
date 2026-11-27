using CapaDatos.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CapaNegocio.Servicios;

/// <summary>Crea roles base y la cuenta administradora inicial configurada por secretos.</summary>
public class InicializadorSistema
{
    private readonly RoleManager<IdentityRole> _gestorRoles;
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly IConfiguration _configuracion;
    private readonly ILogger<InicializadorSistema> _logger;

    public InicializadorSistema(
        RoleManager<IdentityRole> gestorRoles,
        UserManager<Usuario> gestorUsuarios,
        IConfiguration configuracion,
        ILogger<InicializadorSistema> logger)
    {
        _gestorRoles = gestorRoles;
        _gestorUsuarios = gestorUsuarios;
        _configuracion = configuracion;
        _logger = logger;
    }

    public async Task InicializarAsync()
    {
        foreach (var nombreRol in new[] { "Cliente", "Administrador" })
        {
            if (!await _gestorRoles.RoleExistsAsync(nombreRol))
            {
                var creado = await _gestorRoles.CreateAsync(new IdentityRole(nombreRol));
                if (!creado.Succeeded)
                    throw new InvalidOperationException($"No se pudo crear el rol {nombreRol}: {string.Join("; ", creado.Errors.Select(error => error.Description))}");
            }
        }

        var correo = _configuracion["AdminInicial:Correo"]?.Trim();
        var contrasena = _configuracion["AdminInicial:Contrasena"];
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            _logger.LogWarning("No se configuró el administrador inicial. Define AdminInicial:Correo y AdminInicial:Contrasena en User Secrets.");
            return;
        }

        var usuario = await _gestorUsuarios.FindByEmailAsync(correo);
        if (usuario is not null)
        {
            if (!await _gestorUsuarios.IsInRoleAsync(usuario, "Administrador"))
                throw new InvalidOperationException("El correo configurado para el administrador ya pertenece a una cuenta que no tiene el rol Administrador. Configura otro correo en User Secrets; no se elevarán privilegios de una cuenta existente automáticamente.");

            // No reactivar ni volver a asignar roles de una cuenta que un administrador haya modificado.
            if (!usuario.Activo)
                _logger.LogWarning("La cuenta administradora inicial existe, pero está desactivada. Se respetará su estado actual.");
            return;
        }

        usuario = new Usuario
        {
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            NombreCompleto = "Administrador Principal",
            Activo = true,
            FechaRegistro = DateTime.UtcNow
        };

        var resultadoCrear = await _gestorUsuarios.CreateAsync(usuario, contrasena);
        if (!resultadoCrear.Succeeded)
            throw new InvalidOperationException("No se pudo crear el administrador inicial: " + string.Join("; ", resultadoCrear.Errors.Select(error => error.Description)));

        var resultadoRol = await _gestorUsuarios.AddToRoleAsync(usuario, "Administrador");
        if (!resultadoRol.Succeeded)
        {
            await _gestorUsuarios.DeleteAsync(usuario);
            throw new InvalidOperationException("No se pudo asignar el rol Administrador: " + string.Join("; ", resultadoRol.Errors.Select(error => error.Description)));
        }

        _logger.LogInformation("Se creó la cuenta administradora inicial configurada para AUTOS WEB.");
    }
}
