# Roadmap

What Kerbal Megastructures has, and what is still to come. Ideas welcome: open an issue.

**Alpha: saves are not kept compatible.** Contract stages get renumbered and data changes shape whenever the design calls for it. Start a new save after updating.

## Career order
Contracts come in lines, each opened by a trip, and the lines run side by side. Each world gives a material that makes the next structure possible: Kerbin's super alloy builds tall, the Mun's cable hangs the elevator, Minmus's magnets float the loop's rotor and the ring. Every structure has one contract that says where the first one goes; after that you can build more anywhere they fit, and the company offers special jobs (the Duna-Ike cable).

| Version | Opened by | Megastructure | Status |
|---------|-----------|---------------|--------|
| 0.4.x | The start of a career (prospecting) | **Space tower**, then the launch rail | Done (0.4.31): any number, on any world, checked in game |
| 0.2.x | Coming home from the Mun | **Mun mass driver** (near side, makes cable) | Done |
| 0.5.x | The Mun station's first throw | **Skyhook**: a spinning tether of Munar cable in low orbit, the tech demonstration for the elevator | First build (0.5.0): hub, cable, catch from the tower top, ride, boost contract |
| 0.3.x | The skyhook | **Space elevator** | Works, needs a career playthrough and polish |
| 0.6.x | Coming home from Minmus | **Minmus magnet works** (with its own mass driver), then the **launch loop** | Magnet works built (0.6.0), station-fired casks in three sizes (0.6.1). Launch loop structure (0.6.3): line, two stations, rotor, spin-up. The ride is next |
| — | The Minmus magnet works | **Mass catcher**: magnets brake what any mass driver fires into a catch; a side line like the launch rail | To come |
| 0.7.x | The elevator and the loop | **Orbital ring**, any number at different heights | Prototype |
| — | A finished elevator | **Asteroid at the top**: an upgrade, as the launch rail is for the tower | Later |
| — | Later stages | Duna-Ike cable, Jool's moons, towers and stations on every world | Later |

1. **Space tower.** A compression tower about 20 km tall, built up from the ground from delivered segments. **Look: chosen.** A hexagonal lattice of white legs with orange cross-bracing, tapering from about 400 m across at the foot to 40 m at the top. Each delivery adds a 20 m bay, so you watch it grow. A lit lift shaft runs up the middle, and red warning lights mark its height. On top: a hex pad with clamps, where the lift lands your ship (stage 1). Upgrade, as a side contract: "the launch rail", a rail straight up the east face that swings out near the top and throws the ship east, climbing at 60°. The survey favours high, flat ground near the equator, close to the Space Center. Concept render: [docs/concepts/tower_lattice_vs_sleek.png](docs/concepts/tower_lattice_vs_sleek.png). Launching from its top skips a lot of the climb through the air. It is the mod's first hook: the survey-then-deliver loop on Kerbin, before anyone has been to the Mun.
2. **Mun mass driver.** Site surveys, a station and rail built from deliveries, and launches off the crater wall. It is where Munar cable comes from.
3. **Skyhook / rotovator.** A spinning tether a few hundred kilometres long in low Kerbin orbit, made of Munar cable. Its tip dips down slower than orbital speed: you meet it, it grabs you, and it flings you higher. The grab window is generous, so this is not a precision wall. Every catch costs it height. Until the mass catcher exists, it gets that back from its own engines, slowly.
4. **Space elevator.** The same cable, ten times longer, hanging from stationary orbit: an orbital survey, a base, a counterweight placed in its slot, and the climb. Every step works, but it is rough and needs a full career playthrough and polish.
5. **Mass catcher.** A magnetic station, built with Minmus magnets, that catches what any mass driver fires, turning the Mun into a supply line to Kerbin orbit. Caught freight also tops up the skyhook's height.
6. **Launch loop** (asked for by players). A mass driver held above the air: an iron rotor of Minmus magnets in a sheath, running east along the equator about 75 km up, held aloft by its own speed. On Kerbin it is about 150 to 250 km long. Two end stations are built from deliveries, the west one with its own lift up to the track; the rotor is filled with magnets carried or fired from Minmus, then spun up, and the track rises. Ships ride the lift up and are thrown along the top to orbital speed.
7. **Orbital ring.** A ring in low orbit spinning faster than orbital speed, with lifts hanging down to the ground. It is built from the tonnage the elevator and the catcher deliver.

8. **Asteroid at the top of the elevator.** An upgrade for a finished elevator: grab an asteroid with the Klaw and park it at the top of the elevator, out past stationary orbit, where the counterweight sits. It becomes the counterweight, or adds to it, and turns the top into a fuel stop: ore mined from the rock, refined into fuel for ships that ride up the cable. And it looks good: a mountain hanging off the end of the cable.

## Known issues
- The tower is not yet one of the game's own launch sites in Making History's list: [issue #1](https://github.com/twitchigames/KerbalMegastructures/issues/1). Launching from the tower works through the Megastructures window instead.

## Maybe later
- Elevators on other worlds (Minmus, Duna, Laythe).
- Tethered ring (Phil Swan): a ring held up in the high atmosphere by tethers, with a maglev launcher along it.
- StarTram: a vacuum-tube end section that lifts the mass driver's exit out of the thick air.
- Beamed-power launch from a ground laser station.
- Space fountain.
- Rotating habitats as a place to deliver everything to.

## Inspiration
Isaac Arthur's *Science & Futurism* Megastructures and Upward Bound series; Paul Birch's orbital ring papers; Keith Lofstrom's launch loop; Hans Moravec's skyhook; Gerard O'Neill's mass driver and mass catcher.
