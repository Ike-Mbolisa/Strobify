# Strobify

Strobify is a flexible, simple DMX lighting controller for controlling DMX512 fixtures
(moving heads, pars, etc.) over a USB-to-DMX adapter. It's built for both beginners and
professionals, with support for fixture profiles, sequences/cues, head linking, and
sound-reactive lighting driven by live system audio.

## Features

- **Fixture profiles** — channel-mode based fixture definitions (e.g. Hydrabeam 400's 6ch,
  10ch, 19ch, 32ch, 56ch modes), including 16-bit (coarse/fine) pan/tilt and ratchet/option
  channels (show modes, colour macros, etc.)
- **Head linking** — mirror or invert movement across arbitrary subsets of a fixture's heads
- **Sequences** — capture channel snapshots as steps with fade/hold times, play back manually
  or auto-advance
- **Sound-reactive lighting** — listens to live system audio (WASAPI loopback via NAudio),
  extracts a bass envelope, and drives it into any patched channel in real time
- Swappable DMX transport layer (raw DMX512 timing vs. wrapped-packet adapters)

See [Documentation.md](Documentation.md) for the full development log, including hardware
debugging notes (RS-485/DMX timing, adapter quirks) and the reasoning behind various
design decisions.

## Project structure

| Project | Type | Description |
|---|---|---|
| `Strobify.Dmx` | Library | Shared DMX engine: transports, fixture profiles, sequencing, sound-reactive engine |
| `Strobify.Controller` | WPF app (Windows) | Main application UI — patching, sliders/knobs, sequences, sound-reactive panel |
| `Strobify.Console` | Console app | Console prototype/test harness for the DMX engine |
| `Strobify.Diagnostic` | Console app | Command-line diagnostic tool for testing/holding raw channel values |
| `Strobify.Listener` | Console app | Standalone listener utility |
| `Strobify.SoundReactive` | Console app | Console prototype for the sound-reactive engine |

## Requirements

- .NET 10 SDK
- Windows (required for `Strobify.Controller`, which uses WPF)
- A USB-to-DMX adapter (FTDI or Silicon Labs chipset)

## Building and running

```sh
dotnet build Strobify.slnx
```

To run the main controller app:

```sh
dotnet run --project src/Strobify.Controller
```

Other console tools (`Strobify.Console`, `Strobify.Diagnostic`, `Strobify.Listener`,
`Strobify.SoundReactive`) can be run the same way, substituting the project path.
