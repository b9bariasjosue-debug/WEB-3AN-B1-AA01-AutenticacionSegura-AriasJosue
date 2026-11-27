using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace CapaDatos.Contexto;

/// <summary>Permite crear el contexto para migraciones sin iniciar el sitio web.</summary>
public sealed class FabricaContextoAutenticacion
    : IDesignTimeDbContextFactory<ContextoAutenticacion>
{
    public ContextoAutenticacion CreateDbContext(string[] args)
    {
        var directorio = Directory.GetCurrentDirectory();
        var posiblesRutas = new[]
        {
            Path.Combine(directorio, "CapaVista", "appsettings.json"),
            Path.Combine(directorio, "..", "CapaVista", "appsettings.json"),
            Path.Combine(directorio, "appsettings.json")
        };

        var rutaConfiguracion = posiblesRutas
            .Select(Path.GetFullPath)
            .FirstOrDefault(File.Exists);

        var configuracion = new ConfigurationBuilder();
        if (rutaConfiguracion is not null)
        {
            configuracion.AddJsonFile(rutaConfiguracion, optional: false);
        }

        configuracion.AddEnvironmentVariables();
        var valores = configuracion.Build();

        var cadena = valores.GetConnectionString("ConexionSQL")
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__ConexionSQL")
            ?? "Server=localhost;Database=AUTOSWEB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true;";

        var opciones = new DbContextOptionsBuilder<ContextoAutenticacion>()
            .UseSqlServer(cadena)
            .Options;

        return new ContextoAutenticacion(opciones);
    }
}
