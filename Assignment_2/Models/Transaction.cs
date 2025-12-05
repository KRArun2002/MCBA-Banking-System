using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment_2.Models
{
    public class Transaction
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int TransactionID { get; set; }

        [Required]
        [Column(TypeName = "char(1)")]
        [RegularExpression("^[DWTSB]$")]
        public string TransactionType { get; set; }

        [Required]
        public int AccountNumber { get; set; }

        public int? DestinationAccountNumber { get; set; }

        [Required]
        [Column(TypeName = "money")]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [StringLength(30)]
        public string Comment { get; set; }

        [Required]
        [Column(TypeName = "datetime2")]
        public DateTime TransactionTimeUtc { get; set; }

        // Navigation
        [ForeignKey(nameof(AccountNumber))]
        public virtual Account Account { get; set; }

        [ForeignKey(nameof(DestinationAccountNumber))]
        public virtual Account DestinationAccount { get; set; }
    }
}