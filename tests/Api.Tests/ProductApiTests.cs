using System.Net;
using System.Net.Http.Json;
using Api.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.Tests;

// ДОДАТКОВЕ 4: Інтеграційні тести
public class ProductApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public ProductApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Post_ValidRequest_Returns201AndLocation()
    {
        // Arrange
        var request = new SaveProductRequest("SKU-TEST", "Тестовий товар", "шт", 10);

        // Act
        var response = await _client.PostAsJsonAsync("/api/products", request);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        
        var created = await response.Content.ReadFromJsonAsync<Core.Dto.ProductDto>();
        Assert.NotNull(created);
        Assert.Equal("SKU-TEST", created.Sku);

        // Перевіряємо GET за отриманим Location
        var getResponse = await _client.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Post_InvalidRequest_Returns400()
    {
        // Arrange
        var request = new SaveProductRequest("", "", "", -5);

        // Act
        var response = await _client.PostAsJsonAsync("/api/products", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
