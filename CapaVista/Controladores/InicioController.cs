using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CapaVista.Controladores;

[Authorize]
public class InicioController : Controller
{
    public IActionResult Index() => View();
}
