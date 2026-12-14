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
        if (tenant == Guid.Empty || !Guid.TryParseExact(id, "D", out var key) || key == Guid.Empty ||
            fields.Length is 0 or > 64)
            throw new ArgumentException("Invalid catalog request");

        var selected = new HashSet<string>(StringComparer.Ordinal);
        foreach (string field in fields.Split(','))
        {
            string? property = ProductBindingFields.Resolve(field);
            if (property is not (nameof(Product.PublicId) or nameof(Product.DisplayName)) ||
                !selected.Add(property))
                throw new ArgumentException("Unknown or duplicate public field");
        }

        using var rows = snapshot.Clone();
        foreach (DataRow row in snapshot.Rows)
        {
            token.ThrowIfCancellationRequested();
            if (row.Field<Guid>("Tenant") == tenant && row.Field<Guid>("PublicId") == key &&
                row.Field<bool>("Published"))
                rows.ImportRow(row);
        }
        await using var reader = rows.CreateDataReader();
        var result = await Query.ReadOneAsync(reader, r => new Product
        {
            PublicId = r.GetGuid(r.GetOrdinal("PublicId")),
            DisplayName = r.GetString(r.GetOrdinal("DisplayName"))
        }, token);
        if (!result.HasRow) return null;

        var response = new Dictionary<string, object>();
        if (selected.Contains(nameof(Product.PublicId))) response.Add("id", result.Value!.PublicId);
        if (selected.Contains(nameof(Product.DisplayName))) response.Add("name", result.Value!.DisplayName);
        return JsonSerializer.Serialize(response);
    }
}
