using QuotesApi.Models;
namespace QuotesApi.Repositories;
public interface IQuoteRepository
{
    Task<List<Quote>> GetAllAsync(int page, int size, CancellationToken ct);
    Task<Quote?> GetByIdAsync(int id, CancellationToken ct);
    Task<Quote> AddAsync(Quote quote, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}