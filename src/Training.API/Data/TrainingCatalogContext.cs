namespace eShop.Training.API.Data;

/// <summary>
/// Read-only DbContext that maps to the existing catalogdb tables.
/// Training.API never runs migrations against this context — Catalog.API owns migrations.
/// </summary>
public class TrainingCatalogContext(DbContextOptions<TrainingCatalogContext> options) : DbContext(options)
{
    public DbSet<TrainingCatalogItem> CatalogItems { get; set; }
    public DbSet<TrainingCatalogBrand> CatalogBrands { get; set; }
    public DbSet<TrainingCatalogType> CatalogTypes { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Mirror the exact table names from CatalogItemEntityTypeConfiguration, etc.
        builder.Entity<TrainingCatalogItem>().ToTable("Catalog");
        builder.Entity<TrainingCatalogItem>().Property(ci => ci.Name).HasMaxLength(50);
        builder.Entity<TrainingCatalogItem>()
            .HasOne(ci => ci.CatalogBrand).WithMany().HasForeignKey(ci => ci.CatalogBrandId);
        builder.Entity<TrainingCatalogItem>()
            .HasOne(ci => ci.CatalogType).WithMany().HasForeignKey(ci => ci.CatalogTypeId);

        builder.Entity<TrainingCatalogBrand>().ToTable("CatalogBrand");
        builder.Entity<TrainingCatalogBrand>().Property(cb => cb.Brand).HasMaxLength(100);

        builder.Entity<TrainingCatalogType>().ToTable("CatalogType");
        builder.Entity<TrainingCatalogType>().Property(ct => ct.Type).HasMaxLength(100);
    }
}
