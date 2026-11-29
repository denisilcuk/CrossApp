using System.Security.Cryptography;
using Api.Contracts;
using Core;
using Core.Abstractions;
using Core.Domain;
using Core.Reports;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class ProductEndpoints
{
    public static void MapProducts(this WebApplication app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", (ICatalogStore store) =>
            TypedResults.Ok(store.List().OrderBy(p => p.Sku, StringComparer.Ordinal).Select(ProductDto.From).ToList()));

        group.MapGet("/low-stock", (ICatalogStore store, int threshold = 5) =>
            TypedResults.Ok(ReportService.LowStock(store.List(), threshold)));

        group.MapGet("/{id}", Results<Ok<ProductDto>, NotFound> (string id, ICatalogStore store) =>
            store.GetById(id) is { } found
                ? TypedResults.Ok(ProductDto.From(found))
                : TypedResults.NotFound());

        group.MapPost("/", Results<Created<ProductDto>, ValidationProblem, ProblemHttpResult> (SaveProductRequest request, ICatalogStore store) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);

            var id = Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            var created = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
            try
            {
                store.Add(created);
            }
            catch (DomainException ex) // напр. повторний артикул (UNIQUE у БД)
            {
                return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: ex.Message);
            }
            return TypedResults.Created($"/api/products/{created.Id}", ProductDto.From(created));
        });

        group.MapPut("/{id}", Results<Ok<ProductDto>, NotFound, ValidationProblem, ProblemHttpResult> (string id, SaveProductRequest request, ICatalogStore store) =>
        {
            if (!request.TryValidate(out var errors))
                return TypedResults.ValidationProblem(errors);
            if (store.GetById(id) is null)
                return TypedResults.NotFound();

            // PUT замінює стан: створюємо валідний Product з тим самим id.
            var replacement = Product.Create(id, request.Sku, request.Name, request.Unit, request.Quantity);
            try
            {
                store.Update(replacement);
            }
            catch (DomainException ex)
            {
                return TypedResults.Problem(statusCode: StatusCodes.Status409Conflict, title: "Conflict", detail: ex.Message);
            }
            return TypedResults.Ok(ProductDto.From(replacement));
        });

        group.MapDelete("/{id}", Results<NoContent, NotFound> (string id, ICatalogStore store) =>
            store.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound());
    }
}
