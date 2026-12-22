#!/bin/sh
# Compiles against signature stubs so no game files are needed. See README for building against your own KSP install.
set -e
cd "$(dirname "$0")"; mkdir -p obj
python3 tools/release/stamp.py      # version number from VERSION into the readme, .version file and DLL
# Compile against the .NET Framework 4.7.2 reference assemblies (tools/netref, MIT, from mono/reference-assemblies),
# which match what KSP runs on: a newer .NET call that KSP does not have fails here, not in the game.
NET="-nostdlib -r:tools/netref/mscorlib.dll -r:tools/netref/System.dll -r:tools/netref/System.Core.dll"
F="-target:library -nologo -warn:0 $NET"
mcs $F -out:obj/UnityEngine.CoreModule.dll Stubs/Core.cs
mcs $F -out:obj/UnityEngine.TextRenderingModule.dll Stubs/Text.cs
mcs $F -out:obj/UnityEngine.IMGUIModule.dll -r:obj/UnityEngine.CoreModule.dll -r:obj/UnityEngine.TextRenderingModule.dll Stubs/IMGUI.cs
mcs $F -out:obj/UnityEngine.InputLegacyModule.dll -r:obj/UnityEngine.CoreModule.dll Stubs/Input.cs
mcs $F -out:obj/UnityEngine.AudioModule.dll -r:obj/UnityEngine.CoreModule.dll Stubs/Audio.cs
mcs $F -out:obj/UnityEngine.PhysicsModule.dll -r:obj/UnityEngine.CoreModule.dll Stubs/Physics.cs
U="-r:obj/UnityEngine.AudioModule.dll -r:obj/UnityEngine.TextRenderingModule.dll -r:obj/UnityEngine.PhysicsModule.dll -r:obj/UnityEngine.CoreModule.dll -r:obj/UnityEngine.IMGUIModule.dll -r:obj/UnityEngine.InputLegacyModule.dll"
mcs $F -out:obj/Assembly-CSharp.dll $U Stubs/KSP.cs
mcs -target:library -nologo -optimize+ $NET -out:obj/Megastructures.dll $U -r:obj/Assembly-CSharp.dll Source/*.cs obj/Version.cs
cp obj/Megastructures.dll GameData/Megastructures/Plugins/
