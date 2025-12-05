namespace Assignment_2.AdminPortal.Models;

public class BillPayViewModel
{
    public int BillPayID { get; set; }
    public int AccountNumber { get; set; }
    public int PayeeID { get; set; }
    public string PayeeName { get; set; }
    public decimal Amount { get; set; }
    public DateTime ScheduleTimeUtc { get; set; }
    public string Period { get; set; }
    public bool IsBlocked { get; set; }

    public string PeriodDisplay => Period == "M" ? "Monthly" : "One-time";
}