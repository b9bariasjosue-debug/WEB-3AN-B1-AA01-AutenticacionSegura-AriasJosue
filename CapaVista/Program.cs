using CapaDatos.Contexto;
using CapaDatos.Entidades;
using CapaNegocio.Interfaces;
using CapaNegocio.Servicios;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

// DATOS: conexión a SQL Server mediante el contexto de Identity.
builder.Services.AddDbContext<ContextoAutenticacion>(opciones =>
    opciones.UseSqlServer(builder.Configuration.GetConnectionString("ConexionSQL")));

// PRESENTACIÓN: controladores y vistas ubicadas en Views.
builder.Services.AddControllersWithViews();

// NEGOCIO: servicios que contienen las reglas de la aplicación.
builder.Services.AddScoped<UsuarioServicio>();
builder.Services.AddScoped<AdministradorServicio>();
builder.Services.AddScoped<InicializadorSistema>();
builder.Services.AddScoped<IEmailServicio, EmailServicio>();

// SEGURIDAD: usuarios, contraseñas, roles, bloqueo y tokens de Identity.
builder.Services.AddIdentity<Usuario, IdentityRole>(opciones =>
{
    opciones.User.RequireUniqueEmail = true;
    opciones.SignIn.RequireConfirmedAccount = false;

    opciones.Password.RequiredLength = 8;
    opciones.Password.RequireDigit = true;
    opciones.Password.RequireLowercase = true;
    opciones.Password.RequireUppercase = true;
    opciones.Password.RequireNonAlphanumeric = true;

    opciones.Lockout.AllowedForNewUsers = true;
    opciones.Lockout.MaxFailedAccessAttempts = 5;
    opciones.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
})
.AddEntityFrameworkStores<ContextoAutenticacion>()
.AddDefaultTokenProviders();

// Los enlaces de recuperación vencen una hora después de generarse.
builder.Services.Configure<DataProtectionTokenProviderOptions>(opciones =>
    opciones.TokenLifespan = TimeSpan.FromHours(1));

builder.Services.ConfigureApplicationCookie(opciones =>
{
    opciones.LoginPath = "/Cuenta/Login";
    opciones.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    opciones.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    opciones.SlidingExpiration = true;
    opciones.Cookie.Name = "AUTOSWEB.Sesion";
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Lax;

    // Revoca sesiones de cuentas desactivadas al validar la cookie.
    opciones.Events.OnValidatePrincipal = async contexto =>
    {
        var gestor = contexto.HttpContext.RequestServices.GetRequiredService<UserManager<Usuario>>();
        var usuario = await gestor.GetUserAsync(contexto.Principal!);
        var opcionesIdentidad = contexto.HttpContext.RequestServices
            .GetRequiredService<IOptions<IdentityOptions>>().Value;
        var selloCookie = contexto.Principal?
            .FindFirst(opcionesIdentidad.ClaimsIdentity.SecurityStampClaimType)?.Value;

        if (usuario is null || !usuario.Activo)
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
            return;
        }

        // Si se cambió el rol o estado de seguridad, se exige un nuevo inicio de sesión.
        var selloActual = await gestor.GetSecurityStampAsync(usuario);
        if (string.IsNullOrWhiteSpace(selloCookie) || selloCookie != selloActual)
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.AddAntiforgery(opciones =>
{
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    opciones.Cookie.SameSite = SameSiteMode.Strict;
});

var app = builder.Build();

// Inicializa roles y administrador; las tablas se crean previamente con migraciones EF.
using (var alcance = app.Services.CreateScope())
{
    var inicializador = alcance.ServiceProvider.GetRequiredService<InicializadorSistema>();
    await inicializador.InicializarAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Cuenta/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Cuenta}/{action=Login}/{id?}");

app.Run();
