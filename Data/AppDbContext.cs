using AmbaAuto.API.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AmbaAuto.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role>              Roles              { get; set; }
    public DbSet<Usuario>           Usuarios           { get; set; }
    public DbSet<Marca>             Marcas             { get; set; }
    public DbSet<Vehiculo>          Vehiculos          { get; set; }
    public DbSet<FotoVehiculo>      FotosVehiculo      { get; set; }
    public DbSet<Credito>           Creditos           { get; set; }
    public DbSet<TablaAmortizacion> TablaAmortizacion  { get; set; }
    public DbSet<RefreshToken>      RefreshTokens      { get; set; }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Vehiculo>().Property(v => v.Precio).HasPrecision(18, 2);
        b.Entity<Credito>().Property(v => v.ValorVehiculo).HasPrecision(18, 2);
        b.Entity<Credito>().Property(v => v.Entrada).HasPrecision(18, 2);
        b.Entity<Credito>().Property(v => v.InteresPct).HasPrecision(5, 2);
        b.Entity<Credito>().Property(v => v.TotalAPagar).HasPrecision(18, 2);
        b.Entity<Credito>().Property(v => v.TotalIntereses).HasPrecision(18, 2);

        b.Entity<FotoVehiculo>()
         .HasIndex(f => new { f.VehiculoId, f.Orden })
         .IsUnique();

        // Ignorar columna computada de SQL
        b.Entity<Credito>().Ignore("MontoFinanciar");
    }
}
