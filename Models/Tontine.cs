using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class Tontine
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Le nom de la tontine est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Nom de la Tontine")]
        public string Nom { get; set; } = string.Empty;

        [Required(ErrorMessage = "La description est obligatoire.")]
        [StringLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le montant de la cotisation est obligatoire.")]
        [Range(100, 10000000, ErrorMessage = "Le montant doit être supérieur à 100 FCFA.")]
        [Display(Name = "Montant de la part (FCFA)")]
        public decimal MontantPart { get; set; }

        [Required(ErrorMessage = "La fréquence de cotisation est obligatoire.")]
        [StringLength(20)]
        [Display(Name = "Fréquence")]
        public string Frequence { get; set; } = "Mensuelle"; // "Hebdomadaire", "Mensuelle"

        [Required(ErrorMessage = "La date de début est obligatoire.")]
        [Display(Name = "Date de début")]
        [DataType(DataType.Date)]
        public DateTime DateDebut { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "La date de fin estimée est obligatoire.")]
        [Display(Name = "Date de fin")]
        [DataType(DataType.Date)]
        public DateTime DateFin { get; set; } = DateTime.Today.AddMonths(6);

        [Required]
        [StringLength(20)]
        public string Statut { get; set; } = "EnAttente"; // "EnAttente", "Active", "Terminee"

        [Display(Name = "Créateur")]
        public int CreeParUserId { get; set; }
        public virtual User? CreePar { get; set; }

        // Navigation properties
        public virtual ICollection<MembreTontine> Membres { get; set; } = new List<MembreTontine>();
        public virtual ICollection<Cotisation> Cotisations { get; set; } = new List<Cotisation>();
        public virtual ICollection<Versement> Versements { get; set; } = new List<Versement>();
    }
}
