using Microsoft.EntityFrameworkCore;
using QuotesApi.Data;
using QuotesApi.Models;

namespace QuotesApi.Repositories;

public class CollectionRepository : ICollectionRepository
{
    private readonly QuotesDbContext _db;

    public CollectionRepository(QuotesDbContext db)
    {
        _db = db;
    }

    public async Task<Collection?> GetById(int id, CancellationToken ct)
    {
        return await _db.Collections
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task Add(Collection collection, CancellationToken ct)
    {
        _db.Collections.Add(collection);
        await _db.SaveChangesAsync(ct);
    }

    public async Task Update(Collection collection, CancellationToken ct)
    {
        await _db.SaveChangesAsync(ct);
    }

    public async Task Delete(Collection collection, CancellationToken ct)
    {
        _db.Collections.Remove(collection);
        await _db.SaveChangesAsync(ct);
    }
}