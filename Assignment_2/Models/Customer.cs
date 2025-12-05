using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Assignment_2.Models
{
    public class Customer
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Range(1000, 9999, ErrorMessage = "Customer ID must be between 1000 and 9999")]
        public int CustomerID { get; set; }
        
        [Required(ErrorMessage = "Name is required")]
        [StringLength(50, ErrorMessage = "Name cannot exceed 50 characters")]
        public string Name { get; set; }
        
        [StringLength(11, ErrorMessage = "TFN cannot exceed 11 characters")]
        [RegularExpression(@"^\d{3}\s\d{3}\s\d{3}$",
            ErrorMessage = "TFN must be in format ### ### ###")]
        public string TFN { get; set; }
        
        [StringLength(50, ErrorMessage = "Address cannot exceed 50 characters")]
        public string Address { get; set; }
        
        [StringLength(40, ErrorMessage = "City cannot exceed 40 characters")]
        public string City { get; set; }
        
        [StringLength(3, ErrorMessage = "State cannot exceed 3 characters")]
        [RegularExpression(@"^[A-Z]{2,3}$",
            ErrorMessage = "State must be 2-3 uppercase letters (e.g., VIC, NSW, ACT)")]
        public string State { get; set; }
        
        [StringLength(4, ErrorMessage = "Postcode must be 4 characters")]
        [RegularExpression(@"^\d{4}$",
            ErrorMessage = "Postcode must be 4 digits")]
        public string Postcode { get; set; }
        
        [StringLength(12, ErrorMessage = "Mobile cannot exceed 12 characters")]
        [RegularExpression(@"^04\d{2} \d{3} \d{3}$",
            ErrorMessage = "Mobile must be in format 04## ### ### (e.g., 0412 345 678)")]
        public string Mobile { get; set; }
        
        // Navigation
        public virtual Login Login { get; set; }
        public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
    }
}