using Assignment_2.Data;
using Assignment_2.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.Tests.Helpers;

public static class TestHelper
{
    public static McbaContext CreateInMemoryContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<McbaContext>()
            .UseSqlite(connection)
            .Options;

        var context = new McbaContext(options);
        context.Database.EnsureCreated();

        return context;
    }

    public static void SeedTestData(McbaContext context)
    {
        var simpleHash = new SimpleHashing.Net.SimpleHash();

        var customer = new Customer
        {
            CustomerID = 2100,
            Name = "Matthew Bolger",
            Address = "123 Fake Street",
            City = "Melbourne",
            State = "VIC",
            Postcode = "3000",
            Mobile = "0412 345 678"
        };

        var login = new Login
        {
            LoginID = "12345678",
            CustomerID = 2100,
            PasswordHash = simpleHash.Compute("abc123")
        };

        var savingsAccount = new Account
        {
            AccountNumber = 4100,
            AccountType = "S",
            CustomerID = 2100,
            Balance = 1000.00m
        };

        var checkingAccount = new Account
        {
            AccountNumber = 4101,
            AccountType = "C",
            CustomerID = 2100,
            Balance = 500.00m
        };

        var payee = new Payee
        {
            PayeeID = 1,
            Name = "Test Payee",
            Address = "123 Test Street",
            City = "Melbourne",
            State = "VIC",
            Postcode = "3000",
            Phone = "(03) 9999 9999"
        };

        context.Customers.Add(customer);
        context.Logins.Add(login);
        context.Accounts.AddRange(savingsAccount, checkingAccount);
        context.Payees.Add(payee);
        context.SaveChanges();
    }
}