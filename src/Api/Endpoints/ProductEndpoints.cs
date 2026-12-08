using System.Security.Cryptography;
using Api.Contracts;
using Api.Filters;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Microsoft.AspNetCore.Http.HttpResults; // ДОДАНО: для Results<>, Ok<>, NotFound, Created, NoContent
using Microsoft.AspNetCore.Mvc;              // ДОДАНО: для ValidationProblem

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        // GET з пагінацією
        group.MapGet("/", (ICatalogStore store, int page = 1, int pageSize = 10, string? search = null) =>
        {
            var allItems = store.List();

            if (!string.IsNullOrWhiteSpace(search))
            {
                allItems = allItems.Where(p =>
                    p.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Sku.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            var total = allItems.Count;
            var items = allItems
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => p.ToDto())
                .ToList();

            return TypedResults.Ok(new PagedResult<ProductDto>(items, total));
        });

        // GET за ID
        group.MapGet("/{id}", Results<Ok<ProductDto>, NotFound>
            (string id, ICatalogStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(found.ToDto())
                : TypedResults.NotFound());

        // POST
        group.MapPost("/", Results<Created<ProductDto>, ValidationProblem>
            (SaveProductRequest request, ICatalogStore store) =>
            {
                var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
                var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
                store.Add(created);
                return TypedResults.Created($"/api/products/{created.Id}", created.ToDto());
            })
            .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // PUT
        group.MapPut("/{id}", Results<Ok<ProductDto>, NotFound, ValidationProblem>
            (string id, SaveProductRequest request, ICatalogStore store) =>
            {
                if (store.GetById(id) is null) return TypedResults.NotFound();

                var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
                store.Update(replacement);
                return TypedResults.Ok(replacement.ToDto());
            })
            .AddEndpointFilter<ValidationFilter<SaveProductRequest>>();

        // DELETE
        group.MapDelete("/{id}", Results<NoContent, NotFound>
            (string id, ICatalogStore store) =>
            store.Remove(id)
                ? TypedResults.NoContent()
                : TypedResults.NotFound());
    }
}
