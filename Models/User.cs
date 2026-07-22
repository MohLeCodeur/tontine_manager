using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom complet est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Nom Complet")]
        public string NomComplet { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le numéro de téléphone est obligatoire.")]
        [Phone(ErrorMessage = "Numéro de téléphone invalide.")]
        [StringLength(50)]
        [Display(Name = "Téléphone")]
        public string Telephone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Adresse email invalide.")]
        [StringLength(100)]
        public string? Email { get; set; }

        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string MotDePasseHash { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        public string Role { get; set; } = "Membre"; // "Admin" ou "Membre"

        public DateTime DateInscription { get; set; } = DateTime.Now;

        // Navigation properties
        public virtual ICollection<MembreTontine> Participations { get; set; } = new List<MembreTontine>();
        public virtual ICollection<Cotisation> Cotisations { get; set; } = new List<Cotisation>();
        public virtual ICollection<Versement> Versements { get; set; } = new List<Versement>();
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
