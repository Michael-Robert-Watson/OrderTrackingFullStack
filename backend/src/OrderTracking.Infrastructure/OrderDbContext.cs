using Microsoft.EntityFrameworkCore;
using OrderTracking.Domain;

namespace OrderTracking.Infrastructure;

public class OrderDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<Customer> Customers => Set<Customer>();

    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(builder =>
        {
            builder.HasKey(c => c.Id);
            builder.Property(c => c.Name).IsRequired().HasMaxLength(150);
            builder.Property(c => c.Email).IsRequired().HasMaxLength(200);
            builder.HasIndex(c => c.Email).IsUnique();

            builder.HasData(
                new { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), Name = "Webber Wentzel Legal", Email = "procurement@example.com" },
                new { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), Name = "Bowmans Corporate", Email = "orders@example.com" },
                new { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), Name = "ENSafrica Chambers", Email = "billing@example.com" }
            );
        }); 
        
        modelBuilder.Entity<Order>(builder =>
        {
            builder.HasKey(o => o.Id);
            builder.Property(o => o.CustomerId).IsRequired();
            builder.Property(o => o.CurrentStatus).HasConversion<string>().IsRequired();
            builder.Property(o => o.Currency).IsRequired().HasMaxLength(3);
            builder.Property(o => o.Notes).HasMaxLength(1000);
            builder.Property(o => o.CreatedAt);

            builder.Property<string?>("IdempotencyKey").HasMaxLength(100);
            builder.HasIndex("IdempotencyKey").IsUnique();

            builder.HasOne(o => o.Customer)
           .WithMany()
           .HasForeignKey(o => o.CustomerId)
           .OnDelete(DeleteBehavior.Restrict);

            builder.OwnsMany(o => o.Items, item =>
            {
                item.WithOwner().HasForeignKey("OrderId");
                item.Property<int>("Id");
                item.HasKey("Id");
                item.Property(i => i.Sku).IsRequired().HasMaxLength(50);
                item.Property(i => i.ProductName).IsRequired().HasMaxLength(200);
                item.Property(i => i.UnitPrice).HasPrecision(18, 2);
            });

            builder.OwnsMany(o => o.History, history =>
            {
                history.WithOwner().HasForeignKey("OrderId");
                history.Property<int>("Id");
                history.HasKey("Id");
                history.Property(h => h.Status).HasConversion<string>().IsRequired();
                history.Property(h => h.Notes).HasMaxLength(500);
            });

            builder.Navigation(o => o.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
            builder.Navigation(o => o.History).UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        modelBuilder.Entity<Product>(builder =>
        {
            builder.HasKey(p => p.Sku);
            builder.Property(p => p.Sku).HasMaxLength(50);
            builder.Property(p => p.Name).IsRequired().HasMaxLength(200);
            builder.Property(p => p.UnitPrice).HasPrecision(18, 2);

            builder.HasData(
                new Product("LEX-PLUS-01", "Lexis+ Legal Research Suite (Annual)", 249.00m),
                new Product("LEX-NEX-02", "Nexis News & Business Intelligence", 185.00m),
                new Product("LEX-COMP-03", "Entity Insight & Compliance Check", 95.00m),
                new Product("LEX-DRAFT-04", "Lexis Create Document Drafting Add-on", 75.00m)
            );
        });
    }
}
