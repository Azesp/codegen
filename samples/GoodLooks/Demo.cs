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
        table.Rows.Add(Tenant, Guid.Parse(Id), true, "Linen shirt", 12m);
        table.Rows.Add(Guid.NewGuid(), Guid.Parse(Id), true, "Other tenant", 20m);
        table.Rows.Add(Tenant, Guid.Parse(Id), false, "Draft", 9m);
        Task<string?> Read(string fields, string id = Id, CancellationToken token = default) =>
            Catalog.DetailAsync(table, Tenant, id, fields, token);
        if (args.Length > 0)
        {
            if (args is not ["catalog", var id, var fields]) return 2;
            try
            {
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
        table.Rows.Add(Tenant, Guid.Parse(Id), true, "Duplicate", 11m);
        await Reject<InvalidOperationException>(() => Read("id"));
        table.Rows.RemoveAt(3);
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
