namespace Assignment_2.Data.DTO
{
    public class CustomerDto
    {
        public int CustomerID { get; set; }
        public string Name { get; set; }
        public string TFN { get; set; }
        public string Address { get; set; }
        public string City { get; set; }
        public string State { get; set; }
        public string Postcode { get; set; }
        public string Mobile { get; set; }
        public List<AccountDto> Accounts { get; set; }
        public LoginDto Login { get; set; }
    }
}