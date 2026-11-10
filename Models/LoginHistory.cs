
using System.ComponentModel.DataAnnotations;

namespace LibrarieOnline.Models
{
    public class LoginHistory
    {
        public int LoginHistoryId { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        public DateTime LoginDate { get; set; }

        public ApplicationUser? User { get; set; }
    }
}
