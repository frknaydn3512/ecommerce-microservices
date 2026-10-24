using Microsoft.EntityFrameworkCore;

namespace StockService.Data;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Stock { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}

public class StockReservation
{
    public int OrderId { get; set; }
    public bool Succeeded { get; set; }
    public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class StockDbContext : DbContext
{
    public StockDbContext(DbContextOptions<StockDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<StockReservation> StockReservations => Set<StockReservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(e =>
        {
            e.ToTable("Products");
            e.Property(p => p.RowVersion).IsRowVersion();
        });

        modelBuilder.Entity<StockReservation>(e =>
        {
            e.ToTable("StockReservations");
            e.HasKey(r => r.OrderId);
            e.Property(r => r.OrderId).ValueGeneratedNever();
        });
    }
}