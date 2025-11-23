// Models/Review.cs
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace WebApplication2.Models
{
    public class Review
    {
        public int ReviewId { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; } // 1 à 5

        [Required]
        [StringLength(500)]
        public string Comment { get; set; } = string.Empty;

        [Display(Name = "Date")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Display(Name = "Approuvé")]
        public bool IsApproved { get; set; } = false;

        // Clés étrangères
        public int ProductId { get; set; }
        public Product Product { get; set; } = null!;

        public string UserId { get; set; } = string.Empty;
        public IdentityUser User { get; set; } = null!;
    }
}