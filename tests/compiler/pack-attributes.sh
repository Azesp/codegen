#!/usr/bin/env bash
# Pack only the two verified inputs, outside either source tree.
set -euo pipefail
source_path=$(realpath "$1")
feed=$(realpath -m "$2")
mkdir -p "$feed"
temp=$(mktemp -d)
trap 'rm -rf -- "$temp"' EXIT
cd "$temp"
cp "$source_path"/{Azesp.Attributes.csproj,Attributes.cs} .
sha256sum -c <<'HASHES'
da1b5dcc83c8e51d21960894e4cbfaf0f99d839bb885c0e552e9d53538f9ba0a  Attributes.cs
1afd4c1d758fb7947f8ca75445972833f02c5cd81c9b9f613f7ff73625237c0d  Azesp.Attributes.csproj
HASHES
mkdir empty
"$DOTNET_ROOT/dotnet" restore --source "$temp/empty"
"$DOTNET_ROOT/dotnet" pack --no-restore -c Release -o "$feed"
