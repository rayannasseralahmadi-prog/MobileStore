using System.Net.Http;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using MobileStore.Client.Models;

namespace MobileStore.Client.Services;

public class StoreApi
{
    private readonly HttpClient _http;

    public LoginResult? Session { get; private set; }

    public bool IsLoggedIn => Session != null;
    public bool IsAdmin => Session?.Role == "Admin";

    public StoreApi(HttpClient http)
    {
        _http = http;
    }

    public async Task<T> SendAsync<T>(
        HttpMethod method, string path, object? body = null)
    {
        using var request = new HttpRequestMessage(method, path);

        if (Session != null)
            request.Headers.Authorization =
                new AuthenticationHeaderValue("Bearer", Session.Token);

        if (body != null)
            request.Content = JsonContent.Create(body);

        using var response = await _http.SendAsync(request);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();

            throw new Exception(
                $"Request failed: {(int)response.StatusCode} - {detail}");
        }

        if (response.StatusCode == System.Net.HttpStatusCode.NoContent)
            return default!;

        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public async Task LoginAsync(string email, string password)
    {
        Session = await SendAsync<LoginResult>(
            HttpMethod.Post, "api/auth/login",
            new { email, password });
    }

    public async Task RegisterAsync(
        string fullName, string email,
        string password, string phoneNumber)
    {
        await SendAsync<object>(
            HttpMethod.Post, "api/auth/register",
            new { fullName, email, password, phoneNumber });
    }


    public async Task UploadImageAsync(
        int itemId, Stream stream,
        string fileName, string contentType)
    {
        using var form = new MultipartFormDataContent();
        using var file = new StreamContent(stream);

        file.Headers.ContentType =
            new MediaTypeHeaderValue(contentType);

        form.Add(file, "file", fileName);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"api/items/{itemId}/image");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", Session!.Token);

        request.Content = form;

        using var response = await _http.SendAsync(request);
        response.EnsureSuccessStatusCode();
    }

    public void Logout()
    {
        Session = null;
    }

    public Task<List<Product>> GetProductsAsync() =>
        SendAsync<List<Product>>(HttpMethod.Get, "api/items");

    public Task<List<Order>> GetOrdersAsync() =>
        SendAsync<List<Order>>(HttpMethod.Get, "api/orders");

    public Task<Order> CreateOrderAsync(int itemId, int quantity) =>
        SendAsync<Order>(HttpMethod.Post, "api/orders",
            new { itemId, quantity });

    public Task<Order> BuyAsync(int id) =>
        SendAsync<Order>(HttpMethod.Post, $"api/orders/{id}/buy");

    public async Task DeleteOrderAsync(int id)
    {
        await SendAsync<object>(
            HttpMethod.Delete, $"api/orders/{id}");
    }
}
