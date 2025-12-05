using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Assignment_2.Models
{
    public class BillPay
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BillPayID { get; set; }

        [Required]
        public int AccountNumber { get; set; }

        [Required]
        public int PayeeID { get; set; }

        [Required]
        [Column(TypeName = "money")]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }

        [Required]
        [Column(TypeName = "datetime2")]
        public DateTime ScheduleTimeUtc { get; set; }

        [Required]
        [Column(TypeName = "char(1)")]
        [RegularExpression("^[OM]$")]
        public string Period { get; set; }

        public bool IsBlocked { get; set; } = false;

        [Column(TypeName = "datetime2")]
        public DateTime? LastProcessedUtc { get; set; }

        [StringLength(200)]
        public string FailureReason { get; set; }

        public bool HasFailed { get; set; } = false;

        // Navigation
        [ForeignKey(nameof(AccountNumber))]
        public virtual Account Account { get; set; }

        [ForeignKey(nameof(PayeeID))]
        public virtual Payee Payee { get; set; }
    }
}