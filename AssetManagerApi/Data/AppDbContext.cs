using AssetManagerApi.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManagerApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Ativo> Ativos => Set<Ativo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ativo>(entity =>
        {
            entity.Property(a => a.Ticker).IsRequired().HasMaxLength(20);
            entity.Property(a => a.Nome).IsRequired().HasMaxLength(120);
            entity.Property(a => a.Tipo).IsRequired().HasMaxLength(50);
            entity.Property(a => a.PrecoAtual).HasPrecision(18, 2);
            entity.Property(a => a.Quantidade).HasPrecision(18, 4).HasDefaultValue(1m);
            entity.HasIndex(a => a.Ticker).IsUnique();
        });
    }
}
