using System;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Reflection;

static class Consumer {
    static void Check(bool condition) {
        if (!condition) throw new InvalidOperationException("Unexpected model semantics");
    }

    public static void Main() {
        var omitted = new Model { Label = null };
        var supplied = new Model { Label = "label", Timeout = 0, Region = null };
        Check(omitted.Label is null && omitted.Timeout == 30 && omitted.Region == "default");
        Check(supplied.Timeout == 0 && supplied.Region is null);
        var range = typeof(Model).GetProperty(nameof(Model.Timeout))!.GetCustomAttribute<RangeAttribute>()!;
        Check(range.IsValid(0) && range.IsValid(300) && !range.IsValid(-1) && !range.IsValid(301));
        Check(!typeof(Model).Assembly.GetReferencedAssemblies()
            .Any(a => a.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)));
        Console.WriteLine("Required nullable input, default, explicit null, zero and range checks passed.");
    }
}
