using System.Net;
using System.Net.Http.Json;
using OrdersService.DTOs;
using OrdersService.Models;

namespace OrdersService.Services;

public class ItemsClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;

    public ItemsClient(
        HttpClient http,
        IConfiguration config)
    {
        _http = http;
        _config = config;
    }

    public async Task<ItemDetailsDto?> GetItemAsync(int id)
    {
        using var response =
            await _http.GetAsync($"api/items/{id}");

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();

        return await response.Content
            .ReadFromJsonAsync<ItemDetailsDto>();
    }

    public async Task<HttpStatusCode> PurchaseAsync(Order order)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post, "api/internal/stock/purchase");

        request.Headers.Add(
            "X-Internal-Key",
            _config["Stock:Key"]
            ?? throw new InvalidOperationException("Stock key missing."));

        request.Content = JsonContent.Create(new
        {
            order.PurchaseKey,
            order.ItemId,
            order.Quantity,
            ExpectedPrice = order.UnitPrice
        });

        using var response = await _http.SendAsync(request);

        return response.StatusCode;
    }
}
