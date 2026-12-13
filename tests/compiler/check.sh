#!/usr/bin/env bash
set -euo pipefail
source_dir=$(cd "$(dirname "$0")" && pwd)
archive=$(realpath "${1:?Linux x64 SDK archive required}")
work=$(mktemp -d)
trap 'rm -rf -- "$work"' EXIT
cd "$work"
mkdir sdk first second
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
# Exercise both formats against an empty source before the independent probes.
(
  cd "$source_dir/../.."
  printf '<configuration><packageSources><clear/></packageSources></configuration>' > "$work/offline.config"
  for solution in Azesp.CodeGen.sln Azesp.CodeGen.slnx; do
    dotnet restore "$solution" -m:1 --configfile "$work/offline.config"
    for configuration in Debug Release; do
      dotnet build "$solution" -m:1 -c "$configuration" --no-incremental --no-restore
      dotnet test "$solution" -m:1 -c "$configuration" --no-build --no-restore | tee "$work/assertions.log"
      grep -Fq 'Passed Azesp.CodeGen.Tests assertions' "$work/assertions.log"
    done
  done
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
