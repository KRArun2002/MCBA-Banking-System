using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment_2.Models
{
    public class Account
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Range(1000, 9999)]
        public int AccountNumber { get; set; }

        [Required]
        [Column(TypeName = "char(1)")]
        [RegularExpression("^[CS]$")]
        public string AccountType { get; set; }

        [Required]
        public int CustomerID { get; set; }

        [Required]
        [Column(TypeName = "money")]
        public decimal Balance { get; set; }

        // Navigation
        [ForeignKey(nameof(CustomerID))]
        public virtual Customer Customer { get; set; }
        
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public virtual ICollection<BillPay> BillPays { get; set; } = new List<BillPay>();
    }
}