# Principle: what each test tier is for

neradio's tests split by what they need to be true to run, not by which project they cover. Put a
test in the wrong tier and it either can't prove what it claims, or it's slow and fragile for no
gain. Adapted from [GT4's principle](https://github.com/gasizdat/GT4/blob/master/doc/dev/principles/testing-strategy.md).

## The tiers

**Unit tests** (`Neradio.Core.Tests`): no MAUI, no device, no network. They run wherever
`dotnet test` runs, CI included, and they're the tier for logic: the player's rounds and waits,
title rules, playlist parsing, the sleep timer, ICY and HLS reading. They use:
- the fake engine behind the engine seam;
- `FakeTimeProvider` from `Microsoft.Extensions.TimeProvider.Testing`, so waits take no real time;
- a fake `HttpMessageHandler` that serves stream data the tests build, so connections are tested
  without the network.

**Component tests** (`Neradio.UI.Tests`): the Razor components rendered with bUnit, against fake
services. No device and no WebView. The tier for what a screen shows and what a tap does.

**Engine tests** (`Neradio.Engine.Bass.Tests`): the BASS adapter on real BASS, on Windows only, CI
included. No device, no network and no sound card: the engine starts on BASS's "no sound" device,
and the tests pull audio from its mixer as fast as BASS mixes it, so a minute of audio takes no
minute. The tier for what the adapter promises behind the engine seam: which formats decode, the
start level, the switch from one stream to the next, the crossfade, rebuffering after a stall,
decoding progress, unsupported data, Ogg titles and the buffer's limit. They play short test audio made for them, committed with the command
that made it. The adapter's Android side needs a device, so the app tests reach it on the phone.

**App tests** (`Neradio.App.Tests`): the built debug app, driven from the PC on Windows and on the
Galaxy A73. The tier for what only the whole app shows: the screens in both layouts, Android's
Back, the pickers, the media controls and the notification, the switch, the rebuffer and another
app's prompt as they sound, and what's kept across a restart or an update. They take the PC's sound
and the phone's screen for minutes, so they run only when the run asks for them, for Windows, the
phone or both. They:
- never touch the user's own data: each run starts the app on a data folder and a station list of
  its own, through launch options that only debug builds have;
- play local test streams served from the PC, which the phone reaches through adb, never real
  stations, so they need no internet and never the phone's mobile data;
- hear the sound on Windows through the app's audio session, and on the phone through the level
  the engine mixes, which the debug build reports: on the phone they prove the mix, not the
  speaker;
- leave each device as they found it: its rotation, its volume and the data they seeded.

**Hand checks** on a real phone and on Windows: what no test can reach. Real stations and formats
in the wild, the sound from the device's own output, calls, a Bluetooth headset's buttons, network
switches the phone can't make by itself, such as Wi-Fi to cellular, and whether a screen looks like
the concept demo, in the screenshots the app tests save. An emulator can fake a call and deep sleep,
but not real network switches, Bluetooth or a phone maker's battery saver.

## Rules

**Match the tier to what the test needs, not to where the code lives.** Logic that sits in the app
project but needs no device belongs in a unit test; move it down a layer if it can't be reached
from one.

**Pin each scenario and each prevented regression,** including assertions that something must not
happen, such as no retry after the user stops. Each OpenSpec scenario a change implements gets a
test that mirrors its WHEN/THEN, or a hand check where no test can reach it.

**A test that can't run on a machine is skipped, never passed.** If an engine test needs a part
of Windows that a machine lacks, such as Media Foundation's AAC decoder on a server image, it's
reported as skipped with the reason, so CI's summary shows what didn't run. An app test is skipped
when the run didn't ask for its platform, or when there's no phone, no built app or no sound device.

**Run the canonical entry point,** the one CI runs, not an ad-hoc subset: the affected test classes
first while working, then the whole suite before calling anything done.

**An implementation PR runs the app tests on both platforms,** as CI can't, and lists their
results with the hand checks it ran or left for later.

## Non-goals

- Not a how-to-run reference: the commands live with the code and in CI.
- Not a test inventory: the solution is the live list of test projects.
