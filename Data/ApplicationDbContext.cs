using LibrarieOnline.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibrarieOnline.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Author> Authors { get; set; }

        public DbSet<Category> Categories { get; set; }

        public DbSet<Publisher> Publishers { get; set; }

        public DbSet<Review> Reviews { get; set; }

        public DbSet<Book> Books { get; set; }

        public DbSet<Order> Orders { get; set; }

        public DbSet<OrderItem> OrderItems { get; set; }

        public DbSet<Favorite> Favorites { get; set; }

        public DbSet<CartItem> CartItems { get; set; }

        public DbSet<Notification> Notifications { get; set; }

        // Istoricul autentificarilor utilizatorilor.
        public DbSet<LoginHistory> LoginHistories { get; set; }

        // Evaluarile cartilor si solicitarile de evaluare.
        public DbSet<BookRating> BookRatings { get; set; }

        // Reducerile configurate de administrator.
        public DbSet<Discount> Discounts { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Folosim tabelul existent pentru utilizatorii Identity.
            modelBuilder.Entity<ApplicationUser>()
                .ToTable("AspNetUsers");

            // Configurarea pretului pentru produsele din comenzi.
            modelBuilder.Entity<OrderItem>()
                .Property(o => o.UnitPrice)
                .HasColumnType("decimal(18,2)");

            // O singura evaluare sau solicitare pentru
            // fiecare pereche utilizator-carte.
            modelBuilder.Entity<BookRating>()
                .HasIndex(r => new { r.UserId, r.BookId })
                .IsUnique();

            // Relatia dintre evaluare si utilizator.
            modelBuilder.Entity<BookRating>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relatia dintre evaluare si carte.
            modelBuilder.Entity<BookRating>()
                .HasOne(r => r.Book)
                .WithMany()
                .HasForeignKey(r => r.BookId)
                .OnDelete(DeleteBehavior.Cascade);

            // Configurarea procentului reducerii.
            modelBuilder.Entity<Discount>()
                .Property(d => d.Percentage)
                .HasColumnType("decimal(5,2)");

            // Configurarea valorii minime a comenzii.
            modelBuilder.Entity<Discount>()
                .Property(d => d.MinimumOrderAmount)
                .HasColumnType("decimal(18,2)");
        }
    }
}