using Assignment_2.AdminPortal.Models;
using Newtonsoft.Json;
using System.Net.Http.Headers;
using System.Text;

namespace Assignment_2.AdminPortal.Services;

public class AdminApiService : IAdminApiService
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private const string BaseUrl = "http://localhost:5220/api/";

    public AdminApiService(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    private void SetAuthorizationHeader()
    {
        var token = _httpContextAccessor.HttpContext?.Session.GetString("JwtToken");
        if (!string.IsNullOrEmpty(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", token);
        }
    }

    public async Task<string> LoginAsync(string username, string password)
    {
        var loginRequest = new { Username = username, Password = password };
        var content = new StringContent(
            JsonConvert.SerializeObject(loginRequest),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PostAsync("Auth/login", content);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadAsStringAsync();
            var loginResponse = JsonConvert.DeserializeObject<LoginResponse>(result);
            return loginResponse.Token;
        }

        return null;
    }

    public async Task<List<PayeeViewModel>> GetPayeesAsync(string postcode = null)
    {
        SetAuthorizationHeader();

        var url = string.IsNullOrEmpty(postcode)
            ? "payees"
            : $"payees?postcode={postcode}";

        var response = await _httpClient.GetAsync(url);

        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<PayeeViewModel>>(content);
        }

        return new List<PayeeViewModel>();
    }

    public async Task<PayeeViewModel> GetPayeeAsync(int id)
    {
        SetAuthorizationHeader();

        var response = await _httpClient.GetAsync($"payees/{id}");

        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<PayeeViewModel>(content);
        }

        return null;
    }

    public async Task<bool> UpdatePayeeAsync(PayeeViewModel payee)
    {
        SetAuthorizationHeader();

        var content = new StringContent(
            JsonConvert.SerializeObject(payee),
            Encoding.UTF8,
            "application/json");

        var response = await _httpClient.PutAsync($"payees/{payee.PayeeID}", content);

        return response.IsSuccessStatusCode;
    }

    public async Task<List<BillPayViewModel>> GetBillPaysAsync()
    {
        SetAuthorizationHeader();

        var response = await _httpClient.GetAsync("billpays");

        if (response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            return JsonConvert.DeserializeObject<List<BillPayViewModel>>(content);
        }

        return new List<BillPayViewModel>();
    }

    public async Task<bool> BlockBillPayAsync(int id)
    {
        SetAuthorizationHeader();

        var response = await _httpClient.PostAsync($"billpays/{id}/block", null);

        return response.IsSuccessStatusCode;
    }

    public async Task<bool> UnblockBillPayAsync(int id)
    {
        SetAuthorizationHeader();

        var response = await _httpClient.PostAsync($"billpays/{id}/unblock", null);

        return response.IsSuccessStatusCode;
    }

    private class LoginResponse
    {
        public string Token { get; set; }
        public DateTime Expiration { get; set; }
    }
}