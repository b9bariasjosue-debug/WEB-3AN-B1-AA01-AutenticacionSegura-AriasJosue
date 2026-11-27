using CapaNegocio.Modelos;
using CapaNegocio.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CapaVista.Controladores;

[Authorize]
public class PerfilController : Controller
{
    private readonly UsuarioServicio _usuarioServicio;

    public PerfilController(UsuarioServicio usuarioServicio)
    {
        _usuarioServicio = usuarioServicio;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var perfil = await _usuarioServicio.ObtenerPerfilAsync(User);
        return perfil is null ? Challenge() : View(perfil);
    }

    [HttpGet]
    public IActionResult CambiarContrasena() => View(new CambiarContrasenaModelo());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaModelo modelo)
    {
        if (!ModelState.IsValid) return View(modelo);
        var resultado = await _usuarioServicio.CambiarContrasenaAsync(User, modelo);
        if (resultado.Succeeded)
        {
            TempData["Mensaje"] = "La contraseña se cambió correctamente.";
            return RedirectToAction(nameof(Index));
        }
        foreach (var error in resultado.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return View(modelo);
    }
}
