using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Models;
using Microsoft.Extensions.Logging;

namespace QuotesApi.Repositories;

public class QuoteRepository : IQuoteRepository
{
    private readonly QuotesDbContext _db;
    private readonly ILogger<QuoteRepository> _logger;

    public QuoteRepository(QuotesDbContext db, ILogger<QuoteRepository> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<Quote>> GetAllAsync(int page, int size, CancellationToken ct)
    {
        return await _db.Quotes
            .OrderBy(q => q.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .ToListAsync(ct);
    }

    public async Task<Quote?> GetByIdAsync(int id, CancellationToken ct)
    {
        return await _db.Quotes.FirstOrDefaultAsync(q => q.Id == id, ct);
    }

    public async Task<Quote> AddAsync(Quote quote, CancellationToken ct)
    {
        _db.Quotes.Add(quote);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Created quote {QuoteId}", quote.Id);
        return quote;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var quote = await GetByIdAsync(id, ct);

        if (quote is null) return false;

        _db.Quotes.Remove(quote);
        await _db.SaveChangesAsync(ct);
        _logger.LogInformation("Deleted quote {QuoteId}", id);
        return true;
    }
}