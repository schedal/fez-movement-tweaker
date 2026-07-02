# MovementTweaker — a FEZ mod for HAT

Live-tune two of FEZ's movement feels while playing, using the number keys (all
unbound in stock FEZ):

| Key | Effect |
|-----|--------|
| **1** | decrease air control (left/right steering while airborne) |
| **2** | increase air control |
| **3** | decrease horizontal acceleration |
| **4** | increase horizontal acceleration |

Both dials start at **1.0× = stock**. Air control changes in ±0.5× steps, acceleration in ±0.25× steps.
Changes are logged to the console (`[MovementTweaker] air control x… | acceleration x…`).

It's a single `GameComponent` and uses only the game's public APIs / services — no game files are patched.

## How it works

- **Air control** — FEZ's `Fall.Act` nudges your horizontal velocity in the air by a small hardcoded
  factor. That factor is a compiled-in constant, so instead of editing it the mod re-applies the *same*
  velocity formula each frame scaled by `(multiplier − 1)`, making the net air control `stock × multiplier`.
- **Acceleration** — `WalkRun.MovementHelper.WalkAcceleration` / `RunAcceleration` are public settable
  properties, so the mod just writes `stock × multiplier` into them.

## Requirements

- FEZ (the current Steam/FNA build).
- [HAT mod loader](https://github.com/FEZModding/HAT) installed into your FEZ (run `HATinstaller-win-x64.exe`; it auto-detects Steam).
- To build from source: the [.NET SDK](https://dotnet.microsoft.com/download) (any recent version). Visual Studio is **not** required.

> **Platform note:** HAT's runtime hooks rely on MonoMod.RuntimeDetour, which does not currently work on
> **Apple-Silicon macOS** (the bundled MonoMod can't patch code memory under arm64's W^X protection). Build
> and run this on **Windows** (or Linux). See the bottom of this file for details.

## Build (Windows)

```bat
git clone https://github.com/schedal/fez-movement-tweaker.git
cd fez-movement-tweaker
dotnet build -c Release
```

If your FEZ isn't at the default `C:\Program Files (x86)\Steam\steamapps\common\FEZ`, pass its path
(the folder containing `FEZ.exe`):

```bat
dotnet build -c Release -p:FezDir="D:\SteamLibrary\steamapps\common\FEZ"
```

The build drops a ready-to-install mod folder in `bin\Release\` (`MovementTweaker.dll` + `Metadata.xml`).

## Install

Copy the built files into a mod folder inside your FEZ install:

```
<FEZ>\Mods\MovementTweaker\MovementTweaker.dll
<FEZ>\Mods\MovementTweaker\Metadata.xml
```

Then launch the game through **`HAT.exe`** (not `FEZ.exe`). Load a save and try:

- Mash **2** in mid-jump → noticeably more air steering.
- Tap **3** a few times while running → reversing/reaching speed becomes gradual; **4** restores it.

## Build (macOS / Linux with Mono)

```sh
./build.sh "/path/to/FEZ"   # folder containing FEZ.exe; defaults to the mac Steam location
```

## Known caveats

- **Air speed is capped to your launch speed** by FEZ's `Fall.Act` (the `GroundedVelocity` clamp). Higher
  air control lets you reach/reverse toward that cap faster, but not exceed your ground speed.
- **Lowering acceleration also lowers top speed** — they're coupled through the game's friction
  (top speed ≈ acceleration ÷ friction). To decouple reversal snappiness from top speed you'd also tune
  `PhysicsManager`'s ground-friction value.

## Apple-Silicon macOS status

HAT installs fine, but on an M-series Mac the game's x86 Mono (via Rosetta) spins forever in the JIT when
HAT installs its detours, and native arm64 Mono then fails MonoMod's `mprotect` under arm64 W^X. So the mod
can't currently be tested on Apple Silicon — hence this repo, for building/testing on Windows.
