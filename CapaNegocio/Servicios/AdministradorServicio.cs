using CapaDatos.Entidades;
using CapaNegocio.Modelos;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CapaNegocio.Servicios;

/// <summary>Reglas de administración de cuentas. No elimina usuarios: cambia su estado.</summary>
public class AdministradorServicio
{
    private readonly UserManager<Usuario> _gestorUsuarios;
    private readonly RoleManager<IdentityRole> _gestorRoles;

    public AdministradorServicio(UserManager<Usuario> gestorUsuarios, RoleManager<IdentityRole> gestorRoles)
    {
        _gestorUsuarios = gestorUsuarios;
        _gestorRoles = gestorRoles;
    }

    public async Task<ResumenAdminModelo> ObtenerResumenAsync()
    {
        var total = await _gestorUsuarios.Users.CountAsync();
        var activos = await _gestorUsuarios.Users.CountAsync(usuario => usuario.Activo);
        return new ResumenAdminModelo
        {
            TotalUsuarios = total,
            UsuariosActivos = activos,
            UsuariosDesactivados = total - activos
        };
    }

    public async Task<List<UsuarioAdminModelo>> ListarUsuariosAsync()
    {
        var usuarios = await _gestorUsuarios.Users
            .OrderBy(usuario => usuario.NombreCompleto)
            .ToListAsync();

        var lista = new List<UsuarioAdminModelo>();
        foreach (var usuario in usuarios)
        {
            var roles = await _gestorUsuarios.GetRolesAsync(usuario);
            lista.Add(new UsuarioAdminModelo
            {
                Id = usuario.Id,
                NombreCompleto = usuario.NombreCompleto,
                Correo = usuario.Email ?? string.Empty,
                Rol = roles.FirstOrDefault() ?? "Sin rol",
                Activo = usuario.Activo,
                FechaRegistro = usuario.FechaRegistro
            });
        }
        return lista;
    }

    public async Task<(bool Correcto, string Mensaje)> CambiarEstadoAsync(string id, string idAdministrador)
    {
        var usuario = await _gestorUsuarios.FindByIdAsync(id);
        if (usuario is null) return (false, "La cuenta solicitada no existe.");
        if (usuario.Id == idAdministrador) return (false, "No puedes desactivar tu propia cuenta.");

        if (usuario.Activo && await _gestorUsuarios.IsInRoleAsync(usuario, "Administrador")
            && await ContarAdministradoresActivosAsync() <= 1)
            return (false, "No puedes desactivar al último administrador activo.");

        usuario.Activo = !usuario.Activo;
        var resultado = await _gestorUsuarios.UpdateAsync(usuario);
        if (!resultado.Succeeded)
            return (false, "No se pudo actualizar el estado de la cuenta.");

        // Obliga a renovar la autenticación para aplicar el nuevo estado.
        await _gestorUsuarios.UpdateSecurityStampAsync(usuario);
        return (true, "Estado de la cuenta actualizado correctamente.");
    }

    public async Task<(bool Correcto, string Mensaje)> CambiarRolAsync(string id, string rol, string idAdministrador)
    {
        if (rol is not ("Cliente" or "Administrador"))
            return (false, "El rol seleccionado no es válido.");

        var usuario = await _gestorUsuarios.FindByIdAsync(id);
        if (usuario is null) return (false, "La cuenta solicitada no existe.");
        if (usuario.Id == idAdministrador) return (false, "No puedes modificar tu propio rol.");

        var rolesActuales = await _gestorUsuarios.GetRolesAsync(usuario);
        if (rolesActuales.Contains("Administrador") && rol == "Cliente" && usuario.Activo
            && await ContarAdministradoresActivosAsync() <= 1)
            return (false, "Debe permanecer al menos un administrador activo.");

        if (!await _gestorRoles.RoleExistsAsync(rol))
        {
            var crearRol = await _gestorRoles.CreateAsync(new IdentityRole(rol));
            if (!crearRol.Succeeded) return (false, "No se pudo crear el rol solicitado.");
        }

        // Asigna el rol nuevo primero para evitar que la cuenta quede sin rol.
        var rolNuevoAsignado = false;
        if (!rolesActuales.Contains(rol))
        {
            var asignar = await _gestorUsuarios.AddToRoleAsync(usuario, rol);
            if (!asignar.Succeeded) return (false, "No se pudo asignar el nuevo rol.");
            rolNuevoAsignado = true;
        }

        var rolesRetirar = rolesActuales.Where(rolActual => rolActual != rol).ToList();
        if (rolesRetirar.Count > 0)
        {
            var quitarRoles = await _gestorUsuarios.RemoveFromRolesAsync(usuario, rolesRetirar);
            if (!quitarRoles.Succeeded)
            {
                if (rolNuevoAsignado)
                    await _gestorUsuarios.RemoveFromRoleAsync(usuario, rol);
                return (false, "No se pudieron actualizar los roles. La asignación anterior se conservó.");
            }
        }

        // Invalida las cookies anteriores para que los nuevos roles se apliquen al volver a iniciar sesión.
        await _gestorUsuarios.UpdateSecurityStampAsync(usuario);
        return (true, "Rol actualizado correctamente. El usuario deberá iniciar sesión nuevamente.");
    }

    private async Task<int> ContarAdministradoresActivosAsync()
    {
        var activos = await _gestorUsuarios.Users.Where(usuario => usuario.Activo).ToListAsync();
        var cantidad = 0;
        foreach (var usuario in activos)
            if (await _gestorUsuarios.IsInRoleAsync(usuario, "Administrador")) cantidad++;
        return cantidad;
    }
}
