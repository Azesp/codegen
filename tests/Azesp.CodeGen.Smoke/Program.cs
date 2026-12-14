using Azesp.Attributes;
using Catalog;
using System.Reflection;

if (MixedBindingFields.Resolve("caption") != nameof(Mixed.Label) ||
    MixedBindingFields.Resolve("LABEL") != nameof(Mixed.Label) ||
    MixedBindingFields.Resolve("description") != null ||
    MixedBindingFields.Resolve("internalCode") != null)
    throw new Exception("Only public alias-annotated properties should be discoverable");

foreach (var alias in new[] { "PublicId", "ID", "sku", "item\"key" })
    if (ProductBindingFields.Resolve(alias) != nameof(Product.PublicId))
        throw new Exception("Missing alias");
foreach (var rejected in new string?[] { null, "unknown", "token", "Credential", "InternalId" })
    if (ProductBindingFields.Resolve(rejected) != null)
        throw new Exception("Unexpected field exposure");
if (Assembly.GetExecutingAssembly().GetReferencedAssemblies()
    .Any(x => x.Name == "Azesp.CodeGen" || x.Name!.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal)))
    throw new Exception("Compiler dependency leaked into the consumer");

#if GOODLOOKS
return await GoodLooks.Demo.RunAsync(args);
#endif

namespace Catalog
{
    internal sealed class Mixed
    {
        [BindingAlias("caption")]
        public string Label { get; private set; } = "";
        public string Description { get; init; } = "";
        internal int InternalCode { get; init; }
    }

    internal sealed class Product
    {
        [BindingAlias("id"), BindingAlias("sku"), BindingAlias("item\"key")]
        public Guid PublicId { get; init; }
        [Sensitive, BindingAlias("token")]
        public string? Credential { get; init; }
        public long InternalId { get; init; }
    }
}
