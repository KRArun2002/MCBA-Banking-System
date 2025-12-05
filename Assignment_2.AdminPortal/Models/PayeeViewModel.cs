using System.ComponentModel.DataAnnotations;

namespace Assignment_2.AdminPortal.Models;

public class PayeeViewModel
{
    public int PayeeID { get; set; }

    [Required]
    [StringLength(50)]
    public string Name { get; set; }

    [Required]
    [StringLength(50)]
    public string Address { get; set; }

    [Required]
    [StringLength(40)]
    public string City { get; set; }

    [Required]
    [StringLength(3)]
    [RegularExpression(@"^[A-Z]{2,3}$")]
    public string State { get; set; }

    [Required]
    [StringLength(4)]
    [RegularExpression(@"^\d{4}$")]
    public string Postcode { get; set; }

    [Required]
    [StringLength(14)]
    [RegularExpression(@"^\(0\d\) \d{4} \d{4}$")]
    public string Phone { get; set; }
}