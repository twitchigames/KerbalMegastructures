#!/bin/sh
# Makes obj/KerbalMegastructures-VERSION.zip for a release. The source is on GitHub.
set -e
cd "$(dirname "$0")"; V=KerbalMegastructures-${1:-$(cat VERSION)}
[ "${1:-$(cat VERSION)}" = "$(cat VERSION)" ] || { echo "VERSION says $(cat VERSION). Change it and rebuild first."; exit 1; }
./build.sh >/dev/null
rm -rf "obj/$V" "obj/$V.zip"; mkdir -p "obj/$V/docs"; cp -r GameData README.md "obj/$V/"; cp docs/hall.png "obj/$V/docs/"
cd obj; zip -qr "$V.zip" "$V"; echo "obj/$V.zip"
