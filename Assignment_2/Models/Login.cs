using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment_2.Models
{
    public class Login
    {
        [Key]
        [Column(TypeName = "char(8)")]
        [StringLength(8)]
        [RegularExpression(@"^\d{8}$")]
        public string LoginID { get; set; }

        [Required]
        public int CustomerID { get; set; }

        [Required]
        [Column(TypeName = "char(94)")]
        [StringLength(94)]
        public string PasswordHash { get; set; }

        // Navigation
        [ForeignKey(nameof(CustomerID))]
        public virtual Customer Customer { get; set; }
    }
}