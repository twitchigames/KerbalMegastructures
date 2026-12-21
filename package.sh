#!/bin/sh
# Makes obj/KerbalMegastructures-VERSION.zip for a release. The source is on GitHub.
set -e
cd "$(dirname "$0")"; V=KerbalMegastructures-${1:?version, e.g. 0.2.0}
rm -rf "obj/$V" "obj/$V.zip"; mkdir -p "obj/$V/docs"; cp -r GameData README.md "obj/$V/"; cp docs/station.png "obj/$V/docs/"
cd obj; zip -qr "$V.zip" "$V"; echo "obj/$V.zip"
