#!/bin/sh
# Exports every Sculta model script in this folder to src/Hollowfall.Core/Models/Meshes, where the meshes are embedded in Core.
# Run it after editing a .sculta script and commit the script and its mesh together. The Sculta version is pinned.
set -eu
here=$(cd "$(dirname "$0")" && pwd)
out="$here/../../src/Hollowfall.Core/Models/Meshes"
mkdir -p "$out"
for script in "$here"/*.sculta; do
  id=$(basename "$script" .sculta)
  npx -y -p sculta-3d@0.4.6 sculta eval --strict --scene --out "$out/$id.obj" "$script"
done
