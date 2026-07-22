using System;
using System.ComponentModel.DataAnnotations;

namespace TontineManager.Models
{
    public class Notification
    {
        public int Id { get; set; }

        [Required]
        public int UtilisateurId { get; set; }
        public virtual User? Utilisateur { get; set; }

        [Required]
        [StringLength(500)]
        public string Message { get; set; } = string.Empty;

        [Required]
        public DateTime DateCreation { get; set; } = DateTime.Now;

        [Required]
        public bool EstLu { get; set; } = false;
    }
}
