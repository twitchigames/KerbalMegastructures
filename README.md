# Megastructures 0.1.0 for Kerbal Space Program 1.12

Mass drivers, space elevators and orbital rings, unlocked through six career contracts.

**This is an untested first build.** It was compiled and checked without a copy of the game. Back up your save, or start a new one, before trying it.

## Install
Copy `GameData/Megastructures` into the `GameData` folder of your KSP install. No other mods needed.
Open the window with the toolbar button (blue planet, gold ring) or **Alt+M**.

## Career
Contracts appear in Mission Control one at a time, starting once you have orbited Kerbin.

| # | Do this | Unlocks |
|---|---|---|
| 1 | Land a ship with 2,000 stored charge on Mun or Minmus; reach 800 m/s below 12 km at Kerbin | Mass driver |
| 2 | Fire 5 t or more from a mass driver | |
| 3 | Put 10 t in stationary orbit; fire 10 t from a mass driver on another world | Tether anchor, counterweight |
| 4 | Build an elevator, ride it up, ride it down | |
| 5 | Lift 100 t in total by elevator; put 30 t in low circular equatorial orbit | Ring segment |
| 6 | Complete a ring, lift a ship to it, sling a ship off it at 500 m/s or more | |

Science and sandbox saves have no contracts, so all four parts are available from the start.

## Mass driver
1. Get a driver onto the ground and charged. It stores 40,000 EC; extra batteries on the same ship count.
2. Park another ship within 1 km and switch to it.
3. Set speed, heading, elevation and acceleration. The window shows the charge needed and how high you will coast.
4. Press FIRE. Release launch clamps first.

A 10 t ship at 500 m/s takes 12,500 EC. Cost rises with the square of speed. In an atmosphere, drag and heat are real, so go steep.

## Space elevator
1. Put a counterweight in stationary orbit: 2,863 km up at Kerbin, circular, equatorial.
2. Land an anchor within 2° of the equator (the KSC is fine).
3. On the anchor, press **Link tether**. The counterweight is moved directly overhead.
4. Park within 2.5 km of the base to ride up. Choose where to let go:
   - at the top, you arrive 300 m from the counterweight, in stationary orbit
   - lower down, you drop into an elliptical orbit. At Kerbin about 1,980 km is the lowest that misses the air
   - well above the top, you are flung out of Kerbin's gravity
5. Ride down from near the top. The cable lowers you gently, with no engines or parachutes.

It works only where stationary orbit is inside the world's gravity well. Mun turns too slowly. Minmus works.

## Orbital ring
1. Put a ring segment in a circular, equatorial, eastward orbit above the air. The first one sets the altitude.
2. Bring five more to within 5 km of that altitude and weld each one.
3. When it closes, any ship within 3° of the equator, at any longitude, can ride up.
4. From the ring you can sling up to 5,000 m/s prograde, or ride down to any longitude on the equator.

## Known limits
- Elevator and ring trips are instant; you do not watch the climb.
- Finished structures are permanent and cannot be hit or destroyed. They are drawn, not solid.
- Removing the mod removes any ship that uses its parts.

## If something breaks
Look in `KSP.log` for `[Megastructures]` or `Exception`, and send those lines.

## Building it yourself
`./build.sh` compiles against signature stubs with Mono, no game files needed. To compile against your own copy, reference `Assembly-CSharp.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.IMGUIModule.dll` and `UnityEngine.InputLegacyModule.dll` from `KSP_x64_Data/Managed` with everything in `Source`.
`Tests` holds the mock game and the test run.

## Licence and credits
GPL-3.0. The vessel repositioning sequence follows the method used by HyperEdit (Ezriilc and contributors). Game API signatures were checked against Contract Configurator (jrossignol). Models were written with taniwha's io_object_mu.
