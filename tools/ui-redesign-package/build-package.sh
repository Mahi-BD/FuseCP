#!/usr/bin/env bash
# Builds the FuseCP Portal UI redesign update package (zip) from this branch.
#
#   tools/ui-redesign-package/build-package.sh [version]     (default: 2.0.0-ui.1)
#
# Contents: every WebPortal file this branch changes against `main` (markup,
# themes, scripts, images), the compiled FuseCP.Portal.Modules.dll (build it
# first: dotnet build FuseCP.Portal.Modules.csproj -c Release), the new e-mail
# templates SQL and the install / uninstall scripts.
set -euo pipefail
VER="${1:-2.0.0-ui.1}"
ROOT="$(git rev-parse --show-toplevel)"
WP="FuseCP/Sources/FuseCP.WebPortal"
HERE="$ROOT/tools/ui-redesign-package"
NAME="FuseCP-Portal-UI-Redesign-$VER"
OUT="$ROOT/artifacts/ui-redesign"
STAGE="$(mktemp -d)/$NAME"

mkdir -p "$STAGE/files" "$STAGE/mail-templates" "$OUT"

# portal files changed on this branch (no sources, no LESS, never Web.config)
git -C "$ROOT" diff --name-only --diff-filter=AMR main...HEAD -- "$WP" \
  | grep -v -E '\.(cs|csproj|less)$|/Web\.config$|/obj/' \
  | while read -r f; do
      rel="${f#$WP/}"
      mkdir -p "$STAGE/files/$(dirname "$rel")"
      cp "$ROOT/$f" "$STAGE/files/$rel"
    done

DLL="$ROOT/$WP/bin_dotnet/FuseCP.Portal.Modules.dll"
[ -f "$DLL" ] || { echo "missing $DLL - build the modules project first"; exit 1; }
mkdir -p "$STAGE/files/bin_dotnet"
cp "$DLL" "$STAGE/files/bin_dotnet/"
[ -f "${DLL%.dll}.pdb" ] && cp "${DLL%.dll}.pdb" "$STAGE/files/bin_dotnet/" || true

cp "$ROOT/FuseCP/Sources/Tools/MailTemplates/Modern/apply-modern-mail-templates.sql" "$STAGE/mail-templates/"
cp "$HERE/Install-UIRedesign.ps1" "$HERE/Uninstall-UIRedesign.ps1" "$HERE/README.txt" "$STAGE/"

# Windows line endings for the scripts / readme
for f in "$STAGE"/*.ps1 "$STAGE"/README.txt; do sed -i 's/\r\?$/\r/' "$f"; done

( cd "$STAGE" && find files -type f | sort | while read -r f; do sha256sum "$f"; done > SHA256SUMS.txt )
echo "commit $(git -C "$ROOT" rev-parse --short HEAD)  built $(date -u +%Y-%m-%dT%H:%MZ)" > "$STAGE/VERSION.txt"
echo "$VER" >> "$STAGE/VERSION.txt"

rm -f "$OUT/$NAME.zip"
( cd "$(dirname "$STAGE")" && zip -qr "$OUT/$NAME.zip" "$NAME" )
( cd "$OUT" && sha256sum "$NAME.zip" > "$NAME.zip.sha256" )
echo "files: $(find "$STAGE/files" -type f | wc -l)"
ls -la "$OUT/$NAME.zip"
cat "$OUT/$NAME.zip.sha256"
