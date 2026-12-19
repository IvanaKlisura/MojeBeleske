using MojeBeleške.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MojeBeleške.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Subject> Subjects => Set<Subject>();
        public DbSet<Note> Notes => Set<Note>();
        public DbSet<Purchase> Purchases => Set<Purchase>();
        public DbSet<Download> Downloads => Set<Download>();
        public DbSet<Rating> Ratings => Set<Rating>();
        public DbSet<Report> Reports => Set<Report>();
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<WishlistItem> WishlistItems { get; set; }

        public DbSet<Coupon> Coupons { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<Order>()
    .Property(o => o.Total)
    .HasPrecision(18, 2);

            builder.Entity<Order>()
    .Property(o => o.FulfillmentStatus)
    .HasMaxLength(30)
    .HasDefaultValue("New");


            builder.Entity<OrderItem>()
                .Property(i => i.UnitPrice)
                .HasPrecision(18, 2);

            builder.Entity<OrderItem>()
                .HasOne(i => i.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(i => i.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<Note>().Property(n => n.Price).HasPrecision(18, 2);
            builder.Entity<Purchase>().Property(p => p.Price).HasPrecision(18, 2);

            
            builder.Entity<Purchase>().HasOne(p => p.User).WithMany()
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Download>().HasOne(d => d.User).WithMany()
                .HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Rating>().HasOne(r => r.User).WithMany()
                .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);
            builder.Entity<Report>().HasOne(r => r.User).WithMany()
                .HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Subject>().HasData(
                new Subject { Id = 1, Name = "Osnove programiranja" },
                new Subject { Id = 2, Name = "Matematička analiza" },
                new Subject { Id = 3, Name = "Baze podataka" }
            );

            builder.Entity<WishlistItem>()
    .HasIndex(w => new { w.UserId, w.NoteId })
    .IsUnique();

            builder.Entity<WishlistItem>()
                .HasOne(w => w.Note)
                .WithMany()
                .HasForeignKey(w => w.NoteId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<WishlistItem>()
                .HasOne(w => w.User)
                .WithMany()
                .HasForeignKey(w => w.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Rating>()
                .HasIndex(r => new { r.UserId, r.NoteId })
                .IsUnique();

            builder.Entity<Coupon>()
                .HasIndex(c => c.Code)
                .IsUnique();

            builder.Entity<Order>()
                .Property(o => o.DiscountAmount)
                .HasPrecision(18, 2);

        }
    }
}
