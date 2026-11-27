using CapaNegocio.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CapaVista.Controladores;

[Authorize(Roles = "Administrador")]
public class AdministradorController : Controller
{
    private readonly AdministradorServicio _administradorServicio;

    public AdministradorController(AdministradorServicio administradorServicio)
    {
        _administradorServicio = administradorServicio;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await _administradorServicio.ObtenerResumenAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Usuarios()
    {
        return View(await _administradorServicio.ListarUsuariosAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(string id)
    {
        var resultado = await _administradorServicio.CambiarEstadoAsync(
            id, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
        TempData[resultado.Correcto ? "Mensaje" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarRol(string id, string rol)
    {
        var resultado = await _administradorServicio.CambiarRolAsync(
            id, rol, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? string.Empty);
        TempData[resultado.Correcto ? "Mensaje" : "Error"] = resultado.Mensaje;
        return RedirectToAction(nameof(Usuarios));
    }
}
