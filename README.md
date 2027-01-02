# Kerbal Megastructures

For Kerbal Space Program 1.12. Current version: 0.6.5

![The Mun launch station and its rail](docs/hall.png)

A space tower beside the Space Center, mass drivers on the Mun and other airless worlds, then space elevators and orbital rings, all unlocked through career contracts.

**Alpha.** The Mun survey, station and rail have been flown in the real game in sandbox. The career contracts, the space tower (new in 0.4), stations on other worlds, the space elevator (rebuilt in 0.3) and the orbital ring have not, so back up your save first. Saves are not kept compatible between alpha versions: start a new save after updating.

## Install
Download a zip from the [Releases page](https://github.com/twitchigames/KerbalMegastructures/releases), or press **Code > Download ZIP** here. Either one has the ready-to-play mod inside. Delete the old `GameData/Megastructures` folder, then copy in the new one. No other mods needed.
The mod comes with a Kerbal Megastructures flag, which you can pick in the flag selector like any other.

Open the window with the toolbar button or **Alt+M**. In the VAB and SPH it lists what each job needs and checks your ship against it as you build.

## Career
Contracts come in lines, each with one contract out at a time, and the lines run side by side. The tower line starts with the game: first a prospecting contract (take the survey scanner to orbit and map the ground around the Space Center, which finds the alloy deposits), then the tower contracts. The Mun line (4 to 13: the station, the skyhook, then the elevator) starts once you have come home from Mun orbit or a landing, whether or not the tower is done. The ring line (14 and 15) starts once the elevator is done. The Minmus line (M1 to M3: the magnet works) starts once you have come home from Minmus orbit or a landing, and waits for nothing else. The launch loop line (L1 to L3) starts once the magnet works is crewed.

| # | Do this | Unlocks |
|---|---|---|
| 1 | Choose a space tower site near the Space Center | Station parts canisters |
| 2 | Deliver station parts to the tower: foot, power plant, then the tower itself, until its top deck reaches 20 km | |
| 3 | Ride the lift to the top and launch from the pad into orbit | |
| 4 | Map half the Mun from orbit, scan three crater walls up close, and choose a site | Survey scanner (on accepting) |
| 5 | Deliver 20 t of station parts: core, power plant and rail, as one contract with three goals | |
| 6 | Fly two station workers to the station and fire a ship | Portable mass driver |
| 7 | Plan a skyhook over your tower; unload 20 t of station parts in its slot: core, power plant and reel | Cable cask |
| 8 | Unload 10 t of Munar cable at the hub; lower the tip and spin it up | |
| 9 | Wait on the tower pad, let the tip catch the ship, then let go | |
| 10 | Put 10 t in stationary orbit; fire 10 t off another world; choose an elevator base | Counterweight |
| 11 | Deliver 20 t of station parts to the base: anchor, climber garage and power plant | |
| 12 | Wind 10 t of Munar cable, fired from the Mun, onto a counterweight; fly it into the slot over the base and lower the cable | |
| 13 | Fly two climber operators to the base, then ride up and back down | |
| 14 | Lift 100 t in total by elevator; put 30 t in low circular equatorial orbit | Ring segment |
| 15 | Complete a ring, lift a ship to it, sling a ship off it at 500 m/s or more | |
| M1 | Map half of Minmus from orbit, scan three lines up close, and choose a site | Survey scanner (on accepting) |
| M2 | Deliver 20 t of station parts to the Minmus site: core, power plant and rail | Magnet cask |
| M3 | Fly two station workers to the works, then load its first magnets into a magnet cask | |
| L1 | Choose a launch loop line on the equator, its west station within 100 km of the Space Center | |
| L2 | Deliver 40 t of station parts to the west station (station and power plant) and 20 t to the east station | |
| L3 | Fill the rotor with 120 t of Minmus magnets and spin it up until the track stands above the air | |
| L4 | Ride a ship off the loop into orbit | |

**Boosting the skyhook:** each catch lowers its hub. Once it has sunk 5 km, Mission Control offers a contract to raise it with propellant, as often as it sinks.

**Side contract:** after contract 3, the launch rail is offered as an upgrade alongside the main line. Nothing waits for it. Deliver 20 t of station parts to the tower for the launch rail, then throw a ship off it and reach orbit.

**Side contract:** once a ship has ridden the skyhook and the tower has its launch rail, a rail skyhook is offered: build a second hook, then catch a ship thrown up off the rail.

Science and sandbox saves have all parts from the start.

## The window
One section per world: Kerbin first, then the other planets outward, each moon inside its planet. Click a world's name or a box's heading to fold it; folds are kept in the save. A world shows once a ship has been there, or something is planned or built there. Inside a world: a Next line saying what to do, a box for each structure or plan, Start something here (sandbox and science, or Plan another in career once the first is built), and a Built line. In flight, a far structure or site has **Target the site**, which steers the navball to it through the game's waypoint navigation.

## Space tower
A lattice tower with a lift up the middle and a launch pad on top, 20 km above sea level. Launching from there skips the thickest air: the pressure on the pad is a few percent of sea level. The first stands on one of the three alloy deposits near the Space Center; after that, build as many as you like, on any world with ground, 5 km or more apart. With several on Kerbin, pick which one ships launch from in the VAB.

![The top of the space tower, and its foot](docs/tower.png)

1. **Choose a site.** The window lists three places within 150 km of the Space Center: the best trade between height and distance, the highest, and the nearest. The higher the ground, the less tower there is to build. You can also put it wherever your ship is landed.
2. **Build it.** Bring station parts in canisters and land inside the circle: 8 t for the foot, 4 t for the power plant, then 2.5 t for every kilometre of tower. The tower rises with every load, so you can watch it grow. Planes, rovers and suborbital hops all work.
3. **Ride up.** Land beside the tower and press **Load onto the lift**, then **Go up**. The lift climbs at up to 250 m/s, and time warp is fine. At the top the pad's clamps hold your ship until its engines make more thrust than it weighs, then let go, like stock launch clamps: just stage. You can also release the clamps by hand, or ride back down.

4. **Launch from the VAB.** Press **Launch from the tower** in the tower's box in the Megastructures window in the VAB, then launch as usual. With more than one open tower on Kerbin, press **Launch from this tower** in the box of the one you want; the pick is kept in the save. With Making History the tower is a real launch site, also in the editor's launch site list, and the ship appears at its foot. Without it, the ship rolls out on the pad and is carried to the tower. Either way it ends up on the lift deck, ready: press **Go up**.

5. **The launch rail (upgrade).** A rail straight up the tower's east face that swings out to the east near the top, and leaves the top climbing at 60°. In career it comes with its own side contract; outside career, unload station parts at a finished tower, or use the shortcut. Land beside the tower and press **Load onto the launch rail**: the ship goes onto the sled at the foot of the rail, nose up, its back to the rail. Pick a throw speed of up to 1,200 m/s and press **THROW**. The sled carries it the whole way up, about 18 km of rail, held on rails like the lift, so the thick air low down can't slow it, heat it or turn it over. The window shows the ride time and the apoapsis it would reach without the air.

From far away it is drawn as a thin needle, so you can see it from the Space Center. Up close you see the full lattice.

![The launch rail, to scale](docs/crook_profile.png)

![The foot of the launch rail: the rail on its girder up the east face, with the sled](docs/crook.png)

## Launch stations
Your first goes on the Mun. In career it must stand on the near side, within 15° of the point directly under Kerbin, where the best Munar cable grows; a rail there pointing east throws ships back along the Mun's orbit towards home. After that, build as many as you like on any airless world at least 50 km in radius, with 5 km or more between them. On a moon that keeps one face to its planet, cable grows fastest near the point under the planet and slower further away, down to a quarter of the rate on the far side. Press **Plan a launch station** (or **Plan another launch station**) under that world in the window.

1. **Map from orbit.** Put a survey scanner on a ship and switch it on in orbit. On the Mun that's between 15 and 150 km up. It maps a strip under your path about 60% of your height wide on each side. An inclined orbit covers the most ground, and time warp is fine. The window shows a map that fills in as you go. Only mapped ground is searched for sites. In career the search starts by itself once half of the crater belt (45° north to 45° south) is mapped. Otherwise press **Search the mapped ground**, and search again whenever you have mapped more.
2. **Survey up close.** The search marks promising crater walls. Fly along each marked line with the scanner on, within 8 km either side and below 15 km. The side view in the window fills in as you go. Two thirds of the line is enough. It then shows the rail, its length, exit angle, score and which way it throws. You can also mark a line of your own due east of your ship, which needs no map.
3. **Build.** Land inside the circle on the ground, 2.5 km around the beam of light, with canisters aboard, then right-click a canister to unload it or use the window to unload them all. An on-screen marker shows distance and bearing from up to 200 km away. Any number of trips. Parts fill the core, then power, then rail.
4. **Commission.** In career, fly two station workers there as passengers and press the button. They move in for good. The first two are hired with the contract; more cost 25,000 funds each at the Space Center. In sandbox, any two Kerbals will do.
5. **Fly.** Land any ship of up to 15 t within 2.5 km, load it onto the rail inside the launch hall, set the speed and fire. The doors take three seconds to open.

"Set to drop towards Kerbin" picks the speed that drops you into Kerbin's air. The aim is touchy: 1 m/s moves the Kerbin periapsis by many kilometres, so expect a small correction burn.

**Shortcuts:** in sandbox and science the window has extra buttons to map a world at once, set your ship down at a site, build the whole station at once, or remove it. Get into orbit there first (the Alt+F12 cheat menu will do it). To have them in career for testing, set `testMode = 1` in `Settings.cfg`. That also offers the first contract without a trip to the Mun.

Numbers such as tonnages, top speed and recharge time are in `Settings.cfg`.

## Minmus magnet works
Any launch station on Minmus is a magnet works: it is surveyed, built and crewed exactly as above, and once open it grows magnet crystal instead of Munar cable, 5 t every six hours, up to 20 t in store. It fires its magnets off in casks as the Mun station fires cable (see Casks). Cable casks do not take magnets, and magnet casks do not take cable. Its rail fires ships and casks like any other. For now the magnets have nothing to go into: the launch loop, next, is what they are for.

## Casks
A station sends its goods, Munar cable or Minmus magnets, in casks it packs and fires itself. In its box, from anywhere, press **Fire Mk1**, **Fire Mk2** or **Fire Mk3**. The station packs up to 2 t, 8 t or 20 t from its store, and fires the cask off its rail into a long orbit round Kerbin: its low point 25 km above the air, its high point out near the moon it came from. It takes a few days to get there. Then it is an ordinary vessel: find it in the Tracking Station, fly up to it and dock with it (Mk1 has a size 1 docking port, Mk2 and Mk3 a size 2) or grab it with a claw. It stays in that orbit until you do, but the Mun or Minmus may pull it about when they pass, or take it back. After each shot the rail recharges for 5 minutes. In career a cask costs its empty price, as in the VAB (Mk1 3,800, Mk2 9,800, Mk3 21,000 for cable; a little more for magnets); the goods are free. **Alarm at each cask's low point** sets a stock KSP alarm for each cask the station fires, at its first pass through the low point round Kerbin, the easiest place to meet it. On or off per station.

The same casks are in the VAB (Utility tab) for flying the goods yourself: land a ship with empty casks inside the station's circle and press **Load cable into the casks** (or magnets).

## Launch loop
A launch loop (Keith Lofstrom's) is an iron rotor of Minmus magnets racing round inside a sheath, faster than it would need to orbit, so that it holds its own sheath up in the sky. It runs east along the equator. From the **west station**, on dry ground, a 40 km ramp climbs to the track, 5 km above the top of the air (75 km on Kerbin). The track runs 170 km level, and a second ramp comes down to the **east station**, which turns the rotor back. Over the sea, the east station floats.

1. **Choose a line.** Press **Plan a launch loop** under a world (in career, the contract's survey). **Find lines** looks for flat, dry ground on the equator for the west station: on Kerbin, within 100 km of the Space Center. Pick one and press **Build the loop here**.
2. **Build both stations.** Land station parts in canisters inside the circle at each end and unload them: 30 t for the west station and 10 t for its power plant, then 20 t at the east station. Both have a beam of light and a landing circle until they're done.
3. **Fill the rotor.** Unload 120 t of Minmus magnets at either station: fire casks from a Minmus station, dock with them in orbit and bring them down, or carry them in the VAB's magnet casks.
4. **Spin it up.** Press **SPIN UP THE ROTOR**. Over the next 3 game hours the whole track lifts off the ground and climbs into the sky, with stay cables spreading down to the ground. Time warp is fine.

5. **Ride it.** Land any ship of up to 60 t inside the west station's circle and press **Board the sled**. The sled climbs the ramp at up to 300 m/s, about 5 minutes to the top, and time warp is fine. At the crest it stops, and the handover begins: the rotor wakes with a rising hum, a klaxon, the magnet shoes fold down and lock on with a clunk, then 3, 2, 1. The shoes bite, arcs of violet light crackle along the sheath, and the rotor throws the sled east along the top at 3 g, up to about 3,100 m/s.
6. **Let go** one of three ways, picked in the window at any point of the ride:
   - **Button:** press RELEASE when you like. The window shows the orbit you would get if you let go now.
   - **Set speed:** a slider; it lets go at that speed.
   - **Target:** Orbit (circular at the track), an apoapsis height, For Mun or For Minmus (an apoapsis out at that moon's orbit). It works out the speed and lets go by itself. Timing the moon is up to you.

   Let go at orbital speed and you're in orbit at once: the track is above the air. Never let go, and the sled brakes on the rotor before the end of the track and sets the ship down at the east station.

## Portable mass driver
1. Get a driver onto the ground and charged. It stores 40,000 EC; extra batteries on the same ship count.
2. Park another ship within 1 km and switch to it.
3. Set speed, heading, elevation and acceleration, then FIRE. Release launch clamps first.

A 10 t ship at 500 m/s takes 12,500 EC. Cost rises with the square of speed.

## Space elevator
![An elevator base: the anchor pad, the climber garage with its roof open, power plant and crew quarters](docs/elevator.png)

1. **Choose a base.** On Kerbin the western annex is known from the start: the flattest spot just past the mountains west of the Space Center, on the same land. The parts have to be flown there, or driven over the top. For more choice, map the equator from orbit with the survey scanner (an equatorial orbit 75 to 450 km up covers it in one go), then press **Find base sites**. It marks up to three flat, dry spots on the mapped equator. Other worlds need their equator mapped first. Or land where you want it, within 2° of the equator and at least 50 km from the Space Center, and press **Put the base where this ship is**. Bases need 5° of longitude between them.
2. **Build.** Bring station parts in canisters and unload them inside the circle, as for a launch station: 8 t for the cable anchor, 6 t for the climber garage, 6 t for the power plant.
3. **Munar cable.** The counterweight carries the cable down, and it needs 10 t wound on first. Only a launch station on the Mun can make it.
   - An open station spins 5 t every six hours, and stores up to 20 t. The station panel shows how much is in store.
   - Land a ship carrying cable casks (Utility tab, 2 t each) inside the station's circle, or load it onto the sled, then press **Load cable into the casks**.
   - On the sled, **Set for an orbit of Kerbin, to catch later** picks the speed that leaves the casks in an orbit with its low point about 100 km up. From the Mun's far side that is roughly 100 km by 12,500 km. No burn is needed.
   - Catch the casks in Kerbin orbit before their orbit brings them back to the Mun. Use the counterweight itself, with a size 1 docking port (each cask has one built into its top) or a claw, or catch them with another ship and dock it to the counterweight. Then press **Wind cable onto the counterweight**.
4. **Place the counterweight.** Fly a counterweight to stationary orbit (2,863 km up at Kerbin) and into the slot above the base: within 1° of longitude and 1% of the altitude, near circular and equatorial. The slot is a box on the map and a ring in flight, and a beacon vessel sits in it that you can target for closest-approach markers. It packs itself away when you arrive. The window shows how far off you are and which way you are drifting. Sitting a little low drifts you east, a little high drifts you west. With the cable wound on, press **LOWER THE CABLE**. It takes 20 minutes of game time to come down, and time warp is fine.
5. **Crew.** Fly two climber operators there as passengers and commission the base. In career they come with the contract; more can be hired at the Space Center.
6. **Ride up.** Land within 2.5 km, press **Load into the climber**, pick where to stop, and press **GO UP**. The roof opens, the klaxon sounds, and the climber speeds up to 1 km/s. The whole way to stationary orbit takes about 51 minutes of game time. Time warp up to 100× is allowed, and it drops back to normal before you arrive. You can change the stop on the way, or press **LET GO NOW** at any moment. The window shows the orbit you would get.
   - at the top, you arrive 300 m from the counterweight, in stationary orbit
   - lower down, you drop into an elliptical orbit. At Kerbin about 1,980 km is the lowest that misses the air
   - above the top, up to the end of the cable, you are flung away
   - at the top, the climber docks under the top terminal, where the cable passes through stationary orbit. A weight hangs at the far end of the cable, beyond it.

![The top terminal in stationary orbit, with the climber docking underneath](docs/elevator_top.png)

7. **Ride down.** Park near the counterweight, press **Board the climber**, then **GO DOWN**. It brakes all the way into the garage. Press **Unload** to be set down outside.

If you leave the flight during a ride, it carries on from where it would have got to when you come back.

It works only where stationary orbit is inside the world's gravity well, above its air, and clear of its moons. Kerbin, Minmus and Eve work. The Mun turns too slowly, and Ike's orbit is in the way at Duna.

## Skyhook
A hub in a low circular orbit over the equator with a cable that turns like the spoke of a wheel rolling along the orbit. At the bottom of each turn the tip comes down to the top of a space tower, moving with the ground, so it is all but still over the pad. Half a turn later it is at the top, moving at about 4 km/s.

1. **Plan it** over an open tower: Start something here in sandbox, or with its contract in career. The window works out the hub's height (about 227 km at Kerbin, with a 207 km cable) so that the tip meets the tower on every pass of the hub, about every 47 minutes.
2. **Build the hub.** A marker vessel, "Skyhook hub: ...", sits at the hub from the moment it is planned, so it shows on the map with its orbit and can be targeted (the box has **Target the hub**). Meet it like any rendezvous, within 2.5 km and 10 m/s, and unload station parts from the hub's box: 10 t core, 5 t power plant, 5 t reel.
3. **Cable.** Meet the hub again and unload 10 t of Munar cable, from casks carried up from the Mun station or fired off its rail and caught. Then press **Lower the tip and spin up**. It takes two hours of game time.
4. **Ride.** Take the tower lift to the pad and stay there. The pad box shows when the tip arrives, with **Warp to the pass**. While you wait, full time warp works on the pad (normally KSP stops at 4x that low in the air), and it drops back before the tip comes. The grapple pulls the ship in over the first ten seconds, like docking. On the hook, one row picks what to let go for: ◀ **now**, **for orbit**, **for** each moon, **at the top** ▶. It starts on your target if that is a moon. Under it, the window shows when that release comes, the orbit it gives, and what it costs the hub. Press **LET GO** and the hook lets go at that moment; press it again to cancel. For orbit is the release with the highest low point that still stays bound, a long loop just clear of the air (about 75 km at Kerbin); for a moon, the release whose high point reaches its orbit (check the encounter yourself); at the top, out of Kerbin's pull altogether.
Keep out of the plane the cable sweeps round: it cuts through any part it passes. Approach the hub from the north or south, where its docking ports are.

5. **Boost.** Each throw lowers the hub by the momentum it gave: the ship's mass times the speed the hook added. A 10 t ship flung off the top costs about 2 km of height, a throw for orbit about 1.3 km. At 10 km low the tip would hit the tower, so it stops catching; career offers the boost contract at 5 km. Bring propellant (liquid fuel, oxidiser or monopropellant) to the hub and unload it from the hub's box: each tonne raises it a kilometre.

### Rail skyhook
A second hook for a tower with a launch rail. It shares the tower hook's orbit, half an orbit behind it, and its tip comes down to the top of a ship's arc off the launch rail, where the ship moves level and as fast as the tip. At Kerbin: the rail throws at 1,290 m/s (past its usual 1,200, for this only), the ship coasts 163 s up to 108 km, and the tip takes it there. The cable is 119 km, so it needs about 6 t of cable instead of 10, and it tops out at about 3,400 m/s instead of 4,000. It suits trips to the Mun and Minmus.

1. **Plan it** from Start something here, once the tower has its skyhook and launch rail. Build the hub and cable as for the first.
2. **Fire for the catch.** Load a ship onto the launch rail. Its box has **FIRE FOR THE CATCH**: the rail then fires by itself at the moment and speed the hook needs (**Warp to the firing** gets you there). While it waits on the sled the ship stands on a solid shelf under its tail, in ordinary physics, as on the tower pad, so ordinary time warp runs. From the end of the rail the ship flies freely, air and all, and the window forecasts how far from the tip it will be when the tip comes down: up or down, ahead or behind, to the side, and how fast against it. Drag costs a little on the way out of the air, so expect to touch it up with RCS or engines once above it. Within 5 km as the tip comes down, the grapple takes it; **Wave off** stops waiting. On the hook it rides and lets go as on the tower hook.
3. Each catch costs the hub only the speed the hook adds to what the rail gave: an 8 t fling off the top sinks it about 1.2 km, against 1.6 km on the tower hook.

## Orbital ring
1. Put a ring segment in a circular, equatorial, eastward orbit above the air. The first one sets the altitude.
2. Bring five more to within 5 km of that altitude and weld each one.
3. When it closes, any ship within 3° of the equator, at any longitude, can ride up.
4. From the ring you can sling up to 5,000 m/s prograde, or ride down to any longitude on the equator.

## Still to come
Riding the launch loop, then mass catchers. See [ROADMAP.md](ROADMAP.md) for the career order.

## Known limits
- Ring trips are instant; you do not watch them.
- The skyhook is drawn, not solid; its hub marker is a tiny probe that only marks the spot. Saving while on the hook lets go of the ship.
- The space tower is solid: fly into its frame and you crash, but you can fly through the gaps. Launch stations, elevator bases and the ring are drawn, not solid, so ships pass through them.
- Launching from the tower goes by way of the KSC pad: the ship rolls out there and is carried to the tower lift. The tower is not yet one of the game's own launch sites in Making History's list ([issue #1](https://github.com/twitchigames/KerbalMegastructures/issues/1)).
- Alpha: saves are not kept compatible between versions. Start a new save after updating.
- The elevator cable is drawn as two ribbons near the camera and one line on the map. The counterweight is a real ship, but the cable holds the elevator up even if you fly it away.
- Removing the mod removes any ship that uses its parts.

## If something breaks
Look in `KSP.log` for `[Megastructures]` or `Exception`, and send those lines.

## Building it yourself
| Command | What it does | Needs |
|---|---|---|
| `./build.sh` | Compiles the mod into `GameData` using signature stubs, so no game files are needed | Mono (`mcs`) |
| `./runtests.sh` | Plays the career through in a mock of the game | Mono |
| `./package.sh` | Makes the release zip. The version number is in `VERSION` | `zip` |
| `python3 tools/models/make.py` | Regenerates models, textures and previews | numpy, scipy, Pillow, gcc and [io_object_mu](https://github.com/taniwha/io_object_mu) (set `IO_OBJECT_MU` to its folder) |
| `python3 tools/check_api.py X.dll` | Compares our game calls with those of another 1.12 mod | dnfile |

To compile against your own copy of the game, reference `Assembly-CSharp.dll`, `UnityEngine.CoreModule.dll`, `UnityEngine.IMGUIModule.dll`, `UnityEngine.PhysicsModule.dll` and `UnityEngine.InputLegacyModule.dll` from `KSP_x64_Data/Managed` with everything in `Source`.

## Licence and credits
GPL-3.0. The vessel repositioning sequence follows the method used by HyperEdit (Ezriilc and contributors). Game API signatures were checked against Contract Configurator (jrossignol). Models were written with taniwha's io_object_mu.
