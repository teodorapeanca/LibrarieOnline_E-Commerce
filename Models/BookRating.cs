using System;
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Models
{
    public class BookRating
    {
        public int BookRatingId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        public int BookId { get; set; }

        [Range(1, 5)]
        public int? Rating { get; set; }

        public bool IsDismissed { get; set; } = false;

        public DateTime CreatedAt { get; set; }
            = DateTime.UtcNow;

        public DateTime? RatedAt { get; set; }

        // Relatii
        public ApplicationUser? User { get; set; }

        public Book? Book { get; set; }
    }
}