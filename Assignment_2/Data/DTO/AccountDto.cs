namespace Assignment_2.Data.DTO
{
    public class AccountDto
    {
        public int AccountNumber { get; set; }
        public string AccountType { get; set; }
        public int CustomerID { get; set; }
        public List<TransactionDto> Transactions { get; set; }
    }    
}