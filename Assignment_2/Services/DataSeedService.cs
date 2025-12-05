using System.Globalization;
using System.Text.Json;
using Assignment_2.Data;
using Assignment_2.Data.DTO;
using Assignment_2.Models;
using Microsoft.EntityFrameworkCore;

namespace Assignment_2.Services
{
    public class DataSeedService
    {
        private const string CustomersWebServiceUrl = 
            "https://coreteaching01.csit.rmit.edu.au/~e103884/wdt/services/customers/";

        private readonly McbaContext _context;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<DataSeedService> _logger;

        public DataSeedService(
            McbaContext context,
            IHttpClientFactory httpClientFactory,
            ILogger<DataSeedService> logger)
        {
            _context = context;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public async Task SeedDataAsync()
        {
            try
            {
                // Check if customers already exist - if yes, skip seeding
                if (await _context.Customers.AnyAsync())
                {
                    _logger.LogInformation("Customers already exist in database. Skipping data seeding.");
                    return;
                }

                _logger.LogInformation("Starting data seeding from web service...");

                // Fetch customer data from web service
                var customers = await FetchCustomersFromWebServiceAsync();

                if (customers == null || customers.Count == 0)
                {
                    _logger.LogWarning("No customer data retrieved from web service.");
                    return;
                }

                // Insert customers and related data
                await InsertCustomersAsync(customers);

                // Seed Payee data
                await SeedPayeesAsync();

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Data seeding completed successfully. {customers.Count} customers inserted.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred during data seeding.");
                throw;
            }
        }

        private async Task<List<CustomerDto>> FetchCustomersFromWebServiceAsync()
        {
            try
            {
                var httpClient = _httpClientFactory.CreateClient();
                httpClient.Timeout = TimeSpan.FromSeconds(30);

                _logger.LogInformation($"Fetching customer data from: {CustomersWebServiceUrl}");

                var response = await httpClient.GetAsync(CustomersWebServiceUrl);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var customers = JsonSerializer.Deserialize<List<CustomerDto>>(json, options);

                _logger.LogInformation($"Successfully retrieved {customers?.Count ?? 0} customers from web service.");

                return customers ?? new List<CustomerDto>();
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(ex, "HTTP request failed while fetching customer data.");
                throw;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to deserialize JSON response.");
                throw;
            }
        }

        private async Task InsertCustomersAsync(List<CustomerDto> customerDtos)
        {
            foreach (var customerDto in customerDtos)
            {
                // Create Customer entity
                var customer = new Customer
                {
                    CustomerID = customerDto.CustomerID,
                    Name = customerDto.Name,
                    TFN = customerDto.TFN,
                    Address = customerDto.Address,
                    City = customerDto.City,
                    State = customerDto.State,
                    Postcode = customerDto.Postcode,
                    Mobile = customerDto.Mobile
                };

                await _context.Customers.AddAsync(customer);

                // Create Login entity
                var login = new Login
                {
                    LoginID = customerDto.Login.LoginID,
                    CustomerID = customerDto.CustomerID,
                    PasswordHash = customerDto.Login.PasswordHash
                };

                await _context.Logins.AddAsync(login);

                // Create Account entities
                foreach (var accountDto in customerDto.Accounts)
                {
                    // Calculate balance as sum of all transactions
                    decimal balance = accountDto.Transactions.Sum(t => t.Amount);

                    var account = new Account
                    {
                        AccountNumber = accountDto.AccountNumber,
                        AccountType = accountDto.AccountType,
                        CustomerID = customerDto.CustomerID,
                        Balance = balance
                    };

                    await _context.Accounts.AddAsync(account);

                    // Create Transaction entities (all as Deposit type 'D')
                    foreach (var transactionDto in accountDto.Transactions)
                    {
                        var transaction = new Transaction
                        {
                            TransactionType = "D", // All initial transactions are deposits
                            AccountNumber = accountDto.AccountNumber,
                            DestinationAccountNumber = null,
                            Amount = transactionDto.Amount,
                            Comment = transactionDto.Comment,
                            TransactionTimeUtc = ParseTransactionDateTime(transactionDto.TransactionTimeUtc)
                        };

                        await _context.Transactions.AddAsync(transaction);
                    }
                }

                _logger.LogInformation($"Inserted customer: {customer.Name} (ID: {customer.CustomerID})");
            }
        }

        private async Task SeedPayeesAsync()
        {
            var payees = new List<Payee>
            {
                new Payee
                {
                    Name = "Optus",
                    Address = "1 City Road",
                    City = "Melbourne",
                    State = "VIC",
                    Postcode = "3000",
                    Phone = "(02) 9876 5432"
                },
                new Payee
                {
                    Name = "Telstra",
                    Address = "2 City Road",
                    City = "Melbourne",
                    State = "VIC",
                    Postcode = "3000",
                    Phone = "(03) 9976 2345"
                }
            };

            await _context.Payees.AddRangeAsync(payees);

            _logger.LogInformation($"Inserted {payees.Count} payees.");
        }

        private DateTime ParseTransactionDateTime(string dateTimeString)
        {
            // Format: <day>/<month>/<year> <hour>:<minute>:<second> <AM or PM>
            
            var formats = new[]
            {
                "d/M/yyyy h:mm:ss tt",
                "dd/MM/yyyy h:mm:ss tt",
                "d/M/yyyy hh:mm:ss tt",
                "dd/MM/yyyy hh:mm:ss tt"
            };

            if (DateTime.TryParseExact(
                dateTimeString,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out DateTime result))
            {
                return result;
            }

            _logger.LogWarning($"Failed to parse transaction date/time: {dateTimeString}. Using current UTC time.");
            return DateTime.UtcNow;
        }
    }
}