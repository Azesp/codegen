# Azesp codegen
Reusable compile-time binding, validation, generators and analyzers.

## Alias-aware catalog bindings

On .NET SDK 10.0.405, build a local, hash-checked NuGet package from the
existing Azesp/attributes revision ba8ab710effdc04fc0cab915a3e42ebfacf97812.
Set DOTNET_ROOT to the SDK installation root. No package publication is needed.

```bash
feed=$(mktemp -d)
bash tests/compiler/pack-attributes.sh ../attributes/src/Azesp.Attributes "$feed"
dotnet restore Azesp.CodeGen.sln --source "$feed"
dotnet build Azesp.CodeGen.sln -c Release --no-restore
dotnet test Azesp.CodeGen.sln -c Release --no-build --no-restore
```

See tests/Azesp.CodeGen.Smoke for the analyzer-only project reference and
exact Azesp.Attributes 0.1.0-local package. For a top-level non-generic
class Product, annotate public readable instance properties with BindingAlias.
ProductBindingFields.Resolve maps declared names and aliases to canonical
property names using ordinal case-insensitive matching. Unknown, unannotated
and Sensitive properties return null. This helper does not sanitize other
serialization or logging paths. Inherited properties are not discovered.

AZB001 rejects unsupported shapes and blank aliases. AZB002 rejects ambiguity
between annotated properties, including aliases of hidden fields. The compiler
fixtures compare generated files and embedded-debug DLLs in two directories.
The SDK supplies Roslyn at build time. No IDE compatibility, general analyzer
package support or release is claimed.

Binding is opt-in per property. A public getter on an unannotated property
does not opt it in. A public property with a private setter is eligible when
annotated. Non-public properties and non-public getters are rejected even
when annotated. AZB003 reports a conflicting generated type name.

## Good Looks catalog detail sample

Run the existing compiler suite with the SDK archive and sibling checkouts
of Attributes (revision above) and Data Access at
`735699577ac3cc34c5230dafde912741b7cdac70`. The script verifies the two
reader source files by SHA-256 before compiling them into the non-packable
smoke consumer. The normal generator build has no Data Access dependency.

```bash
bash tests/compiler/check.sh /path/to/sdk.tar.gz ../attributes/src/Azesp.Attributes ../data-access/src/Azesp.DataAccess
dotnet tests/Azesp.CodeGen.Smoke/bin/Release/net10.0/Azesp.CodeGen.Smoke.dll catalog 01900000-0000-7000-8000-000000000001 id,name
```

Expected output is `{"id":"01900000-0000-7000-8000-000000000001","name":"Linen shirt"}`.
Select just `name` for a smaller response. Unknown, sensitive or repeated
fields and invalid IDs return exit 2. Missing or unpublished products return
3. Duplicate published records fail the reader's cardinality check.
The trusted tenant and synthetic snapshot are fixed by the demo. A deployed
service must supply authorized tenant context and an accepted data source.
No authentication, database, API deployment or redistribution is included.

### Search the same catalog

After the compiler suite above, run the test executable locally.

```bash
dotnet tests/Azesp.CodeGen.Smoke/bin/Release/net10.0/Azesp.CodeGen.Smoke.dll search linen id,name 0 2
```

The arguments are a literal name substring, comma-separated public fields,
zero-based offset (0–10000) and page size (1–50). These bounds are fixture
choices. Search trims the term, rejects blank or over-80-character inputs,
and uses ordinal case-insensitive matching. It searches only published
products in the fixed tenant and rejects duplicate public IDs before paging.
Results sort by display name then public ID. The first two linen results
are scarves with IDs ending in 3 and 4. Offset 2 returns the shirt.
An empty page returns `[]`. Invalid requests exit 2 without product data.

Only the existing isolated test fixture uses the [owner-authorized
inputs](https://github.com/Azesp/codegen/pull/17#issuecomment-7686856164).
The two pinned files and their digests are unchanged. Search operates on a
synthetic in-memory snapshot. Do not publish the consumer or infer a
production query plan, API contract or provider clearance from this test.

### Browse categories

Use the same non-packable test fixture after running the compiler suite.

```bash
catalog=tests/Azesp.CodeGen.Smoke/bin/Release/net10.0/Azesp.CodeGen.Smoke.dll
dotnet "$catalog" categories 0 10
dotnet "$catalog" category 01900000-0000-7000-8000-000000000012 id,name 0 2
```

The first command lists **Scarves** (2) and **Shirts** (1). Each entry
contains its public ID, name and published product count for the fixed tenant.
The second command selects the two scarves by category ID. Both commands use
the same offset and page-size bounds as search. Equal names sort by public
ID, and the product list accepts the same generated public field aliases.

Unknown categories and categories with no visible products return an empty
array. A malformed or empty GUID, a private field or an invalid page exits
with code 2. Conflicting names for one visible category ID and duplicate
product IDs fail validation before paging. This flat, synthetic example
does not establish a deployed API schema or support nested categories.
