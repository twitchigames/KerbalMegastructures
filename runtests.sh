#!/bin/sh
# Builds the mod against the mock game and plays through it.
cd "$(dirname "$0")"; mkdir -p obj/t
sed 's/^        void Toggle() {/        void DrawTest() { Flight(FlightGlobals.ActiveVessel); }\n&/' Source/Ui.cs > obj/t/Ui.cs
sed 's/^        void Work()/        void Work2() { Work(); }\n&/' Source/SurveyDesk.cs > obj/t/SurveyDesk.cs
python3 tools/release/stamp.py
mcs -nologo -warn:0 -out:obj/t/t.exe Tests/Mock.cs Tests/Tests.cs $(ls Source/*.cs | grep -v "/Ui.cs\|SurveyDesk") obj/t/*.cs obj/Version.cs && mono obj/t/t.exe
