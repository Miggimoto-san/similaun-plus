#!/bin/sh
# Builds dist/Similaun-Plus-Setup.exe with the Mono compiler. On Windows use build-setup.ps1.
cd "$(dirname "$0")/.."
res=""; for f in src/*; do res="$res -resource:$f,src/$(basename $f)"; done
mcs -langversion:5 -sdk:4.5 -target:winexe -platform:x64 -optimize+ -codepage:utf8 -out:dist/Similaun-Plus-Setup.exe -win32icon:src/similaun.ico $res \
  -resource:LICENSE,LICENSE -resource:THIRD-PARTY.md,THIRD-PARTY.md \
  -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:System.IO.Compression.dll -r:System.IO.Compression.FileSystem.dll installer/Setup.cs
