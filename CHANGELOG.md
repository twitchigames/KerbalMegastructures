# Changelog

## 0.6.5

The launch loop, part two: riding it.

- **Board the sled** at the west station, with any ship of up to 60 t (`loopMaxShipTonnes`).
- **The climb.** The sled climbs the west ramp at up to 300 m/s and eases to a stop at the crest, about 5 minutes up. Time warp is fine. The ship rides nose first along the track, on rails.
- **The handover.** At the crest the rotor wakes with a rising hum and a klaxon. The magnet shoes fold down and lock on with a clunk, there's a countdown, and then the shoes bite: arcs of violet light crackle along the sheath and the banks dump. No time warp from here.
- **The run.** The rotor throws the sled east along the top at 3 g (`loopGees`). The motor howls up in pitch with speed.
- **Let go** by **Button** (RELEASE, with the orbit you'd get shown live), **Set speed**, or **Target** (Orbit, an apoapsis, For Mun, For Minmus). The ship comes off with the same settle as the skyhook, so it arrives whole. Never let go, and the sled brakes before the end and sets the ship down at the east station.
- The level track is now 170 km, up from 150, so the loop throws up to about 3,100 m/s, enough for the Mun.
- New contract, the last in the loop line: **Round trip**, ride off the loop into orbit.
- Known limits: saving mid-ride ends the ride. The sled is the mass driver's sled, and the shoes are drawn as light for now.

## 0.6.4

- The launch loop's sheath looked like a flat grey line. Now it's a round tube 6 m across, of braided steel, lit by the sun with KSP's own specular shader. The braid is two helices of flat wire strands crossing over and under, as on a braided hose, drawn procedurally and kept square round the tube. The stay cables are braided steel too.
- Once the rotor spins, a thin slot along the top of the sheath glows violet where the rotor shows through.

## 0.6.3

The launch loop, part one: building it. Riding it comes in the next build.

- Confirmed in game: station-fired casks, their prices and the low-point alarm (0.6.1 and 0.6.2).
- New structure: the launch loop. It runs east along the equator:
  - A west station on dry ground, with a 40 km ramp up to a level track 5 km above the air (75 km on Kerbin).
  - 150 km of level track (`loopTrackKm`).
  - A ramp down to an east station that turns the rotor back. It floats if it's over the sea.
- **Plan a launch loop** under a world finds lines: flat, dry ground on the equator for the west station, within 100 km of the Space Center on Kerbin.
- Build it with station parts at both ends: 30 t for the west station and 10 t for its power plant, then 20 t for the east station. Each station gets a beam of light and a landing circle until it's done. Then fill the rotor with 120 t of Minmus magnets at either station. Magnet casks unload there, from the window or by right-clicking.
- **SPIN UP THE ROTOR**: over 3 game hours the track lifts off the ground and rises into the sky, with stay cables spreading down to the ground. The rotor shows through the sheath as a violet streak. Time warp is fine. All the numbers are in Settings.cfg.
- New contract line, opened once the magnet works is crewed:
  - **Loop the loop:** choose a line.
  - **Two ends make a loop:** build both stations.
  - **Spin cycle:** fill the rotor and spin it up.
- Not yet: riding the loop, and drawing it on the map.

## 0.6.2

- Fired casks cost their empty price in career, as if bought for the VAB. Cable casks cost 3,800 for Mk1, 9,800 for Mk2 and 21,000 for Mk3; magnet casks cost 4,600, 11,800 and 25,000. The goods are free, and so is firing outside career. The price shows on each Fire button, which is greyed out when you can't afford it.
- Optional alarm, per station: **Alarm at each cask's low point**. It sets a stock KSP Alarm Clock alarm for each cask fired, at its first pass through the low point round Kerbin. The message after firing says how long that is, in Kerbin days (about 2 d from the Mun).

## 0.6.1

- Stations fire their own casks. In a Mun station's or magnet works' box, from anywhere, **Fire Mk1**, **Fire Mk2** or **Fire Mk3** packs up to 2 t, 8 t or 20 t from the store into a cask and fires it off the rail into the catch orbit round Kerbin (low point 25 km above the air). From then on it is an ordinary vessel to find, fly to and dock with. It stays in orbit, where the moon it came from can pull it about or take it back. The rail recharges after each shot.
- Three cask sizes for each good, to match the stock sizes:
  - Mk1: 1.25 m, 2 t, size 1 docking port. This is the old cask.
  - Mk2: 2.5 m, 8 t, size 2 docking port.
  - Mk3: 3.75 m, 20 t, size 2 docking port on a shoulder.
- The VAB casks are still there for flying the goods yourself, and each contract that unlocked a cask now unlocks all three sizes.

## 0.6.0

The Minmus magnet works, the first part of 0.6.x. The launch loop comes next.

- Any launch station on Minmus is a magnet works. It is surveyed, built and crewed like the Mun station, and once open it grows magnet crystal instead of Munar cable: 5 t every six hours, up to 20 t in store (`magnetsPerSixHours` and `magnetStockMax` in Settings.cfg). The world that grows magnets is the home world's moon that isn't the survey target, so in the stock game that's Minmus.
- New part: the MM-2 magnet cask (Utility tab). It holds 2 t of the new Minmus Magnets resource and is the same size as the cable cask, with the same docking port, but dark with violet seams. Load it at the works with **Load magnets into the casks**. Cable casks don't take magnets.
- New contract line, opened by coming home from Minmus and independent of the others:
  - **Pole position:** survey a site on Minmus.
  - **Attractive offer:** deliver the works. Unlocks the magnet cask.
  - **Pull together:** two station workers, hired with the contract, move in, then load the first magnets.
  - The Minmus contracts count only what happens on Minmus.
- The magnets have no use yet. The launch loop will take them.

## 0.5.48

- Fixed: the climber at the top of a space elevator could be boarded from up to 50 km away, so a ship that had flown off could still be loaded back on. Boarding now needs the ship within 500 m of the climber's dock, moving under 5 m/s against it.
- Near the top but not docked, the window shows how far away the dock is and how fast you are moving against it, with what is needed to board.

## 0.5.47

- Confirmed in game: 0.5.46 fixed the skyhook release. Two releases came off clean, with no parts lost and under half a centimetre of flex, while KSP moved the world at 2,756 m/s.
- The yoke's arms now reach far enough that the crown never clips the ship as the yoke swings round it. They reach past the farthest part from the pin axis, and are never shorter than 3/4 of the ship's longest size. The width between the pins is still measured along the pins, so the yoke stays slim.

## 0.5.46

- 0.5.45's watch found the break-up. In the first physics step after the hook let go, the ship tore apart before anything touched: a canister still on the ship had moved 200 m from the root part, and 15 parts had come off. That is about orbital speed between parts. The likely cause is a frame mix-up: above 750 m/s KSP moves the world past the ship (Krakensbane), and the release settle set every part to the root part's velocity, which may not be in the same frame. On the pad nothing moves fast, so the two agree, which is why the pad was always fine.
- Off the hook, every part is now set to the ship's orbital velocity less the speed KSP is moving the world at, for the first 3 physics steps. The log says how far the root part and the worst part were from that, how many parts had no physics body yet, and how fast KSP was moving the world.
- The release watch also logs the fastest part against the root on each of the first 12 steps.

## 0.5.45

- 0.5.44 ruled out the KSP packing bug. The caught shape was exactly the built shape (0.00 m, 0.0 degrees), yet the ship still broke up on release. The canister pairs were also among the pairs set not to hit each other. So the usual causes are ruled out, and KSPCommunityFixes would not help here.
- New diagnostics for the first 3 seconds after the hook lets go. Anything a part of the ship touches is logged: what it is, its layer, whether it is a part (and of which ship), and how hard. On the first 12 physics steps the log also says how far the worst part has moved from where it started.

## 0.5.44

- The skyhook break-up again. 0.5.43's count showed KSP's rules keeping a ship's own parts apart were still in place on the hook. So the parts were really being put into each other.
- The likely cause is a known KSP bug. When KSP puts a flying ship on rails, it moves every part back to where it was built but leaves each part turned as it sagged. The hook takes the ship from the pad that way, so the ship rode with parts in their built places but sagged turns. Two canisters hanging one under the other then met as physics started.
- The hook now holds the ship in its built shape, both the places and the turns, from the catch to the release. The log says how far the caught shape was from the built one.
- The collision count now names up to eight of the pairs that are not kept apart.

## 0.5.43

- 0.5.42's fix did not work: KSP took the call, and two of the ship's own canisters still collided 0.08 s after the hook let go. Now the mod goes to Unity directly: every collider on each part of the ship is set to ignore every collider on the ship's other parts. This runs when a ship comes off the hook or arrives on the pad, once before physics starts and once on the first physics step.
- The log says how many pairs of parts were not already kept apart. If that is 0, KSP's rules were in place and the parts really moved into each other. If it is above 0, the rules had been lost on the hook.

## 0.5.42

- Fixed: a ship let go by the skyhook could break up as physics started. KSP's flight log showed two of the ship's own radial canisters colliding with each other. KSP normally stops a ship's parts hitting one another, and that had been lost while the ship rode the hook. Now, when a ship comes off the hook or arrives on the pad, the mod asks KSP to set that up again, once before physics starts and once on the first physics step. Both show in the log.

## 0.5.41 - 2027-01-02 (test build)
- Confirmed in game: after 0.5.40 a ship moved across from the sled rides to the pad and stays whole. The pad watch logging from 0.5.39 is taken out again. The one-line arrival note and the one-step settle on the pad stay, as a safety net.

## 0.5.40 - 2027-01-02 (test build)
- **Leaving the sled no longer wrecks the ship.** 0.5.39's log showed a ship that had stood on the sled's shelf coming apart the next time KSP let it go, wherever it had been taken: on the pad it jumped 480 m in one step a moment after, then flew off at 3 km/s; set down on the ground it blew up the same way. A ship going up the rail, which first goes back onto rails on the sled, was fine. So Move across to the lift and Get off now do the same: the ship goes back onto rails, is held on the sled for a few steps as it was before the shelf existed, and only then is handed on. The pad watch and pad settle from 0.5.38 and 0.5.39 stay in for now.

## 0.5.39 - 2027-01-02 (diagnostic build)
- For three seconds after a ship reaches the pad, KSP.log gets a line for any physics step in which the ship or any of its parts jumps by more than a metre, with what KSP thinks of the ship at that moment. For the ship moved across from the sled that comes apart at the top: 0.5.38 showed it arrives whole and at rest, so something moves it after.

## 0.5.38 - 2027-01-02 (test build)
- **Settling on the pad.** 0.5.37's log showed a ship moved across from the sled arriving at the pad in the right place (0.14 m above the deck) and in one piece, then flying apart the moment KSP took it back into physics, its parts moving at thousands of m/s. Now, on that first physics step on the pad, every part is set at rest over the ground and any part left pinned in place is let go, as after a skyhook release. KSP.log says how far apart the parts' speeds were and how fast the ship was moving over the ground, which tells us the cause if this is not enough.

## 0.5.37 - 2027-01-02 (test build)
- **Moving across from the sled to the lift no longer breaks the ship at the top.** Taking the ship off the sled marked it flying, which also told KSP to move it along its orbit while it still stood in physics on the shelf; the lift then carried it up in that state, and it came apart when KSP took it back at the pad. Moving across now hands the ship to the lift as it stands, exactly as a ship picked up from the ground.
- The lift writes one line to KSP.log on reaching the pad: how far the ship's underside is above the deck, and whether it is on rails.

## 0.5.36 - 2027-01-01 (test build)
- **No gap under the ship on the lift.** A ship rides 15 cm above the lift's deck height (the spare its underside is measured with); the deck is now drawn up to meet it, as it was before 0.5.34.

## 0.5.35 - 2027-01-01 (test build)
- **No flicker at the foot of the lift.** The lift deck's top was exactly level with the lift house floor, so the two flickered where they met. The deck now stands 30 cm proud of the floor, and ships are set on it there.

## 0.5.34 - 2027-01-01 (test build)
- **The lift deck is drawn where the ship stands.** The ship was placed on the lift's deck height all along (its engine just above the shaft floor), but the deck was drawn from the ship's root part plus the underside measured from its centre of mass. Since 0.5.32 measures from the centre of mass, a ship with its root at the nose had the deck drawn through its middle. The deck is now drawn at the lift's own height.

## 0.5.33 - 2027-01-01 (test build)
- **On the lift deck at the foot, not through it.** The lift placed the ship, then turned it to stand it up. KSP turns a ship about its root part, which moved its centre of mass away from where it had just been placed, so a ship stood up from lying sank through the deck at the foot. (At the top the moving lift had put it right again.) It now turns the ship first and places it after, everywhere the lift does both.

## 0.5.32 - 2027-01-01 (test build)
- **The tower catch comes straight down again.** 0.5.30's run in from behind was meant for the rail catch only; it is now, and the tower hook's yoke is drawn where the tip really is, dropping onto the ship. The two catches are told apart in one place, by the hook, with tests on each side.
- **Ships no longer sink into the lift deck or the pad.** The lift measured a ship's underside from its root part, but KSP places a moved ship by its centre of mass, so a ship with its root at the nose sank by the difference (about half its length). It now measures from the centre of mass. The launch rail's sled already did, and is unchanged.
- **Time warp on the pad keeps the ship as it stands.** On arriving, the lift now tells KSP where the ship stands and which way it is turned; before, warp put it back the way KSP last remembered it, lying on its side where it had last lain on the ground. You can turn to face where you like on the pad again.
- **Rockets stand up on the lift.** A ship loaded lying down is stood nose up. A ship with wheels or landing gear, a plane or a rover, rides as it stands on them, so planes go up level.
- The lift's height reads in metres below 1 km.

## 0.5.31 - 2027-01-01 (test build)
- **A tidier window.**
  - Each tower is one box, folded to a single line that says how it is and when its hooks next catch ("in range, hook 44 min, rail hook 21 min"). Open, it has a tab for the tower and one for each of its skyhooks, in place of a box each.
  - Only one box in a world is open at a time, and the one that matters opens by itself: a tower when you are in range of it, a hook's tab when you are near its slot while building or raising it. You can still open another.
  - Start something here folds to one line too ("4 things to plan").
  - Explanations are behind a small ? beside their button (Load onto the lift, Load onto the launch rail, FIRE FOR THE CATCH); the hooks' Next lines are shorter.
  - Test shortcuts are hidden until you press Test tools at the bottom of the window (kept with the save). The Built line is gone: the folded boxes say it.
  - Taller than most of the screen, the window scrolls.

## 0.5.30 - 2027-01-01 (test build)
- **The yoke comes in from behind.** The tip really comes down onto the ship from above, so the yoke was seen to pass through it. Now, in the last 14 seconds, it is drawn easing over onto a level run in from behind the ship, along its way, with its open face forward and square to the orbit, slowing to meet the ship just as it catches (20 m back at 5 s, 1 m at 1 s); its jets blow forward as it brakes. While it draws the ship in afterwards it is drawn round the ship, so the two go to the tip together, and the cable follows it. Only the drawing changes: the catch and the ride are as before.

## 0.5.29 - 2027-01-01 (test build)
- **Slim yoke round any ship.** The yoke is sized by how far the ship reaches out towards the pins, along their axis, not by its reach in every direction. A ship caught lying across (as off the launch rail) no longer spreads the arms wide and scales the whole yoke up: it keeps the slim 0.5.21 look.
- Thinner locking rods.

## 0.5.28 - 2027-01-01 (test build)
- **The yoke is back to its 0.5.21 look.** The arms close round the ship at its widest, clear of the hull, as before; the hull-hugging pins of 0.5.22 to 0.5.27 are gone.
- **Locking rods.** From each pin a rod shoots in to the middle as the tip catches (over the last 0.3 s), whatever the ship's size, running into the ship so it is seen held; they pull out first when it lets go.

## 0.5.27 - 2027-01-01 (test build)
- **Finer catch forecast.** The rail catch box shows distances in kilometres when far off, then metres below 1 km, then centimetres below 1 m (one decimal between 1 and 10 of each), and the speed against the tip in m/s, then cm/s below 1 m/s, so you can trim it right in.

## 0.5.26 - 2027-01-01 (test build)
- **The yoke's jets steer it.** Instead of flickering at random, they fire against the way the yoke is pushing itself: on the way in, the push that would close the gap to your ship and match its motion just as the catch comes (so they blow away from the ship while it closes, and towards it as it brakes); while it draws the ship in, they blow towards the ship, holding against the pull. Each end of the crown has five jets: outwards, up and down the cable, fore and aft. The harder the push, the longer the jet.

## 0.5.25 - 2027-01-01 (test build)
- **The yoke no longer shrinks onto the ship.** 0.5.22 sized the pins to the hull, but most part meshes only give the game their box, and it was reading the box's corners, which it threw away as off to the side; only small parts were left, so the pins closed right into the middle of the ship and the yoke looked squashed. It now takes each box's reach along the pins, when the pins' line passes through it.
- **Thrusters on the yoke.** Little white jets flicker from the ends of the crown, out sideways and fore and aft, as it trims itself in over the ship in the last 12 seconds before the catch and while it draws the ship in.

## 0.5.24 - 2027-01-01 (test build)
- **No crash into the shelf on firing.** The shelf stayed until the sled started moving, and the ship, standing on it in ordinary physics, was then moved at rail speed while still in physics, which tore it apart against the shelf. Now, as the sled locks to fire, the shelf goes and the ship is put on rails for the ride, as it was before the shelf.

## 0.5.23 - 2027-01-01 (test build)
- **Ships no longer fall off the launch rail's sled.** 0.5.22 stopped holding a waiting ship in place without giving it anything to stand on. Now the sled has a solid shelf just under the ship's tail, square to the rail: the ship is set on it, stands there in ordinary physics like a ship on the tower pad, and counts as landed once it has settled, so time warp runs on rails. The shelf goes when the sled fires. If a ship will not stand on it (it slides or topples more than a metre), the sled holds it in place every step instead, as before, and KSP.log says so.

## 0.5.22 - 2027-01-01 (test build)
- **No more explosions on release.** The cable cutter (0.5.19) was cutting the ship the hook had just let go, since it leaves from the tip, right in the cable's path. The ship just let go is now left alone for two minutes while it gets clear.
- **Ordinary time warp on the launch rail's sled.** A ship waiting on the sled now counts as landed, as on the tower pad, so Warp to the firing uses full warp instead of physics warp. It is flying again the moment the sled locks to fire.
- **Rail catch in free flight.** Off the rail the ship is no longer held on its arc: it flies freely, with air and SAS, and the window forecasts how far from the tip it will pass when the tip comes down (above or below, ahead or behind, to the side) and how fast against it, so you can steer in. The grapple takes it within 5 km (skyhookRailReachKm, was 3).
- **The yoke's pins sink into the hull** when they close, so they are seen to hold it. They are sized to the hull at their own level, across the pins, not to the widest part of the ship.

## 0.5.21 - 2026-12-31 (test build)
- **Rail skyhook.** A second hook for a tower with a launch rail, in the tower hook's orbit half an orbit behind it. Load a ship onto the launch rail and press **FIRE FOR THE CATCH**: the rail fires by itself at the moment and speed the hook needs (1,290 m/s at Kerbin, past the rail's usual limit). The ship is held on its arc as it coasts up, and the tip takes it at the top, 108 km up, moving level with it. **Wave off** lets it fly on instead. The hook pays only for the speed it adds to what the rail gave, so its hub sinks less per throw; its cable is shorter (about 6 t). Plan it from Start something here; in career it comes with a side contract once a ship has ridden the skyhook and the tower has its launch rail.
- New settings: skyhookRailMaxSpeed, skyhookRailReachKm.

## 0.5.20 - 2026-12-31 (test build)
- **The cable is anchored to the reel.** It was drawn from the middle of the hub, so it came out through the side of the reel wherever that line happened to cross it, and seemed to slide about as the camera moved. It now leaves from the fairlead on the reel's rim, which the reel keeps turned towards the tip.


## 0.5.19 - 2026-12-31 (test build)
- **The hub has an axle:** a dark shaft through the reel joining the two halves, with plates where the reel meets it, instead of a gap.
- **The skyhook cable cuts what it sweeps through.** Any part of a ship (other than the one on the hook, or waiting on the pad for it) that the cable swings past is destroyed, as a cable going round at kilometres a second would. A ship coming within 5 km of the plane the cable sweeps through is warned once to keep north or south of the hub's orbit; the hub's docking ports, at its north and south ends, are clear of it. KSP.log records each cut.


## 0.5.18 - 2026-12-31 (test build)
- **The yoke grips in time.** Its arms used to start closing after it had taken the ship, so it hung open for a second and a half with the ship already moving. Now they swing in over the last 1.2 s before the tip arrives, the pins meet the hull just as it catches, and lock with a small bump.


## 0.5.17 - 2026-12-31 (test build)
- **The yoke swings the right way.** Its pins should lie along the axis the hook turns about, square to the orbit, so it pivots round them; it was facing by the tip's motion, which tipped the pins over, and it swung sideways in its own plane instead. It now takes its facing from the hub's orbit: up the cable, pins square to the orbit, all the way round.


## 0.5.16 - 2026-12-31 (test build)
- **The yoke no longer looks stretched.** Its pins were part of the arms, so stretching the arms to the ship's height squashed the round pins into tall ovals; the arms and crown were built a metre long and stretched several times, smearing their stripes. Now the pins are separate and keep their shape, and the arms (6 m) and crown (5 m) are built near the size they are used at, so they only stretch a little.
- **The yoke is sized to the ship:** smaller for a small capsule, bigger for a big ship, and its pins close right onto the hull instead of stopping short.


## 0.5.15 - 2026-12-31 (test build)
- **A trunnion yoke instead of the claw.** A fork hangs from the cable: two arms down to a pin each side of the ship, at its centre of mass. It comes down open over the ship on the pad, its pins arriving at the ship's middle as the tip does; then the arms close until the pins meet the hull and lock with a little bump. On release they swing open. It is sized to the ship.
- **The ship no longer turns on the hook.** It hangs on the yoke's pins and keeps the attitude it had on the pad, as a ship pivoted at its centre of mass would, while the yoke swings round it with the cable. Turning the ship while it was held on rails is what broke every joint in it when it was let go (0.5.14 turned every part correctly, and the joints still failed).
- **Time warp:** while KSP's own warp-to is running (Warp to the catch) the mod leaves it alone; it stops short of the pass by itself. If you warp by hand, the mod eases down one ordinary step at a time as the catch nears. The two had been fighting, which flicked the ship on and off rails every frame during the wait.


## 0.5.14 - 2026-12-31 (test build)
- **Fixed, properly this time: ships blowing apart when the skyhook lets go.** Your log showed a perfect release (tip 2,784 m/s, ship 2,783.7, every part at the same speed, nothing pinned) and parts still colliding 50 ms after physics started, so the parts were overlapping. On the hook the ship is held on rails and turned to follow the cable, half a turn over the ride; KSP's way of turning a ship on rails moves its parts round the root but did not turn the parts themselves. Now every part is turned with the ship, and as a backstop the ship's shape is recorded when the claw takes it and put back exactly before letting go (KSP.log says how far any part had strayed).
- **The hub station is rebuilt north and south of the reel,** leaving the orbit plane clear where the cable sweeps round: on each side a bearing collar, a core module with radiators above and below and two boost engines firing back along the orbit, a truss with solar wings, and a docking port at the end. Come in from the north or the south, well clear of the cable. The reel turns to follow the cable round; the rest holds still.


## 0.5.13 - 2026-12-31 (test build)
- Replaces 0.5.12, which set the landed flag every frame. Now everything happens once, when the ship comes to rest or leaves.
- **Fixed: ships breaking apart when the skyhook let go.** Since 0.5.4, a ship standing on the tower lift counts as landed because its lowest part is marked as touching the ground, but the mark was never fully cleared. KSP took that part for one stuck in the ground and pinned it in place, so when the skyhook let go at orbital speed the rest of the ship flew into it (the log showed the battery and nose cone exploding 60 ms after physics started, and later "Killed all parts in permanent ground contact"). Now the mark is set once when the ship comes to rest on the lift, and cleared once, with KSP's "stuck" mark, when it moves off, launches or the hook takes it. Nothing is set every frame. As a safety net, the first physics step after a release evens out the parts' speeds and lets go of anything still pinned, once.


## 0.5.11 - 2026-12-31 (test build)
- **The skyhook cable meets its hub station and claw.** Near the hub its end floated hundreds of metres off the station: the far part of the cable was drawn in KSP's scaled space, which does not line up with the flight scene at close range and orbital speed. Now, within 300 km of any part of the cable, the whole of it is drawn in the flight scene, claw to hub; scaled space draws it only from further off and on the map. The same while it spins up.


## 0.5.10 - 2026-12-31 (test build)
- **Skyhook release: parts no longer thrown into each other (we hope).** A ship let go off the hook broke apart as physics started up, its parts colliding with its own pod. For the first few physics steps after letting go, every part now gets the same velocity and no spin, so nothing can be flung loose as the ship comes off rails at orbital speed.
- KSP.log now records each release: height, the tip's speed against the ship's, the forecast orbit, and how far the parts differed as physics started. Send it if a ship still breaks up.


## 0.5.9 - 2026-12-31 (test build)
- **A finer cable.** The lattice ribbon is 1.2 m wide instead of 3 m, so it no longer dwarfs the claw; a diamond every 3 m. Its strands have soft edges from a four-times sharper picture, so it is smooth up close instead of stepped, and it is a mid grey instead of near white. The middle strand is gone. The elevator's cables match.


## 0.5.8 - 2026-12-30 (test build)
- **A claw on the skyhook's tip.** It hangs just above the ship waiting on the pad, fingers spread wide, and is made bigger for a wide ship. When the tip comes down the three fingers swing in, curl round until their pads meet the hull, give a last squeeze and hold; the ship hangs under it for the ride. When you let go they spring open. The cable now ends at the claw.
- **A hub station** where the marker was: the cable reel, a core module, a truss with solar wings and radiators, a docking module forward, and two engines aft that fire for a while after a boost. It appears as soon as the first parts are unloaded.
- **Warp to the catch** (renamed from Warp to the pass) no longer stutters. Warp was being dropped to 1x long before the tip arrived while KSP's warp-to kept pushing it back up; now it steps down only near the end, to the fastest rate that still leaves a few seconds.


## 0.5.7 - 2026-12-30 (test build)
- **The space elevator's cables are the same Hoytether lattice as the skyhook:** 3 m ribbons of net up close, a faint grey line far off and on the map, dimming at night. The bright blue is gone from both.


## 0.5.6 - 2026-12-30 (test build)
- **The skyhook cable is a Hoytether lattice now,** not a bright blue line. Up close it is a 3 m ribbon of net: two rails along the edges, diagonal links between them and a thin strand down the middle, a diamond every 7.5 m. Further off the net blurs into a pale grey band, and from far away, or on the map, it is a faint grey line with a warmer hub end.
- **The cable dims at night,** like the tower: the tip by the light where it is, the far line by the light at the hub.


## 0.5.5 - 2026-12-30 (test build)
- **The wide blue band from a ship on the skyhook is gone.** The bottom 80 km of the cable is drawn up close at its real 3 m width, and the rest is drawn far off in scaled space. The far line was being drawn over the same stretch too, and 40 m wide, so from the tip it showed as a wedge reaching out to where the near line stopped, with a point at that end. Now the far line starts where the near one stops, at the same width.


## 0.5.4 - 2026-12-30 (test build)
- **A ship standing on the tower lift counts as landed:** waiting at the foot, at the bottom after a ride down, and clamped on the pad. KSP had been treating it as a ship in flight 20 km up, so it said it was about to crash, would not let you switch ships, and would not time warp past 4x. Now full time warp works there (Warp to the pass included), and you can switch away. It goes back to flying the moment the lift moves, the clamps let go or the skyhook takes it.


## 0.5.3 - 2026-12-30 (test build)
- **Aimed releases.** On the hook, one row picks what to let go for, ◀ now, for orbit, for the Mun, for Minmus, at the top ▶, starting on your target if it is a moon. The window shows when that release comes, the orbit it gives and what it costs the hub; LET GO lets go at that moment (press again to cancel).
  - For orbit: the highest low point that stays bound, a long loop just clear of the air (about 75 km at Kerbin).
  - For a moon: the high point reaches its orbit. Whether the moon is there depends on the pass, so check the encounter on the map.
- **Throws cost the hub by momentum,** the ship's mass times the speed the hook gave it, not a fixed amount per tonne caught. A 10 t ship flung off the top sinks the hub about 2 km, a throw for orbit about 1.3 km: five flings or so before it stops catching, and the boost contract comes at half that. Budget in Settings.cfg (skyhookMomentum).
- The hub's box no longer calls an escape path "the right orbit".


## 0.5.2 - 2026-12-30 (test build)
- **No more long blue triangles.** The skyhook's cable, and the elevator cable, were each drawn as one straight line of a single width. Seen from near one end, perspective turned that into a long thin wedge: huge beside you, a point far off. They are now drawn in many short pieces, close together near the camera, each as wide as its real width up close or about two pixels further off, so they read as an even thin line from anywhere.


## 0.5.1 - 2026-12-30 (test build)
- **A hub you can meet.** Each skyhook now has a marker vessel at its hub, "Skyhook hub: ...", from the moment it is planned. It shows on the map with its orbit, and the hub's box has **Target the hub**, so you get the closest-approach markers and relative speed. Deliveries now need you alongside it (within 2.5 km, under 10 m/s) instead of just in the right orbit. The box shows how far off the hub is.
- **Full time warp on the pad.** KSP stops at 4x when a ship is 20 km up in the air, which made the wait for the tip long. While a ship waits on the pad under a spinning skyhook, the full warp rates are there; Warp to the pass works too. Warp still drops back before the tip arrives, and the limits go back to normal once you stop waiting.
- **A tower's skyhook sits right under it** in the window.
- The beacon part is now called Megastructures Beacon, since it marks hubs as well as counterweight slots.


## 0.5.0 - 2026-12-30 (test build)
- **The skyhook.** A hub in low orbit over the equator, turning a cable of Munar cable so its tip comes down to the top of a space tower on every pass, moving with the ground. Wait on the pad and its grapple takes the ship; let go on the way up for a long orbit, about halfway for the Mun, or at the top to leave Kerbin. See the README for the steps.
  - Plan it over an open tower (Start something here; in career, from its contract or, after the first, for 200,000 funds). The hub's height is worked out so the tip meets the tower each pass: about 227 km at Kerbin.
  - Build the hub by unloading station parts in its slot (20 t), then 10 t of Munar cable, then lower the tip and spin it up (two hours).
  - On the pad: when the tip arrives, and Warp to the pass. On the hook: where letting go now, or at the top, would take you, and LET GO or Let go at the top.
  - Each catch lowers the hub; propellant unloaded in the slot raises it.
- **Career: three skyhook contracts in the Mun line,** after the first throw and before the elevator: build the hub, reel down the cable, catch a ride. Cable casks now unlock with the hub. A boost contract is offered whenever a hub sinks 5 km.
- Alpha: contracts from 0.4 are withdrawn and offered afresh.


## 0.4.31 - 2026-12-29 (test build)
- **The crook is now the launch rail,** everywhere you can read it: contracts, the window, messages. The contract is "Fast track: the tower's launch rail". Saves are unaffected.
- **A real target.** Target the site now uses the game's own position target where it can, so the navball's target mode works as it does for a ship: the target marker, and speed relative to the target. If the game will not take it, it falls back to the waypoint, as before.
- **Towers: Target the foot, or Target the top** (once the tower is open), for landing at the foot or meeting the pad.
- **The launch rail is quieter from afar.** Its far-away line is half as thick and partly see-through, and its struts fade out beyond a few kilometres, where they looked like the rungs of a ladder beside the tower.


## 0.4.30 - 2026-12-29 (test build)
- **Target the site.** In flight, a far tower, launch station, elevator base or candidate site has Target the site in its box. KSP cannot target a place on the ground, so it puts a waypoint there and switches the game's waypoint navigation to it: a marker on the navball and the distance. Press it again (Stop targeting) to clear it. One at a time; loading a save clears it.
- README: a section on the window; the tower section covers several towers and towers on other worlds. Roadmap: the tower is done.


## 0.4.29 - 2026-12-29 (test build)
- **A first contract from day one: Prospecting.** Take the survey scanner (lent to you) to orbit and map half the ground within 150 km of the Space Center. The scans find the three alloy deposits, and the tower site contract follows. While it runs, Kerbin's section has a Prospecting box with the share mapped, and the scanner's map marks the Space Center.
- **The launch-from-the-tower contract mentions the VAB button.** It used to say to drive a rocket to the tower; it now starts with Launch from the tower in the VAB, with driving there as the other way.
- Career saves past the tower site count prospecting as done.


## 0.4.28 - 2026-12-29 (test build)
- **Pick which tower to launch from.** With more than one open tower on Kerbin, each other open tower's box in the VAB has Launch from this tower. The pick is kept in the save; if that tower is removed, the first open one takes over. Before, launches always went from the first tower built.


## 0.4.27 - 2026-12-29 (test build)
- **The tower and the crook darken at night.** Seen from far away they are drawn as thin unlit lines, which glowed grey against the night side. Those lines now follow the sun: full colour by day, a faint glow at night, and at dawn and dusk the top of the tower catches the light before and after the foot.


## 0.4.26 - 2026-12-29 (test build)
- **Boxes fold on their own.** Two boxes with the same heading in different worlds (each world's Start something here, say) used to fold and open together. Each box is now known by its world as well as its heading. Folds saved by earlier builds start open.


## 0.4.25 - 2026-12-29 (test build)
- **A folded box folds right down to its heading.** It no longer shows a greyed first line underneath.
- **Sandbox and science: "Shortcut: scan all marked lines now"** right under the scanner line of the launch site survey, so the sites can be tried without a survey scanner. The per-site shortcut is still in each site's details.


## 0.4.24 - 2026-12-29 (test build)
- **Career contracts come in lines that run side by side.** The tower line starts once you reach orbit, as before, and is always offered first. The Mun line (survey, station, first throw, then the elevator) now starts as soon as you come home from the Mun, whether or not the tower is done. The ring line follows the elevator; the crook follows the tower. Each line has one contract out at a time.
- **The window says what each line is waiting for**, on the world it belongs to: reach orbit, come home from the Mun, or a contract on offer.
- Career saves keep their progress. Contracts on offer from older builds are withdrawn and offered again under the new plan.


## 0.4.23 - 2026-12-29 (test build)
- **The tower contract has a reason.** Prospectors have found three deposits of a super alloy near the Space Center, and the tower goes on one of them: the three tower sites are those deposits. The window says so too.
- **Career: the first Mun station goes on the near side.** The best Munar cable only grows near the equator under Kerbin, so the survey contract now wants the station within 15° of the point directly under Kerbin. Map that patch from orbit (half of it), scan the lines marked inside it, and choose one; sites outside it are turned down. The point is marked in red on the survey map. A rail there pointing east throws ships back along the Mun's orbit, towards home.
- **Cable grows best under the planet.** On a moon that keeps one face to its planet, a station's cable grows at the full rate within 15° of the point under the planet, slowing to a quarter on the far side. Sandbox and science stations still go anywhere; the window shows each station's rate.


## 0.4.22 - 2026-12-29 (test build)
- The crook checks from 0.4.19 and 0.4.20 are gone from the log, now that the ship stays on its sled.


## 0.4.21 - 2026-12-29 (test build)
- **Fixed: the ship sank into the crook's sled as it climbed.** The ride and the drawing disagreed, very slightly, about which way is up: "east" was worked out from a short chord along the ground, which dips 0.005° below level, and the drawing squared "up" off against it. The rail and sled were drawn leaning away from the path the ship follows, 8 cm for every kilometre, 1.5 m at the top. The crook now uses an exactly level east for both.
- The crook checks from 0.4.19 and 0.4.20 are still in the log, to confirm.


## 0.4.20 - 2026-12-29 (test build)
- **Fixed: a ship on the crook rode ahead of its place.** KSP puts a ship's centre of mass where it is told, not its root part, so a ship whose root is far from its middle rode metres further up the rail than the sled. It is now told where the centre of mass goes.
- **Test: a second crook check, just before the picture is drawn.** Lines starting `[Megastructures] Crook drawn` compare the ship with the sled as you see them.


## 0.4.19 - 2026-12-29 (test build)
- **Test: the crook logs where the ship is during a throw.** Twice a second, a line starting `[Megastructures] Crook check:` in KSP.log: how far the ship as drawn is from where it was put on the rail, how far its nose and belly are turned from the rail, and where its centre of mass is. For tracking down the ship sinking into the sled in the bend.


## 0.4.18 - 2026-12-29 (test build)
- **New: cross between the lift and the crook at the foot of the tower.** A ship on the lift deck at the foot has Move across to the crook; a ship on the crook's sled, before the throw, has Move across to the lift. No setting down and loading again.


## 0.4.17 - 2026-12-29 (test build)
The window, rebuilt to the agreed layout: one section per world.
- **A section for each world.** Kerbin first, then the other planets outward from the Sun, each moon inside its planet. Click a world's name to fold it to one line, with a count of its structures. Folds are kept in the save; loading a flight scene opens the world the ship is at.
- **Only worlds you have been to.** Kerbin always; another world once a ship has been in its sphere of influence, something is planned or built there, or (career) a contract points there. Visits are kept in the save, so a revert or quickload undoes them. A new sandbox save no longer offers a Mun survey.
- **Inside a world:** a Next line (what to do, or what Mission Control is offering here), a box for each structure or plan, Start something here, then a Built line.
- **Start something here** (sandbox and science): a space tower on any world with ground, a space elevator on Kerbin, launch stations on airless worlds, an orbital ring on Kerbin and airless worlds. Each opens its survey or plan box; press again to hide it.
- **Any number of space towers, on any world with ground.** Towers need 5 km between them. Away from Kerbin the site search looks around the ship, or the equator's zero mark. Only the first open tower on Kerbin is a launch site.
- **Career: no contract boxes.** Mission Control lists the contracts; the world they belong to says what to do. After the tower contracts, Kerbin offers Plan another space tower; after the Mun station, the Mun offers Plan another launch station. Each is bought when you press Build here: new settings `towerPrice` and `stationPrice`.
- **The VAB's Launch from switch is in the tower's box.** Before the tower opens it shows greyed, so you can see what is coming.
- **Broken data:** a structure whose world this game lacks shows greyed under Missing worlds, with Hide (every mode) and Shortcut: remove (sandbox and science). Hidden things leave one line with a Show button. Kept in the save.
- **Rides take the window:** on the lift, the crook, a mass driver's sled or the climber, only the ride's box shows.
- **Fixed: picks from one save lingering in the next.** Loading a save clears the counterweight's target base and the survey site being watched.


## 0.4.16 - 2026-12-28
- **Career: the window says what the next contract is waiting for.** On a new career save it used to show "Contract 1 of 12" before any contract existed. Now, until there is one, it says what to do: reach orbit for the first, or go to the Mun and back for the survey. A contract on offer but not yet accepted shows its title and "Waiting in Mission Control: accept it to begin."


## 0.4.15 - 2026-12-28
- **Fixed: the camera fell behind on the crook.** KSP's camera eases after the ship instead of sticking to it. Normally that is invisible, because the world moves past the ship, but on the crook the ship is on rails and really moving at up to 1,200 m/s, so the camera trailed and overshot the bend. While a ship rides the crook the camera now sticks to it, and goes back to normal after.
- **Fixed: the camera zoomed in and out as struts went past.** KSP's camera keeps clear of solid scenery, so each strut between it and the ship pulled it in. The tower's and crook's solid parts are now switched off while a ship rides the crook; it is on rails and can't hit them anyway.
- **The sled is drawn where the ship is drawn**, so it no longer trails below a fast ship.


## 0.4.14 - 2026-12-28
- **Fixed: the crook's girder and struts looked filled in with grey.** The thin line that draws the crook from far away ran down the middle of the girder at the full girder's width, so up close it showed as a solid grey panel inside the lattice. It now runs along the girder's bottom chord, thinner than the chord itself, so up close it hides inside it, like the tower's far-away legs do.


## 0.4.13 - 2026-12-28
- **Fixed: fast crook throws tumbled and stalled.** The sled steered the ship with physics, as on the Mun, but on Kerbin it climbs through thick air. At 1,200 m/s the air turned the ship over on the rail, and its drag then outweighed the sled's push, so it slowed to a crawl part way up. The crook now carries the ship on rails the whole way, like the tower lift: it follows the rail exactly at the sled's speed, nose along the rail, with no drag, heating or tumbling, and comes off rails as it leaves the top. The mass driver on airless worlds is unchanged.
- The throw panel no longer shows a g load for the crook, since the ride is on rails.


## 0.4.12 - 2026-12-28
- **New: the crook, the space tower's launch rail.** A rail straight up the tower's east face that swings out to the east from about 8 km up, in a 20 km radius curve braced back to the tower, and leaves the top climbing at 60°, almost 3 km east of the tower. Load a ship at the foot, choose a speed of up to 1,200 m/s and throw it. The sled pushes it the whole 18 km, so even 1,000 m/s is only about 6 g. The throw panel shows the g load and the apoapsis without the air. The rail and its girder are drawn in full near the camera and as thin lines from far away; the girder and struts are solid.
- **Side contracts.** The crook comes as an upgrade contract, offered once the tower ride is done, alongside the main line, and nothing waits for it: deliver 20 t of parts to the tower for the crook, then throw a ship off it and reach orbit. In sandbox and science, parts unloaded at a finished tower go to the crook, and there is a shortcut to build it.
- The mass driver's forecast now counts gravity in its g load.
- New settings: `crookTonnes` and `crookMaxSpeed`.


## 0.4.11 - 2026-12-28
Clean-up before alpha 4.
- **The tower is no longer added to the game's own launch sites.** The game accepted the site, but it was broken: no position for its spawn point, missing from the editor's list, and warnings in the log every session. The code is kept, switched off, until [issue #1](https://github.com/twitchigames/KerbalMegastructures/issues/1) is fixed. **Launch from the tower** in the Megastructures window works without it.
- **Removed old-save support.** Saves are not kept compatible during the alpha, so the conversions are gone:
  - the 0.2 elevators that became elevator bases
  - contracts from before 0.2.17 and from 0.1
  - the retired tether anchor part. Any old ship that still carries it will be removed when its save loads.
- **Less logging.** The diagnostic lines from 0.4.10 are now one line each time a new ship is put on the tower lift.
- Docs: the README's known limits now cover the solid tower, launching by way of the pad and alpha saves. The roadmap shows the tower as done, with the crook next.

## 0.4.10 - 2026-12-28
- **Launch from the tower now arms both routes at once.** When the tower is registered as one of the game's own launch sites, **Launch from the tower** selects it, but it also arms the move from the pad. In 0.4.9, if the game still put the ship on the pad, it was left there. Now it is carried to the tower lift either way.
- **The editor rebuilds its launch site list on entry**, so a tower registered earlier appears in it.
- **Every step is written to KSP.log**, each line starting with "[Megastructures]": whether the tower became a launch site, what the editor will launch from, and where each new ship appears and what the mod does with it.

## 0.4.9 - 2026-12-28
- **Fixed: a removed tower stayed visible.** Each scene change gives the mod a fresh copy of the save, but the tower drawings from the old copy were never cleared. They went on drawing their own copy of the tower, so removing it, or loading another save, left it standing. Drawings now go with their scene, and a drawing whose tower is no longer in the game removes itself. This may also explain the lift deck drawn on the KSC pad in 0.4.7.

## 0.4.8 - 2026-12-28
- **With Making History, the tower is a real launch site**, made the same way as the Desert and Woomerang sites. A `LaunchSite` stands on a `PQSCity2` object at the tower's foot, added with the game's own `AddLaunchSite`, as Squad's notes for modders describe. Pick **Space tower** in the editor's launch site list, or press **Launch from the tower** in the Megastructures window, and the game launches the ship at the foot of the tower itself.
- **Without Making History** the game takes no new launch sites, so the ship launches from the pad and is moved to the tower lift.
- **Fixed: the ship stayed on the pad** (0.4.7). It was taken in its very first moments, while the game was still placing it, so the game put it straight back. The mod now waits until the ship is off rails and has had two seconds to settle, then moves it onto the lift. This applies at the tower's own launch site too.
- **Removed: the tower as a "Space Center facility"** (0.4.5 to 0.4.6). The game's launch code only accepts its own facilities there, and disguising the tower as the launch pad sent ships to the real pad.

## 0.4.7 - 2026-12-28
- **Launching from the tower no longer goes through the game's launch code at all.** Choose the tower in the VAB: with **Launch from the tower** in the Megastructures window, or by picking **Space tower** in the editor's own launch site list. Then press Launch as usual. The ship rolls out on the launch pad, and as soon as it appears the mod carries it to the lift deck at the foot of the tower. The game only ever launches from its own pad, so there is nothing for it to refuse, and it works without Making History. The choice is remembered with the game until you switch back to **Launch from the Space Center**.
- Fixed: a ship with no recorded landing place could stop the tower's launch check with an error.

## 0.4.6 - 2026-12-28
- **Fixed: launching from the tower dropped you back at the Space Center.** As a ship launches, the game turns the launch site's facility name into one of its own fixed facilities (launch pad, runway and so on) to check the building's level and damage. "MegastructuresTower" is not one of them, so the launch was abandoned. The tower now answers to "LaunchPad" for that check, while the game still finds the site itself by its own name. As a result the tower shares the launch pad's level and damage: if the pad at the Space Center is wrecked, the tower can't launch either until it is repaired.

## 0.4.5 - 2026-12-28
- **Launch from the tower, straight from the VAB.** A finished tower becomes one of the game's own launch sites, registered the same way as the Desert and Woomerang sites: a Space Center facility with a spawn point on the lift deck at the tower's foot. Pick it in the editor's launch site list (needs Making History and other launch sites allowed in the difficulty settings). Or press **Launch from the tower** in the Megastructures window in the VAB, which works without either. The ship appears at the foot and goes straight onto the lift: press **Go up**. If the tower is removed, the launch site goes too. Loading a save with a different tower moves it.

## 0.4.4 - 2026-12-28
- **Boxes in the window fold away.** Click a box's heading, or the coloured bar beside it, to fold the box down to its heading. Click again to open it. A folded box shows a + and a wider bar. Folded boxes stay folded, saved with the game, and are known by the part of the heading before any colon, so "Elevator base survey: Kerbin" stays folded for every world.
- **The tower's far-away lines are darker.** They are unlit, so they came out brighter than the shaded lattice. They are now a mid grey that sits with it.

## 0.4.3 - 2026-12-28
- **Fixed: black-and-orange hazard bands floating beside the tower.** They are meant to wrap each leg halfway up every bay. A bug in the model builder turned their position as well as the bands themselves, so each was put at twice its angle round the tower, out in mid-air. The same bug had scattered the lift house's walls and corner posts, the lift deck's guide shoes, the guide rail brackets, the strips on the elevator's tail weight and a few small marks on the cable cask. All are now where they belong.

## 0.4.2 - 2026-12-28
- **The tower is solid.** Fly into it and you crash, as with any building. Every bay drawn has a frame you can hit, shaped like its legs, ring and braces. The lift shaft up the middle stays open, so ships riding the lift are clear. The deck on top is solid round the lift hole, and so are the lift house floor, the ground beams and the blocks under the legs. The clamps, the lift house walls and the power plant are not solid yet, so ships wider than the lift deck can stand among them.
- **The lattice fades in** over the last quarter of the distance where it starts being drawn, instead of popping in.
- **The lift house is joined to the legs.** Six beams run along the ground from the lift house out to the legs. Before, it sat alone in the middle of a frame up to 360 m across and looked like something left floating.
- **No buried legs.** The tower now stands at the height of the highest ground under the lift house or any leg. Where the ground is lower, blocks are stacked down to it, under the lift house too.

## 0.4.1 - 2026-12-28
- **Tower sites are marked.** Each possible site gets a waypoint on the map and the navball, plus, in flight, a beam of light, a circle the size of the tower's foot, and a label with its height to build and distance. A tower being built is marked the same way, with a landing circle and how tall it stands so far. This works in sandbox as well as career.
- **The tower is on the skyline at the Space Center.** It was only drawn in flight. It is now drawn from the Space Center's camera too.
- **The lattice and the far-away lines now match.** Before, the full lattice was drawn for 1.5 km above and below the camera and thin lines everywhere else, so from the ground the tower was half lattice, half lines. Now each bay is drawn in full while it is close enough for its legs to show, and further off the lines are the same width on screen as the real legs. The change from one to the other happens where they look alike.

## 0.4.0 - 2026-12-27
**New: the space tower.** Start a new save: the contract steps are renumbered.
- **Three new contracts come first**, once you have reached orbit. Choose a tower site, build the tower, then ride up and launch from its pad into orbit. The Mun survey now comes fourth, still once you have been to the Mun and back. Station parts canisters unlock with the first tower contract.
- **Site survey near the Space Center.** No scanner needed: the window finds three flat places within 150 km. They are the best trade between height and distance, the highest, and the nearest. The top deck is always 20 km above sea level, so higher ground means less tower to build. You can also put the tower wherever your ship is landed.
- **Built by delivery.** 8 t for the foot, 4 t for the power plant, then 2.5 t for every kilometre of tower, unloaded from canisters as at the launch stations. The lattice rises with every load.
- **The look.** A hexagonal lattice of white legs with orange cross-bracing, tapering from about 180 m across at the foot to 40 m at the top. It is made of bays, each a scaled copy of the one above. The bays near the camera are drawn in full. The whole height is drawn as six thin legs that stay visible far away, so it shows as a needle from the Space Center.
- **The lift and the pad.** The lift carries a landed ship up the middle at up to 250 m/s, and time warp is fine. At the top the clamps hold the ship off rails until its engines make more thrust than it weighs, then let go: just stage. The pad also has buttons to release the clamps by hand or ride back down. A ride in progress is saved with the game.
- Changed: the ship check in the editor starts on the Station parts job during the tower contracts.
- Removed: the code that renumbered contracts from older saves. Saves are not kept compatible during the alpha.

## 0.3.35 - 2026-12-23
- **Counterweight posts line up with radial parts.** It now has 12 orange posts, 30° apart and square to the part's axes, where before it had 6 at an odd angle. Radial decouplers and other radial parts placed with angle snap on (C in the editor), in 2, 3, 4, 6 or 12× symmetry, now land on a post.

## 0.3.34 - 2026-12-23
- **Fixed: "Shortcut: go there" from orbit sent the ship in red hot.** Above about 750 m/s KSP moves the world past the ship instead of moving the ship, and it remembers that speed. After a teleport from orbit to the ground, the remembered speed was still there when the ship came off rails, so it hit the air at orbital speed. Every teleport now zeroes the remembered speed. This covers the shortcuts, letting go of the elevator and the ride itself.
- **Backstop for the same problem:** the tether that lowers a teleported ship now takes out any stray speed on its first step, instead of easing it off over many steps. If it ever has to, it says how fast the ship was going.

## 0.3.33 - 2026-12-22
- **Picked base sites stand out.** Pick a site from the elevator base survey and its button, its details and the build button now sit together inside one outline. **Build the elevator base here** is now a solid green button with dark bold lettering, so it no longer looks like another site in the list.

## 0.3.32 - 2026-12-22
- Fixed: on the Mun, the elevator base survey drew Kerbin's equator map. The map panel itself now checks where you are: in flight it only draws the map of the world your ship is at. For any other world it shows the percentage mapped and says the map will show when you get there. This covers every panel that draws a map, not just the two that have gone wrong so far.

## 0.3.31 - 2026-12-22
- **The elevator has a top.** A terminal now sits where the cable passes through stationary orbit, just above where the climber stops, with guide rails the climber docks into. A counterweight hangs at the far end of the cable. Both show once the cable is up.
- **The cable shows along its whole length.** Before, it was only drawn within 150 km of the base, so at the top there was nothing to see. It now shows wherever you are near it.
- **No more triangles on the cable.** The ribbons used to be lines turned to face the camera, which twist into wedges when seen along their length. Each ribbon is now a fixed cross of two thin strips, and fades out where it is cut off above and below you instead of ending in a hard edge.

## 0.3.30 - 2026-12-22
- **The old survey lines are gone.** The scanner draws nothing in the flight view any more. On the map, the same see-through triangle shows what it is seeing: north and south of the ship when mapping from orbit, and either side of its track on a close survey pass.
- **The close survey limit is measured from the ground**, not sea level. Under 15 km above the ground it surveys the marked lines; higher up it maps. A message says when it switches between the two.
- **The survey contract hint is honest.** Before you have been to the Mun and back, the window says the contract comes after that trip, instead of telling you to accept a contract that isn't on offer.
- **No Mun map while you are at Kerbin.** Away from the Mun, the launch site survey just says where sites are found, how much is mapped and how far each site has got. The map itself shows when you get there.

## 0.3.29 - 2026-12-22
- Fixed: on the map view in any ship other than a counterweight, the counterweight slot box crashed. After a few tries the mod switched its elevator markers off for the rest of the session, taking the base beacons with them. The box now sizes itself from the settings when you are not flying a counterweight. A new test draws it in an ordinary ship.

## 0.3.28 - 2026-12-22
- **Fixed a lock-up.** Since 0.3.23, saving the game crashed inside the mod, because the map code used a call that exists in newer .NET but not in the version KSP runs. KSP saves before switching ships and before changing scene, so those stopped working: Tracking Station, Space Center and Quit to Menu did nothing.
- **The mod is now built against the .NET Framework 4.7.2 reference libraries** (in tools/netref, MIT licensed, from mono/reference-assemblies), which match KSP. A call KSP doesn't have now fails the build instead of the game.
- **Saving and loading are guarded.** Each part of the mod's saved data is written on its own. If one part ever fails, it is logged and skipped, and KSP can still save, switch ships and change scene.

## 0.3.27 - 2026-12-22
- Fixed: mapping Kerbin while the Mun launch site survey was open showed the Mun's empty map, and hid the Kerbin map being filled in. The survey panel now only draws a world's map while you are at that world. Elsewhere it gives just the percentage mapped, and the map of the world you are mapping shows as normal.

## 0.3.26 - 2026-12-22
- Site labels give the straight-line distance to the site, so from high overhead they no longer read 0.0 km. Over the landing circle they say just "In range", and add "land here" only below 20 km.
- The log now records where the mod's DLL was loaded from and when it was built, next to the version, so an old copy left in GameData is easy to spot.

## 0.3.25 - 2026-12-22
- **A targetable beacon now marks the counterweight slot.** While an elevator base waits for its cable, a small beacon vessel, "Counterweight slot: <base>", sits in the exact stationary orbit over it.
  - Set it as your target and KSP shows the closest approach, distance and relative speed, which is what you need to phase into the slot.
  - It packs itself away when a counterweight comes within 2 km at under 10 m/s.
  - It comes back if the counterweight wanders more than 50 km off.
  - It is removed for good once the cable is lowered.
  - It is spawned and removed with the same KSP calls Contract Configurator uses.

## 0.3.24 - 2026-12-22
- **Old site markers are cleared.** KSP keeps waypoints in the save, so markers from an earlier scene could come back and pile up. Leftover markers of the mod's own are now taken down whenever it places its markers.
- **The counterweight slot is always on the map.** It now shows whenever a base on that world is waiting for its cable, whatever ship you are flying, with its height and the base it belongs to. Flying a counterweight, you still also get the ring in flight and the live numbers.
- **The base panel shows at any height while the base is unfinished.** It lists each step: parts, cable wound on a counterweight, counterweight in the slot, cable lowered, operators. A "Next:" line says what to do.
- **New sandbox and test-mode shortcuts:** lower the cable now without a counterweight, finish lowering it now, and move the operators in now.

## 0.3.23 - 2026-12-22
- Fixed: maps made from orbit were lost on scene changes and reloads. A well-mapped stretch was saved as text containing "//", which KSP reads as the start of a comment, so the rest of the line was dropped and the map could not be read back at all. Maps are now saved without slashes. A map cut short by an older version keeps the part before the cut, but you will need to map the rest again.

## 0.3.22 - 2026-12-22
- The climber now stays below the speed of sound inside an atmosphere, at 250 m/s (the new climbSpeedInAir setting).
  - Coming down, it brakes on the way so it enters the air at that speed.
  - Going up, it holds that speed until it leaves the air, then speeds up to 1 km/s.
  - This should stop the screen flashing on the way down. It came from KSP's re-entry glow flickering on and off around a ship moving at Mach 3 through the air.
  - A full climb at Kerbin now takes about 54 minutes of game time instead of 51.

## 0.3.21 - 2026-12-22
- Time warp on the climb now eases down near the stop instead of dropping to normal 90 seconds of game time out. It always allows the highest rate that leaves about six real seconds of ride, so it steps down through 100×, 50×, 10× and 5×, and only reaches normal speed in the last few seconds. This also works with physics warp low down.

## 0.3.20 - 2026-12-22
- Fixed: the cable ribbons showed wedge and triangle shapes near the climber. Each ribbon was one 120 km line passing right by the camera, and Unity turned it to face the camera using only its far-off ends. Each ribbon is now made of short pieces, a few metres long next to the camera and growing longer with distance.

## 0.3.19 - 2026-12-22
- Fixed: the climber shook more and more the higher it went. It was positioned from the base on the ground in single precision, which at thousands of kilometres up is good to only about a quarter of a metre. It is now placed directly in the world under the ship each frame, where the numbers near the camera are small and precise.

## 0.3.18 - 2026-12-22
- Fixed: above 50× time warp, the ship appeared to slip off the climber deck. The ship moves kilometres each physics step at that speed, and the climber was drawn where the climb said it should be, not where KSP draws the ship in that frame. The climber now sits under the ship as it is drawn each frame. The ride itself was never off; only the picture was.

## 0.3.17 - 2026-12-22
- Fixed: the elevator base's "Shortcut: build it all now" also lowered the cable and moved the crew in, which opened the elevator without any counterweight. It is now "Shortcut: deliver all the base parts now" and only builds the base. The cable still has to come down from a counterweight in the slot with its cable wound on, and the crew still have to move in. The counterweight's own shortcuts (put me in the slot, wind the cable on) are unchanged.

## 0.3.16 - 2026-12-22
- **The western annex is chosen by following the land.** The search walks west from the Space Center until it reaches the sea; rivers and lakes don't stop it. It finds the highest ridge on the way (the mountains), then picks the flattest spot just past it, as close behind the ridge as the ground allows, on the Space Center's own land. It no longer ends up hundreds of kilometres away across the water.
- **Bases on Kerbin now need to be at least 50 km from the Space Center**, down from 150 km, so the annex can sit just over the mountains. This is the elevatorBaseMinKmFromSpaceCenter setting.
- If you already chose the old annex, remove that base (the shortcut button with testMode on) and press Find base sites again to get the new one.

## 0.3.15 - 2026-12-22
- On Kerbin, elevator bases must be at least 150 km from the Space Center. The rule covers the "Put the base where this ship is" button (hidden near the Space Center, with a note saying why), the sites found from orbital maps, and choosing a site. Change the distance with the new elevatorBaseMinKmFromSpaceCenter setting.
- A base already chosen closer than that is kept.

## 0.3.14 - 2026-12-22
- The cable cask has a real size 1 docking port built into its top, so it docks with any Clamp-O-Tron without an extra part. It can't be staged, and it is blocked if something is attached to the top in the VAB, like a stock port. A claw still works too.

## 0.3.13 - 2026-12-22
- The cable cask no longer has a plate on top that looked like a docking port but wasn't one. Its top is now a plain cap with a size-1 attach point: put a stock Clamp-O-Tron on it in the VAB to dock with it, or grab it with a claw.

## 0.3.12 - 2026-12-22
- The Space Center annex is now the **western annex**: the flattest dry ground 150 to 330 km west of the Space Center, out towards the mountains, picked near 220 km where possible. It is still known without mapping, but the station parts now have to be flown there instead of driven across the grass.
- If you already chose the old annex, its base stays where it is. To use the new one, remove that base (the shortcut button in sandbox, or with testMode on) and search again.

## 0.3.11 - 2026-12-22
- **Munar cable now goes on the counterweight, not the base**, since that is where the cable comes down from. Catch the casks with the counterweight, or dock a ship carrying them to it, then press "Wind cable onto the counterweight". It needs 10 t wound on before LOWER THE CABLE.
- The cable is kept track of per counterweight, so counterweights launched before this version can take it too.
- The cable goal moved from the base delivery contract to the "Hang the cable" contract. The base needs station parts only again.

## 0.3.10 - 2026-12-22
- **Munar cable.** Each elevator base now also needs 10 t of cable, and only a launch station on the Mun can make it.
  - An open station spins 5 t every six hours, up to 20 t in store.
  - Fill the new MC-2 Cable Cask (2 t, size 1, Utility tab) at the station, either landed inside the circle or on the sled.
  - Fire the casks into Kerbin orbit with no burn. The new "Set for an orbit of Kerbin, to catch later" button picks a speed that leaves them on a long eccentric orbit with its low point about 100 km up.
  - Catch them with a docking port or a claw, and unload them at the base.
- The cable cask unlocks with the counterweight, from the elevator feasibility contract. The base delivery contract has a fourth goal: 10 t of Munar cable.
- The rail's forecast now says when a shot stays in orbit of the parent world, and gives that orbit.
- Bases from earlier versions that already have their cable lowered are not affected.
- New settings: elevatorCableTonnes, cablePerSixHours, cableStockMax.

## 0.3.9 - 2026-12-22
- While the scanner is mapping from orbit, the window has a "Mapping from orbit" section with the map, how much is done, and how wide your strip is. It appears on any world, whether or not a survey is under way. If the survey panel is already showing the map, it is not shown twice.
- The window opens by itself the first time mapping starts in each flight. Close it and it stays closed until the next flight.

## 0.3.8 - 2026-12-22
- The survey scanner can go in action groups: toggle, switch on and switch off.
- Station parts canisters have an "Unload station parts" action too. It only does anything when you are landed at a station or elevator base that needs parts.

## 0.3.7 - 2026-12-22
- The flag now has no lettering: just the emblem, centred and larger. The agency logo in Mission Control keeps its name.

## 0.3.6 - 2026-12-22
- The Kerbal Megastructures logo is now also a flag, at 512 by 320. Pick it in the flag selector, for the whole game or for a single ship.

## 0.3.5 - 2026-12-22
- The mapping beam on the map is now a fixed, flat triangle: its top at the ship, and its bottom corners on the ground at the north and south edges of the strip being mapped. It is attached to the planet's map model, so it no longer turns to face the camera or lags behind when you move the view.

## 0.3.4 - 2026-12-22
- The orbital map in the window now fills the window's width, with crisp squares and no empty gap above it. For elevator bases it shows a zoomed strip 12° either side of the equator, where the bases can go, instead of the whole world with the equator as a thin line.

## 0.3.3 - 2026-12-22
- The survey scanner now draws its power steadily, every physics step, the way stock parts do, instead of taking it in a lump every half second. The rate (4 EC a second) is the same, and it scales properly with time warp.

## 0.3.2 - 2026-12-22
- Mapping from orbit no longer draws scanner lines in the flight view. On the map view it shows one filled, see-through cone from the ship down to the strip being mapped. Close passes look the same as before, and only in the flight view.

## 0.3.1 - 2026-12-22
- **Mapping from orbit.** The survey scanner now has an orbital mode. Switch it on in orbit, between the top of the air (or 15 km up) and three quarters of the world's radius, and it maps a strip under your path about 60% of your height wide on each side. The map is worked out from your orbit, so time warp leaves no gaps. It is saved with the game, and the window shows it as a picture that fills in, with the area that matters marked.
- **Site searches only look at mapped ground**, for both launch sites and elevator bases. You can search again whenever you have mapped more.
- **The survey contract** now starts with mapping half of the Mun's crater belt (45° north to 45° south) from orbit. The crater search starts by itself once that is done. From a 50 km inclined orbit that takes about 7 to 8 game hours, roughly half a minute at 1000× warp.
- **Close passes are shorter:** two thirds of a survey line is now enough, down from all of it.
- **Elevator bases:** the Space Center annex is still known from the start. Other sites on Kerbin, and any site on other worlds, need the equator mapped first, which one equatorial orbit does.
- **New settings:** mapStripPerAltitude, mapCoverageNeeded and lineCoverageNeeded.

## 0.3.0 - 2026-12-22
The space elevator, rebuilt to work like the mass driver: you choose a site, deliver the base, fly the counterweight into place and crew it, and then you actually ride the cable.
- **Choosing a base.** The survey desk marks three flat, dry spots on the equator, plus one a few kilometres from the Space Center on Kerbin. You can also put a base wherever you have landed within 2° of the equator.
- **Deliveries.** The base is built from station parts in canisters, like a launch station: an 8 t cable anchor, a 6 t climber garage and a 6 t power plant. Each part appears as it arrives.
- **Placing the counterweight.** It no longer snaps overhead from anywhere. Fly it into the slot above the base, within 1° of longitude and 1% of the altitude. The window shows your altitude, eccentricity, inclination, longitude offset, drift rate and how long until the slot comes round. The slot is a box on the map and a ring with a label in flight. Then lower the cable, which takes 20 minutes of game time.
- **Crew.** Two climber operators move in for good, like the station workers.
- **The ride.** The climber leaves through the garage roof with the klaxon going and speeds up to 1 km/s. The full climb to stationary orbit is about 51 minutes of game time. Time warp up to 100× is allowed, and it drops back to normal before you arrive. You can change where it stops on the way, or press LET GO NOW to release with your climb speed, and the window shows the orbit you would get. Riding down brakes all the way into the garage.
- **Leaving mid-ride.** The ride is saved with the game and picks up where it would have got to when you come back.
- **New models:** anchor pad, climber garage with a sliding roof, roof leaves and the climber. The cable is drawn as two ribbons near the camera and a line on the map, and it visibly comes down while it is being lowered.
- **New sound:** the climber's drive hum, which rises in pitch with speed. The klaxon, doors and release clank are shared with the rail.
- **Where it works.** Elevators only work where stationary orbit is above the air, inside the gravity well and clear of moons. Kerbin, Minmus and Eve qualify. Duna does not, because of Ike.
- **Contracts.** The elevator is now four contracts instead of one, so there are nine in all. Saves and accepted contracts from 0.2 are renumbered automatically. An elevator already built in 0.2 becomes a finished base, and you carry on from the riding contract.
- **Retired:** the TA-1 tether anchor part. It is hidden in the editor, and ships that carry it still load.

## 0.2.28 - 2026-12-22
- Site search strongly prefers rails that don't drop on the way. The strict search rules out any dip deeper than 40 m (it was only marked down before), and the score now also counts total downhill (so a run of small dips adds up) and how high the rail rides above the ground.
- The search's last step checks its best few candidates per area at the 50 m spacing the station is built from, so narrow gullies the 150 m scan stepped over no longer slip through.
- Sites found on the loose reroll are now built from a 50 m survey on the same loose limits, instead of falling back to the rougher 150 m one.

## 0.2.27 - 2026-12-22
- Removed the capacitor charging whine: the banks are already charged, so the launch is now klaxon and doors, then the dump.

## 0.2.26 - 2026-12-22
- New capacitor dump: a lightning crack, a sub-bass slam, a flickering high-voltage arc buzz, the rail ringing like struck steel and a long rumble, in place of the zappy sweep.

## 0.2.25 - 2026-12-22
- Klaxon reworked again: an electronic 80s sci-fi buzzer (single rasping voice, ring-modulated, short hard blasts) instead of a horn.

## 0.2.24 - 2026-12-22
- New klaxon: one harsh, growling blast a second with a steel-room echo, instead of a two-tone siren. Door hydraulics turned down so it cuts through.

## 0.2.23 - 2026-12-22
- Launch sounds. While the hall doors open: an 80s airlock klaxon, hydraulics, and the capacitor banks charging up. On firing: the banks dump with a thump and a crack, and the linear motor howls up in pitch with your speed. At the rim: a clank as the sled lets go.
- All sounds are synthesised by `tools/sounds/make.py`, follow KSP's ship volume setting, and pause with the game.

## 0.2.22 - 2026-12-22
- Fixed: section markers, dividers and progress bars vanished after the first scene change. KSP was unloading their textures.
- In the VAB the contract is shown once, and the ship check's explanations are quieter grey notes so the OK and Need rows stand out.

## 0.2.21 - 2026-12-22
- The window is split into boxed sections, each with a coloured marker: blue for the programme, amber for stations and contracts, green for the ship check, orange for test tools.
- Label and value rows instead of sentences, progress bars for station deliveries and the ride, dividers, smaller grey notes, a big speed readout and a bigger FIRE button.
- The ship check ("what is it for?") only appears in the VAB and SPH.

## 0.2.20 - 2026-12-22
- The agency check is event-driven: it runs when a save's contracts load, when each new contract is offered, and once as each scene opens. No polling.

## 0.2.19 - 2026-12-22
- Stock contracts that still end up with the Kerbal Megastructures agency, such as rescues, are handed to a stock agency.

## 0.2.18 - 2026-12-22
- If the map search finds fewer than four sites, for example because craters already have stations, it rerolls with looser limits: shorter rails, gentler climbs and taller supports, first in the remaining craters and then on open ground near the equator. These spots score lower.

## 0.2.17 - 2026-12-22
- Contract goals only count what you do after the contract is offered. A reset, or a station you already had, no longer completes a contract on the spot. Contracts already accepted in older saves keep the old rules.
- The map search skips craters that already have a station, and anywhere within 5 km of one. Choosing a site removes any other surveyed spots in the same crater.
- Survey markers and the survey panel show during the survey contract even if you already have stations.

## 0.2.16 - 2026-12-21
- Fixed: a delivery contract from before 0.2.14 that completed in flight could skip progress ahead, usually to the space elevator.
- Test mode: the window at the Space Center can set contract progress to any step. Stations and surveys are kept.

## 0.2.15 - 2026-12-21
- Commissioning a station in career needs two station workers: tourist-type Kerbals who are flown out as passengers and move in for good. They leave the ship and the game when you press Commission, and are listed as the station's staff.
- The first two are hired when you accept the commissioning contract. More can be hired at the Space Center for 25,000 funds each.
- Workers have their own job, "Station Worker", shown in the crew lists. Any ordinary recruit KSP gives that job to is switched to pilot, engineer or scientist.
- Sandbox and science are unchanged: any two Kerbals will do and they stay aboard.

## 0.2.14 - 2026-12-21
- The three station deliveries are now one contract, "Some assembly required", with a goal each for the core, power plant and rail. Seven contracts in all instead of nine.
- Saves carry over. A core, power or rail contract you already had is withdrawn and the combined one offered, with anything already delivered counted.

## 0.2.13 - 2026-12-21
- README.txt in the mod folder, with install steps, settings and where to report problems.
- Megastructures.version file, so version checker mods such as KSP-AVC can spot updates.
- The DLL carries the version number (it said 0.0.0.0), and so do the window title and KSP.log.

## 0.2.12 - 2026-12-21
- The agency is now exclusive: stock contracts can no longer be handed to Kerbal Megastructures.

## 0.2.11 - 2026-12-21
- Our own agency, Kerbal Megastructures, with its own logo on every contract. Contracts already offered or accepted switch to it at the Space Center.
- All parts list it as their manufacturer.

## 0.2.10 - 2026-12-21
- Canisters have a right-click "Unload" button when they are inside the landing circle of a station that needs parts. It empties that canister; the window still unloads the whole ship. A Kerbal on foot beside the canister can use it too.
- Unloading tells you what the station needs next.

## 0.2.9 - 2026-12-21
- Stations can be found from the cockpit: a beam of light over the site, the 2.5 km landing circle drawn on the ground, and an on-screen marker with distance and bearing.
- Everything turns green once you are inside the circle.
- While surveying, unfinished survey lines are drawn on the ground too.
- "Site beacons" button in the window to switch them off.

## 0.2.8 - 2026-12-21
- Survey markers are cleared as soon as you choose a site. They come back only while you are surveying for another station.
- Stations have their own marker icon and colour, named "station site" while being built and "launch station" once open.

## 0.2.7 - 2026-12-21
- The toolbar button now works in the VAB and SPH. It shows the current contract and what each job needs, checked against the ship as you build it.
- For station deliveries it shows what each station still needs, how far your cargo goes and how many trips that makes.
- The same list is available at the Space Center for planning.

## 0.2.6 - 2026-12-21
- New part: GS-1 "Squint" Survey Scanner. Sites are now mapped by sweeping it along the rail's line, not by passing nearby.
- The terrain profile fills in as you scan. The rail and score appear once the whole line is mapped.
- Part-finished surveys are saved, and several passes add up.
- In career the scanner is lent out when you accept the survey contract.
- Scan width, ceiling and power are in Settings.cfg. Sites already surveyed stay surveyed.

## 0.2.5 - 2026-12-21
- Any number of launch stations, on the Mun and on any other airless world at least 50 km in radius. They need 5 km between them.
- The survey works wherever you are, and shots from worlds that orbit the Sun show the solar orbit you will end up in.
- The window lists the other stations on the same world.
- `testMode` in Settings.cfg: shortcut buttons in career, and the first contract without flying to the Mun.
- Saves from earlier versions keep their station.

## 0.2.4 - 2026-12-21
- The sled stays under the ship all the way up. It used to fall behind as speed rose.
- The camera no longer swings round part way along the rail. It holds your angle, stays above the ground, and goes back to normal ten seconds after launch.
- The sled waits at the rim for a moment after launch before returning.

## 0.2.3 - 2026-12-21
- Ships rest on the sled. Their real shape is measured, so they no longer hover above it.
- Ships are centred on the sled whichever part is the root.
- The sled is as long as the ship, with the blast plate behind the engines and not through them.

## 0.2.2 - 2026-12-21
- Launch hall over the start of the rail. Ships load inside, then the airlock doors open and they fire out.
- Station buildings sit close to the hall, on foundations that step down with the ground.
- Rail is lighter with more glowing strips. Tall supports are thicker and closer together.
- Fixed: the window vanished while dragging a slider.

## 0.2.1 - 2026-12-21
First changes from testing on the real Mun.
- The survey prefers sites near the equator. Others still appear, scored lower.
- Rails that drop back down on the way score much lower, so they should start on the crater floor and not on a ledge above it.
- Lumpy ground under the station lowers a site's score.
- Ships are set down on the flattest ground nearby, so they are less likely to slide.
- Floodlights over the station buildings.
- Sandbox button to remove the station and survey again.

## 0.2.0 - 2026-12-21
- Mun launch station: crater survey, delivery missions, and a rail up the crater wall that fires ships off the rim.
- Station parts canisters in two sizes.
- Nine contracts in place of six. Saves from 0.1.0 carry over.
- All models redone with stock-style textures.
- The original mass driver is now the portable version.

## 0.1.0 - 2026-12-21
- First build: mass driver, space elevator and orbital ring, with six contracts.
