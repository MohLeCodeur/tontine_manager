using System;
using System.Linq;
using Microsoft.AspNetCore.Identity;
using TontineManager.Models;

namespace TontineManager.Data
{
    public static class DbInitializer
    {
        public static void Initialize(TontineDbContext context)
        {
            try
            {
                context.Database.EnsureCreated();

                var superAdmin = context.Users.FirstOrDefault(u => u.Telephone == "76000000");
                if (superAdmin != null)
                {
                    superAdmin.Role = "SuperAdmin";
                    context.SaveChanges();
                }

                if (context.Users.Any())
                {
                    return; // Database has been seeded
                }

                var hasher = new PasswordHasher<User>();

                var admin = new User
                {
                    NomComplet = "Adama Diarra",
                    Telephone = "76000000",
                    Email = "adama@tontine.ml",
                    Role = "SuperAdmin",
                    DateInscription = DateTime.Now
                };
                admin.MotDePasseHash = hasher.HashPassword(admin, "123456");

                var membre1 = new User
                {
                    NomComplet = "Oumar Traoré",
                    Telephone = "76000001",
                    Email = "oumar@tontine.ml",
                    Role = "Membre",
                    DateInscription = DateTime.Now
                };
                membre1.MotDePasseHash = hasher.HashPassword(membre1, "123456");

                var membre2 = new User
                {
                    NomComplet = "Fatoumata Coulibaly",
                    Telephone = "76000002",
                    Email = "fatou@tontine.ml",
                    Role = "Membre",
                    DateInscription = DateTime.Now
                };
                membre2.MotDePasseHash = hasher.HashPassword(membre2, "123456");

                context.Users.AddRange(admin, membre1, membre2);
                context.SaveChanges();

                var tontine = new Tontine
                {
                    Nom = "Tontine Solidarité Bamako",
                    Description = "Tontine mensuelle pour l'épargne et le financement de projets.",
                    MontantPart = 25000,
                    Frequence = "Mensuelle",
                    DateDebut = DateTime.Today,
                    DateFin = DateTime.Today.AddMonths(6),
                    Statut = "EnAttente",
                    CreeParUserId = admin.Id
                };
                context.Tontines.Add(tontine);
                context.SaveChanges();

                var mt1 = new MembreTontine
                {
                    TontineId = tontine.Id,
                    UtilisateurId = admin.Id,
                    OrdreTirage = 1,
                    DateIntegration = DateTime.Now,
                    Statut = "Actif"
                };

                var mt2 = new MembreTontine
                {
                    TontineId = tontine.Id,
                    UtilisateurId = membre1.Id,
                    OrdreTirage = 2,
                    DateIntegration = DateTime.Now,
                    Statut = "Actif"
                };

                context.MembresTontines.AddRange(mt1, mt2);
                context.SaveChanges();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing database: {ex.Message}");
            }
        }
    }
}
