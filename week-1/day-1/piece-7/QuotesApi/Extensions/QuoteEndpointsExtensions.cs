using Microsoft.AspNetCore.Mvc;
using QuotesApi.Models;
using QuotesApi.Repositories;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
namespace QuotesApi.Extensions;

public static class QuoteEndpointsExtensions
{
    public static IEndpointRouteBuilder MapQuoteEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/quotes");

        group.MapGet("/", async (
            int page, int size, IQuoteRepository repo, CancellationToken ct) =>
        {
            if (page < 1 || size < 1 || size > 100)
                return Results.ValidationProblem(new Dictionary<string, string[]>
                {
                    ["pagination"] = ["Page must be positive and size must be between 1 and 100."]
                });

            var quotes = await repo.GetAllAsync(page, size, ct);
            return Results.Ok(quotes);
        });

        group.MapPost("/", async (
            [FromBody] Quote quote, IQuoteRepository repo,
            ILogger<Program> logger, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (string.IsNullOrWhiteSpace(quote.Author))
                errors["author"] = ["Author is required."];
            if (string.IsNullOrWhiteSpace(quote.Text))
                errors["text"] = ["Quote text is required."];

            if (errors.Count > 0)
                return Results.ValidationProblem(errors);

            var created = await repo.AddAsync(quote, ct);
            logger.LogInformation("Quote {QuoteId} created", created.Id);
            return Results.Created($"/api/quotes/{created.Id}", created);
        });

        group.MapGet("/{id:int}", async (
            int id, IQuoteRepository repo, CancellationToken ct) =>
        {
            var quote = await repo.GetByIdAsync(id, ct);
            return quote is null ? Results.NotFound() : Results.Ok(quote);
        });

        group.MapDelete("/{id:int}", async (
            int id, IQuoteRepository repo, CancellationToken ct) =>
        {
            var deleted = await repo.DeleteAsync(id, ct);
            return deleted ? Results.NoContent() : Results.NotFound();
        });
var collections = app.MapGroup("/api/collections");

collections.MapPost("/", async (
    string name,
    string ownerId,
    ICollectionRepository repo,
    CancellationToken ct) =>
{
    try
    {
        var collection = new Collection(name, ownerId);
        await repo.Add(collection, ct);

        return Results.Created(
            $"/api/collections/{collection.Id}", collection);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

collections.MapPost("/{id:int}/quotes/{quoteId:int}", async (
    int id,
    int quoteId,
    ICollectionRepository repo,
    CancellationToken ct) =>
{
    var collection = await repo.GetById(id, ct);

    if (collection is null)
        return Results.NotFound();

    try
    {
        collection.AddItem(quoteId);
        await repo.Update(collection, ct);
        return Results.Ok(collection);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
catch (InvalidOperationException ex)
{
    return Results.Problem(
        statusCode: 400,
        title: "Collection invariant violated",
        detail: ex.Message);
}
});

collections.MapDelete("/{id:int}/quotes/{quoteId:int}", async (
    int id,
    int quoteId,
    ICollectionRepository repo,
    CancellationToken ct) =>
{
    var collection = await repo.GetById(id, ct);

    if (collection is null)
        return Results.NotFound();

    collection.RemoveItem(quoteId);
    await repo.Update(collection, ct);

    return Results.NoContent();
});
        return app;
    }
}