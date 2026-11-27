using CapaDatos.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CapaDatos.Contexto;

/// <summary>Contexto SQL Server que persiste usuarios y roles de Identity.</summary>
public class ContextoAutenticacion : IdentityDbContext<Usuario>
{
    public ContextoAutenticacion(DbContextOptions<ContextoAutenticacion> opciones)
        : base(opciones)
    {
    }

    protected override void OnModelCreating(ModelBuilder constructor)
    {
        base.OnModelCreating(constructor);

        constructor.Entity<Usuario>().ToTable("Usuarios");
        constructor.Entity<IdentityRole>().ToTable("Roles");
        constructor.Entity<IdentityUserRole<string>>().ToTable("UsuariosRoles");
        constructor.Entity<IdentityUserClaim<string>>().ToTable("UsuariosReclamaciones");
        constructor.Entity<IdentityRoleClaim<string>>().ToTable("RolesReclamaciones");
        constructor.Entity<IdentityUserLogin<string>>().ToTable("UsuariosAccesos");
        constructor.Entity<IdentityUserToken<string>>().ToTable("UsuariosTokens");

        constructor.Entity<Usuario>()
            .Property(usuario => usuario.Activo)
            .HasDefaultValue(true);

        constructor.Entity<Usuario>()
            .Property(usuario => usuario.FechaRegistro)
            .HasDefaultValueSql("GETUTCDATE()");
    }
}
