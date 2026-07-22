using Microsoft.EntityFrameworkCore;
using TontineManager.Models;

namespace TontineManager.Data
{
    public class TontineDbContext : DbContext
    {
        public TontineDbContext(DbContextOptions<TontineDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Tontine> Tontines { get; set; }
        public DbSet<MembreTontine> MembresTontines { get; set; }
        public DbSet<Cotisation> Cotisations { get; set; }
        public DbSet<Versement> Versements { get; set; }
        public DbSet<Notification> Notifications { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Table names
            modelBuilder.Entity<User>().ToTable("users");
            modelBuilder.Entity<Tontine>().ToTable("tontines");
            modelBuilder.Entity<MembreTontine>().ToTable("membrestontines");
            modelBuilder.Entity<Cotisation>().ToTable("cotisations");
            modelBuilder.Entity<Versement>().ToTable("versements");
            modelBuilder.Entity<Notification>().ToTable("notifications");

            // Precision for decimals to avoid long trailing zeroes
            modelBuilder.Entity<Tontine>().Property(t => t.MontantPart).HasPrecision(18, 2);
            modelBuilder.Entity<Cotisation>().Property(c => c.MontantPaye).HasPrecision(18, 2);
            modelBuilder.Entity<Versement>().Property(v => v.MontantVerse).HasPrecision(18, 2);

            // Composite key for MembreTontine
            modelBuilder.Entity<MembreTontine>()
                .HasKey(mt => new { mt.TontineId, mt.UtilisateurId });

            // Relationships
            modelBuilder.Entity<MembreTontine>()
                .HasOne(mt => mt.Tontine)
                .WithMany(t => t.Membres)
                .HasForeignKey(mt => mt.TontineId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<MembreTontine>()
                .HasOne(mt => mt.Utilisateur)
                .WithMany(u => u.Participations)
                .HasForeignKey(mt => mt.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);

            // Tontine - Creator relationship
            modelBuilder.Entity<Tontine>()
                .HasOne(t => t.CreePar)
                .WithMany()
                .HasForeignKey(t => t.CreeParUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Cotisation relationships
            modelBuilder.Entity<Cotisation>()
                .HasOne(c => c.Tontine)
                .WithMany(t => t.Cotisations)
                .HasForeignKey(c => c.TontineId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Cotisation>()
                .HasOne(c => c.Cotiseur)
                .WithMany(u => u.Cotisations)
                .HasForeignKey(c => c.CotiseurId)
                .OnDelete(DeleteBehavior.Cascade);

            // Versement relationships
            modelBuilder.Entity<Versement>()
                .HasOne(v => v.Tontine)
                .WithMany(t => t.Versements)
                .HasForeignKey(v => v.TontineId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Versement>()
                .HasOne(v => v.Beneficiaire)
                .WithMany(u => u.Versements)
                .HasForeignKey(v => v.BeneficiaireId)
                .OnDelete(DeleteBehavior.Cascade);

            // Notification relationships
            modelBuilder.Entity<Notification>()
                .HasOne(n => n.Utilisateur)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UtilisateurId)
                .OnDelete(DeleteBehavior.Cascade);

            // Unique phone constraint
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Telephone)
                .IsUnique();
        }
    }
}
