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
