using System.Data;

namespace GoodLooks;

internal static class Demo
{
    private const string Id = "01900000-0000-7000-8000-000000000001";
    private static readonly Guid Tenant = Guid.Parse("01900000-0000-7000-8000-000000000002");

    internal static async Task<int> RunAsync(string[] args)
    {
        using var table = new DataTable();
        table.Columns.Add("Tenant", typeof(Guid));
        table.Columns.Add("PublicId", typeof(Guid));
        table.Columns.Add("Published", typeof(bool));
        table.Columns.Add("DisplayName", typeof(string));
        table.Columns.Add("SupplierCost", typeof(decimal));
        table.Columns.Add("CategoryId", typeof(Guid));
        table.Columns.Add("Category", typeof(string));
        var shirts = Guid.Parse("01900000-0000-7000-8000-000000000011");
        var scarves = Guid.Parse("01900000-0000-7000-8000-000000000012");
        var hidden = Guid.Parse("01900000-0000-7000-8000-000000000013");
        table.Rows.Add(Tenant, Guid.Parse(Id), true, "Linen shirt", 12m, shirts, "Shirts");
        table.Rows.Add(Guid.NewGuid(), Guid.Parse(Id), true, "Other tenant", 20m, hidden, "Private");
        table.Rows.Add(Tenant, Guid.Parse(Id), false, "Draft", 9m, hidden, "Preview");
        const string second = "01900000-0000-7000-8000-000000000003";
        const string third = "01900000-0000-7000-8000-000000000004";
        table.Rows.Add(Tenant, Guid.Parse(third), true, "Linen scarf", 8m, scarves, "Scarves");
        table.Rows.Add(Tenant, Guid.Parse(second), true, "Linen scarf", 7m, scarves, "Scarves");
        Task<string?> Read(string fields, string id = Id, CancellationToken token = default) =>
            Catalog.DetailAsync(table, Tenant, id, fields, token);
        if (args.Length > 0)
        {
            try
            {
                if (args is ["categories", var start, var size])
                {
                    if (!int.TryParse(start, out int first) || !int.TryParse(size, out int count)) return 2;
                    Console.WriteLine(Catalog.Categories(table, Tenant, first, count, default));
                    return 0;
                }
                if (args is ["search" or "category", var term, var projection, var skip, var take])
                {
                    if (!int.TryParse(skip, out int offset) || !int.TryParse(take, out int limit)) return 2;
                    Console.WriteLine(args[0] == "search"
                        ? Catalog.Search(table, Tenant, term, projection, offset, limit, default)
                        : Catalog.ByCategory(table, Tenant, term, projection, offset, limit, default));
                    return 0;
                }
                if (args is not ["catalog", var id, var fields]) return 2;
                var json = await Read(fields, id);
                if (json == null) return 3;
                Console.WriteLine(json);
                return 0;
            }
            catch (ArgumentException) { return 2; }
        }

        if (await Read("NAME,PublicId") != "{\"id\":\"" + Id + "\",\"name\":\"Linen shirt\"}" ||
            await Read("DisplayName") != "{\"name\":\"Linen shirt\"}" ||
            await Read("id", Guid.NewGuid().ToString()) != null ||
            await Catalog.DetailAsync(table, Guid.NewGuid(), Id, "name", default) != null)
            throw new Exception("Unexpected catalog result");
        foreach (var field in new[] { "", "id,PublicId", "Tenant", "Published", "cost", "SupplierCost", "id,unknown" })
            await Reject<ArgumentException>(() => Read(field));
        await Reject<ArgumentException>(() => Read("name", "invalid"));
        await Reject<OperationCanceledException>(() => Read("name", token: new CancellationToken(true)));
        string Search(string term, string fields = "id", int offset = 0, int limit = 1,
                      CancellationToken token = default) =>
            Catalog.Search(table, Tenant, term, fields, offset, limit, token);
        if (Search(" LINen ") != "[{\"id\":\"" + second + "\"}]" ||
            Search("linen", "PublicId", 1) != "[{\"id\":\"" + third + "\"}]" ||
            Search("linen", "NAME", 2) != "[{\"name\":\"Linen shirt\"}]" ||
            Search("linen", "name", 3) != "[]" || Search("Draft") != "[]" ||
            Search("Other tenant") != "[]" || Search("*") != "[]" ||
            Catalog.Search(table, Guid.NewGuid(), "linen", "id", 0, 50, default) != "[]")
            throw new Exception("Unexpected search result");
        foreach (var invalid in new[] { "SupplierCost", "cost", "Tenant", "id,PublicId", "unknown" })
            await Reject<ArgumentException>(() => Task.FromResult<string?>(Search("linen", invalid)));
        foreach (var (skip, take) in new[] { (-1, 1), (10001, 1), (0, 0), (0, 51) })
            await Reject<ArgumentException>(() => Task.FromResult<string?>(Search("linen", "id", skip, take)));
        foreach (var invalid in new[] { " ", new string('x', 81) })
            await Reject<ArgumentException>(() => Task.FromResult<string?>(Search(invalid)));
        await Reject<OperationCanceledException>(() => Task.FromResult<string?>(
            Search("linen", token: new CancellationToken(true))));
        string Browse(Guid category, string fields = "id") =>
            Catalog.ByCategory(table, Tenant, category.ToString(), fields, 0, 1, default);
        if (Browse(scarves) != Search("scarf") || Browse(hidden) != "[]" ||
            Catalog.Categories(table, Guid.NewGuid(), 0, 10, default) != "[]")
            throw new Exception("Incorrect category scope");
        await Reject<ArgumentException>(() => Task.FromResult<string?>(Browse(Guid.Empty)));
        await Reject<ArgumentException>(() => Task.FromResult<string?>(Browse(shirts, "cost")));
        await Reject<OperationCanceledException>(() => Task.FromResult<string?>(
            Catalog.Categories(table, Tenant, 0, 1, new CancellationToken(true))));
        var conflict = table.Rows.Add(Tenant, Guid.NewGuid(), true, "Scarf", 5m, scarves, "Other");
        await Reject<InvalidOperationException>(() => Task.FromResult<string?>(
            Catalog.Categories(table, Tenant, 0, 1, default)));
        table.Rows.Remove(conflict);
        var duplicate = table.Rows.Add(Tenant, Guid.Parse(Id), true, "Duplicate", 11m, shirts, "Shirts");
        await Reject<InvalidOperationException>(() => Task.FromResult<string?>(Search("linen")));
        Console.WriteLine("Good Looks catalog search passed");
        await Reject<InvalidOperationException>(() => Read("id"));
        await Reject<InvalidOperationException>(() => Task.FromResult<string?>(Browse(shirts)));
        table.Rows.Remove(duplicate);
        Console.WriteLine("Good Looks catalog categories passed");
        table.Rows.RemoveAt(0);
        if (await Read("name") != null) throw new Exception("Private product disclosed");
        Console.WriteLine("Good Looks catalog projection passed");
        return 0;
    }

    private static async Task Reject<T>(Func<Task<string?>> action) where T : Exception
    {
        try { await action(); }
        catch (T) { return; }
        throw new Exception("Expected " + typeof(T).Name);
    }
}
