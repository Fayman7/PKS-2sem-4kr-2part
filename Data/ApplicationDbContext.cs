using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductionLine> ProductionLines => Set<ProductionLine>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<ProductMaterial> ProductMaterials => Set<ProductMaterial>();
    public DbSet<WorkOrder> WorkOrders => Set<WorkOrder>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Category).HasMaxLength(100);
            entity.Property(p => p.Specifications).HasColumnType("TEXT");
            entity.HasIndex(p => p.Name).IsUnique();
        });

        modelBuilder.Entity<ProductionLine>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Name).HasMaxLength(100).IsRequired();
            entity.Property(l => l.Status).HasMaxLength(20).IsRequired();
            entity.HasOne(l => l.CurrentWorkOrder)
                .WithMany()
                .HasForeignKey(l => l.CurrentWorkOrderId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Material>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Name).HasMaxLength(200).IsRequired();
            entity.Property(m => m.UnitOfMeasure).HasMaxLength(20).IsRequired();
            entity.HasIndex(m => m.Name).IsUnique();
        });

        modelBuilder.Entity<ProductMaterial>(entity =>
        {
            entity.HasKey(pm => new { pm.ProductId, pm.MaterialId });
            entity.HasOne(pm => pm.Product)
                .WithMany(p => p.ProductMaterials)
                .HasForeignKey(pm => pm.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(pm => pm.Material)
                .WithMany(m => m.ProductMaterials)
                .HasForeignKey(pm => pm.MaterialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<WorkOrder>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Status).HasMaxLength(20).IsRequired();
            entity.HasOne(w => w.Product)
                .WithMany(p => p.WorkOrders)
                .HasForeignKey(w => w.ProductId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(w => w.ProductionLine)
                .WithMany(l => l.WorkOrders)
                .HasForeignKey(w => w.ProductionLineId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
