using CapaNegocio.Modelos;
using CapaNegocio.Servicios;
using Microsoft.AspNetCore.Mvc;

namespace CapaVista.Controladores;

public class CuentaController : Controller
{
    private readonly UsuarioServicio _usuarioServicio;
    private readonly ILogger<CuentaController> _logger;

    public CuentaController(UsuarioServicio usuarioServicio, ILogger<CuentaController> logger)
    {
        _usuarioServicio = usuarioServicio;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginModelo());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginModelo modelo, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _usuarioServicio.IniciarSesionAsync(modelo);

        if (!resultado.Correcto)
        {
            ModelState.AddModelError(string.Empty, resultado.Mensaje);
            return View(modelo);
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return resultado.EsAdministrador
            ? RedirectToAction("Index", "Administrador")
            : RedirectToAction("Index", "Inicio");
    }

    [HttpGet]
    public IActionResult Registro() => View(new RegistroModelo());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroModelo modelo)
    {
        if (!ModelState.IsValid) return View(modelo);
        var resultado = await _usuarioServicio.RegistrarClienteAsync(modelo);
        if (resultado.Succeeded)
        {
            TempData["Mensaje"] = "Tu cuenta de cliente fue creada. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }
        foreach (var error in resultado.Errors)
        {
            var mensaje = error.Code switch
            {
                "DuplicateEmail" =>
                    "Este correo electrónico ya está registrado.",

                "DuplicateUserName" =>
                    "Este nombre de usuario ya está registrado.",

                "PasswordTooShort" =>
                    "La contraseña debe tener más caracteres.",

                "PasswordRequiresNonAlphanumeric" =>
                    "La contraseña debe contener al menos un carácter especial.",

                "PasswordRequiresDigit" =>
                    "La contraseña debe contener al menos un número.",

                "PasswordRequiresUpper" =>
                    "La contraseña debe contener al menos una letra mayúscula.",

                "PasswordRequiresLower" =>
                    "La contraseña debe contener al menos una letra minúscula.",

                "PasswordRequiresUniqueChars" =>
                    "La contraseña debe contener más caracteres diferentes.",

                _ => "No se pudo crear la cuenta. Verifica los datos ingresados."
            };

            ModelState.AddModelError(string.Empty, mensaje);
        }
        return View(modelo);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CerrarSesion()
    {
        await _usuarioServicio.CerrarSesionAsync();
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult Recuperar() => View(new CorreoModelo());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recuperar(CorreoModelo modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        try
        {
            await _usuarioServicio.SolicitarRecuperacionAsync(
                modelo.Correo,
                (correo, token) => Url.Action(
                    nameof(Restablecer), "Cuenta",
                    new { correo, token }, Request.Scheme) ?? string.Empty);

            TempData["Mensaje"] = "Si el correo está registrado, recibirás instrucciones para recuperar tu contraseña.";
            return RedirectToAction(nameof(Login));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo procesar la solicitud de recuperación de contraseña.");
            // La respuesta es la misma para correo existente o inexistente.
            TempData["Mensaje"] = "Si el correo está registrado, recibirás instrucciones para recuperar tu contraseña.";
            return RedirectToAction(nameof(Login));
        }
    }

    [HttpGet]
    public IActionResult Restablecer(string correo, string token)
    {
        return View(new RestablecerModelo { Correo = correo, Token = token });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restablecer(RestablecerModelo modelo)
    {
        if (!ModelState.IsValid) return View(modelo);
        var resultado = await _usuarioServicio.RestablecerContrasenaAsync(modelo);
        if (resultado.Succeeded)
        {
            TempData["Mensaje"] = "La contraseña se actualizó correctamente. Inicia sesión con tu nueva contraseña.";
            return RedirectToAction(nameof(Login));
        }
        foreach (var error in resultado.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
        return View(modelo);
    }

    [HttpGet]
    public IActionResult AccesoDenegado() => View();

    [HttpGet]
    public IActionResult Error() => View("AccesoDenegado");
}
