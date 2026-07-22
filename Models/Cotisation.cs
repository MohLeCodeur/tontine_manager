using System;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class Cotisation
    {
        public int Id { get; set; }

        [Required]
        public int TontineId { get; set; }
        public virtual Tontine? Tontine { get; set; }

        [Required]
        public int CotiseurId { get; set; }
        public virtual User? Cotiseur { get; set; }

        [Required]
        [Display(Name = "Numéro du Tour")]
        public int NumeroTour { get; set; }

        [Required]
        [Display(Name = "Montant Payé (FCFA)")]
        [Range(100, 10000000)]
        public decimal MontantPaye { get; set; }

        [Required]
        [Display(Name = "Date de Paiement")]
        public DateTime DatePaiement { get; set; } = DateTime.Now;

        [Required]
        [StringLength(50)]
        [Display(Name = "Mode de Paiement")]
        public string MethodePaiement { get; set; } = "Orange Money"; // "Orange Money", "Moov Money", "Espèces"

        [Required(ErrorMessage = "La référence de transaction Mobile Money ou reçu est obligatoire.")]
        [StringLength(100)]
        [Display(Name = "Référence de Transaction")]
        public string TransactionReference { get; set; } = string.Empty;

        [Required]
        [StringLength(20)]
        [Display(Name = "Statut de Validation")]
        public string Statut { get; set; } = "EnAttente"; // "EnAttente", "Valide", "Rejete"
    }
}
