namespace QuotesApi.Models;

public class Collection
{
    private List<CollectionItem> _items = new();

    private Collection() { }

    public int Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string OwnerId { get; private set; } = string.Empty;

    public IReadOnlyCollection<CollectionItem> Items => _items.AsReadOnly();

    public Collection(string name, string ownerId)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length < 3 || name.Length > 80)
            throw new ArgumentException("Collection name must be between 3 and 80 characters.");

        if (string.IsNullOrWhiteSpace(ownerId))
            throw new ArgumentException("OwnerId is required.");

        Name = name;
        OwnerId = ownerId;
    }

    public void AddItem(int quoteId)
    {
        if (quoteId <= 0)
            throw new ArgumentException("Invalid QuoteId.");

        if (_items.Count >= 50)
            throw new InvalidOperationException("A collection cannot contain more than 50 quotes.");

        if (_items.Any(item => item.QuoteId == quoteId))
            throw new InvalidOperationException("Duplicate quotes are not allowed.");

        _items.Add(new CollectionItem(quoteId, DateTime.UtcNow));
    }

    public void RemoveItem(int quoteId)
    {
        var item = _items.FirstOrDefault(item => item.QuoteId == quoteId);

        if (item != null)
            _items.Remove(item);
    }
}