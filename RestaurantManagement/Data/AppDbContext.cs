using Microsoft.EntityFrameworkCore;
using RestaurantManagement.Models;

namespace RestaurantManagement.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Employe> Employes => Set<Employe>();
        public DbSet<Planning> Plannings => Set<Planning>();
        public DbSet<Tache> Taches => Set<Tache>();
        public DbSet<TableRestaurant> TablesRestaurant => Set<TableRestaurant>();
        public DbSet<Reservation> Reservations => Set<Reservation>();
        public DbSet<Commande> Commandes => Set<Commande>();
        public DbSet<LigneCommande> LignesCommande => Set<LigneCommande>();
        public DbSet<Plat> Plats => Set<Plat>();
        public DbSet<CompositionPlat> CompositionsPlat => Set<CompositionPlat>();
        public DbSet<Ingredient> Ingredients => Set<Ingredient>();
        public DbSet<MouvementStock> MouvementsStock => Set<MouvementStock>();
        public DbSet<Promotion> Promotions => Set<Promotion>();
        public DbSet<Facture> Factures => Set<Facture>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Composite key for CompositionPlat
            modelBuilder.Entity<CompositionPlat>()
                .HasKey(cp => new { cp.PlatId, cp.IngredientId });

            // Unique constraints
            modelBuilder.Entity<Employe>()
                .HasIndex(e => e.Email)
                .IsUnique();

            modelBuilder.Entity<TableRestaurant>()
                .HasIndex(t => t.Numero)
                .IsUnique();

            modelBuilder.Entity<Commande>()
                .HasIndex(c => c.NumeroTicket)
                .IsUnique();

            modelBuilder.Entity<Promotion>()
                .HasIndex(p => p.Code)
                .IsUnique();

            modelBuilder.Entity<Facture>()
                .HasIndex(f => f.NumeroFacture)
                .IsUnique();

            // Employe -> Planning (1 -> 0..*)
            modelBuilder.Entity<Planning>()
                .HasOne(p => p.Employe)
                .WithMany(e => e.Plannings)
                .HasForeignKey(p => p.EmployeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Employe -> Tache (1 -> 0..*)
            modelBuilder.Entity<Tache>()
                .HasOne(t => t.Employe)
                .WithMany(e => e.Taches)
                .HasForeignKey(t => t.EmployeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Employe -> Commande (1 -> 0..*)
            modelBuilder.Entity<Commande>()
                .HasOne(c => c.Employe)
                .WithMany(e => e.Commandes)
                .HasForeignKey(c => c.EmployeId)
                .OnDelete(DeleteBehavior.Restrict);

            // TableRestaurant -> Reservation (1 -> 0..*)
            modelBuilder.Entity<Reservation>()
                .HasOne(r => r.TableRestaurant)
                .WithMany(t => t.Reservations)
                .HasForeignKey(r => r.TableRestaurantId)
                .OnDelete(DeleteBehavior.Cascade);

            // TableRestaurant -> Commande (0..1 -> 0..*)
            modelBuilder.Entity<Commande>()
                .HasOne(c => c.TableRestaurant)
                .WithMany(t => t.Commandes)
                .HasForeignKey(c => c.TableRestaurantId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Commande -> LigneCommande (1 -> 1..*) with Cascade Delete
            modelBuilder.Entity<LigneCommande>()
                .HasOne(l => l.Commande)
                .WithMany(c => c.Lignes)
                .HasForeignKey(l => l.CommandeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Plat -> LigneCommande (1 -> 0..*)
            modelBuilder.Entity<LigneCommande>()
                .HasOne(l => l.Plat)
                .WithMany(p => p.LignesCommande)
                .HasForeignKey(l => l.PlatId)
                .OnDelete(DeleteBehavior.Restrict);

            // Plat -> CompositionPlat (1 -> 1..*) with Cascade Delete
            modelBuilder.Entity<CompositionPlat>()
                .HasOne(cp => cp.Plat)
                .WithMany(p => p.Compositions)
                .HasForeignKey(cp => cp.PlatId)
                .OnDelete(DeleteBehavior.Cascade);

            // Ingredient -> CompositionPlat (1 -> 0..*)
            modelBuilder.Entity<CompositionPlat>()
                .HasOne(cp => cp.Ingredient)
                .WithMany(i => i.Compositions)
                .HasForeignKey(cp => cp.IngredientId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ingredient -> MouvementStock (1 -> 0..*)
            modelBuilder.Entity<MouvementStock>()
                .HasOne(m => m.Ingredient)
                .WithMany(i => i.Mouvements)
                .HasForeignKey(m => m.IngredientId)
                .OnDelete(DeleteBehavior.Cascade);

            // Commande -> Facture (1 -> 0..1)
            modelBuilder.Entity<Facture>()
                .HasOne(f => f.Commande)
                .WithOne(c => c.Facture)
                .HasForeignKey<Facture>(f => f.CommandeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Promotion -> Facture (0..1 -> 0..*)
            modelBuilder.Entity<Facture>()
                .HasOne(f => f.Promotion)
                .WithMany(p => p.Factures)
                .HasForeignKey(f => f.PromotionId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Promotion <-> Plat (Many-to-Many)
            modelBuilder.Entity<Promotion>()
                .HasMany(p => p.PlatsCibles)
                .WithMany(pl => pl.Promotions)
                .UsingEntity(j => j.ToTable("PromotionPlats"));
        }
    }
}
