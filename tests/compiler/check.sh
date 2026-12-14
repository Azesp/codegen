#!/usr/bin/env bash
set -euo pipefail
source_dir=$(cd "$(dirname "$0")" && pwd)
archive=$(realpath "${1:?Linux x64 SDK archive required}")
attrs=$(realpath "${2:-$source_dir/../../../attributes/src/Azesp.Attributes}")
data=$(realpath "${3:-$source_dir/../../../data-access/src/Azesp.DataAccess}")
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
cd "$work"
mkdir sdk first second catalog
cp "$data"/{Query.cs,SingleResult.cs} catalog/
sha256sum -c <<'CATALOG'
dccef64c6076ec0aa0e37f7048656e74a2ff5de687e42d80937028456cd234ae  catalog/Query.cs
24ec66be52080a725905b4cb2bc1073e83539ce8b70ffa19ae78fcbc7a00f3ff  catalog/SingleResult.cs
CATALOG
cp "$archive" sdk.tar.gz
echo '04194d97c08e371b9a91fa0617ad23dc6b228d3f7c776201c01af1433d569f95f3f30c88c6617c3bbc70f54eb8b4c4333a8b02bdb3ec80fb684dce54e2a37da5  sdk.tar.gz' | sha512sum -c
env -i PATH=/usr/bin:/bin tar -xzf sdk.tar.gz -C sdk
sha256sum -c <<'HASHES'
cfc21f5e8bd655ae997eec916138b707b1d290b83272c02a95c9f821b8c87310  sdk/LICENSE.txt
a23b002c46aefb09cc66525318ccb6db0023f1cee96c35918a13bdb0242b6896  sdk/ThirdPartyNotices.txt
HASHES
sdk="$work/sdk"
compiler="$sdk/sdk/10.0.405/Roslyn/bincore"
dotnet() {
  env -i HOME="$work" PATH=/usr/bin:/bin DOTNET_ROOT="$sdk" DOTNET_CLI_HOME="$work" \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_UI_LANGUAGE=en-US \
    DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=1 "$sdk/dotnet" "$@"
}
env -i HOME="$work" PATH=/usr/bin:/bin DOTNET_ROOT="$sdk" DOTNET_CLI_HOME="$work" \
  DOTNET_CLI_TELEMETRY_OPTOUT=1 bash "$source_dir/pack-attributes.sh" "$attrs" "$work/feed"
# The only source is the verified local Attributes package.
(
  cd "$source_dir/../.."
  printf '<configuration><packageSources><clear/><add key="local" value="%s/feed"/></packageSources></configuration>' "$work" > "$work/offline.config"
  for solution in Azesp.CodeGen.sln Azesp.CodeGen.slnx; do
    dotnet restore "$solution" -m:1 --configfile "$work/offline.config"
    for configuration in Debug Release; do
      dotnet build "$solution" -p:CatalogSources="$work/catalog" -m:1 -c "$configuration" --no-incremental --no-restore
      dotnet test "$solution" -p:CatalogSources="$work/catalog" -m:1 -c "$configuration" --no-build --no-restore | tee "$work/assertions.log"
      grep -Fq 'Good Looks catalog projection passed' "$work/assertions.log"
      grep -Fq 'Good Looks catalog categories passed' "$work/assertions.log"
      grep -Fq 'Good Looks catalog search passed' "$work/assertions.log"
      grep -Fq 'Passed Azesp.CodeGen.Tests assertions' "$work/assertions.log"
      grep -Fq 'Passed Azesp.CodeGen.Smoke assertions' "$work/assertions.log"
    done
  done
  env -i PATH=/usr/bin:/bin HOME="$work" DOTNET_ROOT="$sdk" DOTNET_CLI_TELEMETRY_OPTOUT=1 \
    python3 -I -B "$source_dir/check-search.py" "$sdk/dotnet" \
    tests/Azesp.CodeGen.Smoke/bin/Release/net10.0/Azesp.CodeGen.Smoke.dll
)
refs=()
for dll in "$sdk"/packs/Microsoft.NETCore.App.Ref/10.0.16/ref/net10.0/*.dll; do
  refs+=("-reference:$dll")
done
compile() {
  dotnet "$compiler/csc.dll" -nologo -noconfig -nostdlib+ -nullable:enable -warnaserror+ \
    -deterministic+ -debug:embedded "-pathmap:$PWD=/_/fixture" "${refs[@]}" "$@"
}
for dir in first second; do
  (
    cd "$dir"
    cp "$source_dir/Model.cs" .
    compile -target:library -out:Model.dll Model.cs
  )
done
cmp first/Model.dll second/Model.dll
sha256sum first/Model.dll second/Model.dll
cd first
cp "$source_dir/Consumer.cs" "$source_dir/Invalid.cs" .
compile -target:exe -out:Consumer.dll -reference:Model.dll Consumer.cs
cp "$compiler/csc.runtimeconfig.json" Consumer.runtimeconfig.json
dotnet Consumer.dll
if compile -target:library -out:Invalid.dll -reference:Model.dll Invalid.cs > errors; then
  echo "Invalid consumer compiled" >&2
  exit 1
else
  test "$?" = 1
fi
cat errors
test ! -e Invalid.dll
test "$(wc -l < errors)" -eq 4
grep -q 'Invalid.cs(2,.*error CS9035:' errors
grep -q 'Invalid.cs(3,.*error CS0029:' errors
grep -q 'Invalid.cs(4,.*error CS8625:' errors
grep -q 'Invalid.cs(5,.*error CS8852:' errors

# Exercise real compiler diagnostics and output against the same local package.
analyzer="$source_dir/../../src/Azesp.CodeGen/bin/Release/net10.0/Azesp.CodeGen.dll"
attrs_dll="$source_dir/../Azesp.CodeGen.Smoke/bin/Release/net10.0/Azesp.Attributes.dll"
bindings() {
  compile -target:library -analyzer:"$analyzer" -reference:"$attrs_dll" "$@"
}
cat > Alias.cs <<'CS'
using Azesp.Attributes;
namespace @event.@class;
public class Row {
    [BindingAlias("product")] public string Name => "";
    [Sensitive, BindingAlias("secret")] public string Token => "";
}
CS
for dir in alpha beta; do
  mkdir -p "$dir/generated"
  cp Alias.cs "$dir/"
  (cd "$dir" && bindings -generatedfilesout:generated -out:Alias.dll Alias.cs)
done
diff -r alpha beta
grep -rF --include='*.cs' '"product"' alpha/generated
if grep -rE --include='*.cs' 'secret|Token' alpha/generated; then exit 1; fi
for id in AZB001 AZB002 AZB003; do
  if [[ "$id" == AZB001 ]]; then
    sed 's/"product"/" "/' Alias.cs > Bad.cs
  elif [[ "$id" == AZB003 ]]; then
    cp Alias.cs Bad.cs
    echo "internal static class RowBindingFields {}" >> Bad.cs
  else
    sed 's/"product"/"SECRET"/' Alias.cs > Bad.cs
  fi
  if bindings -out:Bad.dll Bad.cs > errors; then exit 1; fi
  grep -F "error $id:" errors
  test ! -e Bad.dll
done

# C# requires a more restrictive accessor. Also check valid non-public shapes.
for declaration in 'internal string Name => "";' 'public string Name { private get; set; } = "";' 'internal string Name { public get; set; } = "";'; do
  sed "s/public string Name => \"\";/$declaration/" Alias.cs > Visibility.cs
  if bindings -out:Visibility.dll Visibility.cs > errors; then exit 1; fi
  grep -F 'error AZB001:' errors
  if [[ "$declaration" == *"public get"* ]]; then grep -F 'error CS0273:' errors; fi
  test ! -e Visibility.dll
done
