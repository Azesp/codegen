using System.Data;
using System.Text.Json;
using Azesp.Attributes;
using Azesp.DataAccess;

namespace GoodLooks;

internal sealed record Product
{
    [BindingAlias("id")] public required Guid PublicId { get; init; }
    [BindingAlias("name")] public required string DisplayName { get; init; }
    [Sensitive, BindingAlias("cost")] public decimal SupplierCost { get; init; }
}

internal static class Catalog
{
    // The tenant is supplied by the trusted host, never bound from request fields.
    internal static async Task<string?> DetailAsync(DataTable snapshot, Guid tenant, string id,
        string fields, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (tenant == Guid.Empty || !Guid.TryParseExact(id, "D", out var key) || key == Guid.Empty)
            throw new ArgumentException("Invalid catalog request");

        var selected = SelectFields(fields);
        using var rows = snapshot.Clone();
        foreach (var row in Published(snapshot, tenant, token))
            if (row.Field<Guid>("PublicId") == key) rows.ImportRow(row);
        await using var reader = rows.CreateDataReader();
        var result = await Query.ReadOneAsync(reader, r => new Product
        {
            PublicId = r.GetGuid(r.GetOrdinal("PublicId")),
            DisplayName = r.GetString(r.GetOrdinal("DisplayName"))
        }, token);
        if (!result.HasRow) return null;

        return JsonSerializer.Serialize(Project(result.Value!, selected));
    }

    private static HashSet<string> SelectFields(string fields)
    {
        if (fields.Length is 0 or > 64) throw new ArgumentException("Invalid field list");
        var selected = new HashSet<string>(StringComparer.Ordinal);
        foreach (string field in fields.Split(','))
        {
            string? property = ProductBindingFields.Resolve(field);
            if (property is not (nameof(Product.PublicId) or nameof(Product.DisplayName)) ||
                !selected.Add(property))
                throw new ArgumentException("Unknown or duplicate public field");
        }

        return selected;
    }

    private static Dictionary<string, object> Project(Product product, HashSet<string> selected)
    {
        var response = new Dictionary<string, object>();
        if (selected.Contains(nameof(Product.PublicId))) response.Add("id", product.PublicId);
        if (selected.Contains(nameof(Product.DisplayName))) response.Add("name", product.DisplayName);
        return response;
    }

    private static IEnumerable<DataRow> Published(DataTable snapshot, Guid tenant, CancellationToken token)
    {
        foreach (DataRow row in snapshot.Rows)
        {
            token.ThrowIfCancellationRequested();
            if (row.Field<Guid>("Tenant") == tenant && row.Field<bool>("Published"))
                yield return row;
        }
    }

    private static void CheckPage(Guid tenant, int offset, int limit, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (tenant == Guid.Empty || offset is < 0 or > 10000 || limit is < 1 or > 50)
            throw new ArgumentException("Invalid catalog page");
    }

    private static IEnumerable<(Product Item, Guid CategoryId, string Category)> Listings(
        DataTable snapshot, Guid tenant, CancellationToken token)
    {
        var seen = new HashSet<Guid>();
        var categories = new Dictionary<Guid, string>();
        foreach (var row in Published(snapshot, tenant, token))
        {
            Guid id = row.Field<Guid>("PublicId");
            if (id == Guid.Empty || !seen.Add(id))
                throw new InvalidOperationException("Invalid catalog identity");
            string name = row.Field<string>("DisplayName") ??
                throw new InvalidOperationException("Missing product name");
            Guid categoryId = row.Field<Guid>("CategoryId");
            string? category = row.Field<string>("Category");
            if (categoryId == Guid.Empty || string.IsNullOrWhiteSpace(category) ||
                (categories.TryGetValue(categoryId, out var existing) && existing != category))
                throw new InvalidOperationException("Invalid category");
            categories[categoryId] = category;
            yield return (new Product { PublicId = id, DisplayName = name }, categoryId, category);
        }
    }

    internal static string Categories(DataTable snapshot, Guid tenant, int offset, int limit,
        CancellationToken token)
    {
        CheckPage(tenant, offset, limit, token);
        var page = Listings(snapshot, tenant, token)
            .GroupBy(x => x.CategoryId)
            .Select(group => new { id = group.Key, name = group.First().Category, count = group.Count() })
            .OrderBy(x => x.name, StringComparer.OrdinalIgnoreCase).ThenBy(x => x.id)
            .Skip(offset).Take(limit).ToArray();
        token.ThrowIfCancellationRequested();
        return JsonSerializer.Serialize(page);
    }

    internal static string Search(DataTable snapshot, Guid tenant, string term, string fields,
        int offset, int limit, CancellationToken token)
    {
        CheckPage(tenant, offset, limit, token);
        if (term.Length > 80 || string.IsNullOrWhiteSpace(term))
            throw new ArgumentException("Invalid catalog search");
        string query = term.Trim();
        return ProductPage(Listings(snapshot, tenant, token)
            .Where(x => x.Item.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Item), fields, offset, limit, token);
    }

    internal static string ByCategory(DataTable snapshot, Guid tenant, string category, string fields,
        int offset, int limit, CancellationToken token)
    {
        CheckPage(tenant, offset, limit, token);
        if (!Guid.TryParseExact(category, "D", out var key) || key == Guid.Empty)
            throw new ArgumentException("Invalid category");
        return ProductPage(Listings(snapshot, tenant, token)
            .Where(x => x.CategoryId == key).Select(x => x.Item), fields, offset, limit, token);
    }

    private static string ProductPage(IEnumerable<Product> matches, string fields, int offset,
        int limit, CancellationToken token)
    {
        var selected = SelectFields(fields);
        // The public ID breaks ties independently of insertion order and locale.
        var page = matches.OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.PublicId).Skip(offset).Take(limit)
            .Select(x => Project(x, selected)).ToArray();
        token.ThrowIfCancellationRequested();
        return JsonSerializer.Serialize(page);
    }
}
