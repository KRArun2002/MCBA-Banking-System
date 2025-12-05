namespace Assignment_2.AdminAPI.Models;

public class LoginResponse
{
    public string Token { get; set; }
    public DateTime Expiration { get; set; }
}