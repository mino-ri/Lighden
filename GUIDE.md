# Lighden User Guide

[日本語](./GUIDE-ja.md) | English

## What Is an Additive Synthesizer?

Additive synthesis builds a sound by adding many sine waves together.
Instead of carving a harmonically rich waveform with a filter, as subtractive synthesis does, you shape the timbre by setting the level of each harmonic directly.

Lighden builds its sound from sine waves (partials) at the 1st to 256th harmonics of the fundamental, each with its own level.
The core ideas are:

- Two spectra, **A** and **B**, with an envelope that changes their mix ratio over time
- A **filter** on the partial levels, set separately for each spectrum
- A **tuning** (`.tun` / `.scl` file) for each MIDI channel, for playing microtonal music

## The Whole Screen

![The whole screen](./Lighden.View.SnapshotTest/Snapshots/Guide/Overview.png)

The screen has three parts:

- **Top**: viewing and editing spectra (`monitor` / `A` / `B` / `tuning` tabs)
- **Middle**: editing the envelope (`level` / `A / B` / `pitch` tabs and the loop type on the right)
- **Bottom**: knobs for global parameters

### Common Controls

- Drag knobs and sliders up and down or left and right, or use the mouse wheel
- Double-click to reset to the default value

## Top: Spectra

### monitor Tab

![monitor tab](./Lighden.View.SnapshotTest/Snapshots/Guide/Monitor.png)

Shows the spectrum actually sounding for the most recent note.
It reflects the envelope, the mix ratio and the filters.
It does not reflect level changes from expression, volume, velocity, pan and stereo, nor pitch changes.

### A / B Tabs

A and B have the same layout, and each has its own spectrum and filter.
Switch views with `template` / `partial` / `filter` on the right.

#### template

![template](./Lighden.View.SnapshotTest/Snapshots/Guide/Template.png)

Sets the partial levels of the whole spectrum from the template type and four parameters.
Every time you turn a template knob, the levels of all partials are overwritten.

##### Common parameters

- **ratio1**: the pitch of the fundamental, as a multiple of the original fundamental
- **color**: the tilt of the whole spectrum. Adjusts the brightness of the timbre

##### Harmonics / Octaves / Primes

These split the partials into two groups, and **amount** changes the mix between them.

- **ratio2**: how the partials are grouped
  - **Harmonics**: harmonics at multiples of ratio2, and the rest
  - **Octaves**: harmonics at powers of ratio2 (1, r, r², ...), and the rest
  - **Primes**: harmonics at ratio2 × a prime, and the rest
- **amount**: the mix between the two groups

##### Pulse

Simulates a pulse wave.

- **ratio2**: the pulse width
- **amount**: fine adjustment of the pulse width

##### FM

Simulates FM between two sine waves.

- **ratio2**: the modulator frequency ratio (not affected by ratio1)
- **amount**: the modulation depth

##### Random

Sets the partial levels randomly.

- **ratio2**: the kind of randomness
- **amount**: the amount of scattering

#### partial

![partial](./Lighden.View.SnapshotTest/Snapshots/Guide/Partial.png)

Adjusts the levels of the 256 partials individually.
Double-click to reset all partials to their default (a sawtooth wave).

#### filter

![filter](./Lighden.View.SnapshotTest/Snapshots/Guide/Filter.png)

A filter that acts on the partial levels. The cutoff is set relative to the fundamental (+0 to +8 octaves) and follows the pitch.
The pale bars are the levels before filtering, and the gray line shows the filter response.

- **◆ (cutoff)**: drag left and right to move the cutoff, up and down to change the attenuation. The lower it is, the more strongly ◁ and ▷ attenuate
- **◁ (low side)**: how steeply the low range is attenuated. The closer to ◆, the steeper
- **▷ (high side)**: how steeply the high range is attenuated. The closer to ◆, the steeper

Using only ◁ acts like a high-pass filter, only ▷ like a low-pass filter, and both like a band-pass filter.
When both ◁ and ▷ are 0 (the default), the levels do not change.

The filter settings of A and B are interpolated according to the mix ratio of A and B.

### tuning Tab

![tuning tab](./Lighden.View.SnapshotTest/Snapshots/Guide/Tuning.png)

Sets a tuning for each MIDI channel 1–16.
Drag and drop an AnaMark `.tun` file or a Scala `.scl` file onto a channel's slot to replace the pitches of notes played on that channel.
A configured slot changes its look; double-click it to return to 12-tone equal temperament.

- For `.tun` files, the `[Tuning]` and `[Exact Tuning]` sections are supported (`[Exact Tuning]` wins if both exist)
- For `.tun` files, `[Functional Tuning]` is not supported
- For `.tun` files with multiple scales, only the first scale is loaded
- For `.scl` files, degree 0 of the scale is mapped to MIDI note 60 (middle C, unchanged pitch), and each key advances the scale by one degree

#### MPE Mode

Turn on `MpeMode` in the host's parameter list to play with an MPE (MIDI Polyphonic Expression) controller. It is not meant to be switched while playing.

- Channel 1 is the master channel, and channels 2–16 are member channels
- The tuning of channel 1 applies to all channels (the settings of channels 2–16 are not used)
- Pitch bend on a member channel affects only the notes on that channel (±48 semitones); pitch bend on the master channel affects all notes (±2 semitones)
- Channel pressure and CC 74 are not supported
- The modulation wheel, CC 10 and CC 11 affect the whole sound, whichever channel they arrive on

## Middle: Envelope

Lighden's envelope is a standard ADSR envelope with an added loop, which allows LFO-like modulation.

The envelope shares one time axis and changes the level, the mix ratio of A and B, and the pitch.
The value of the selected tab is drawn solid and the others are drawn faintly.

The time axis has four segments:

| Segment | Description |
|---|---|
| Attack | From note-on to the first point |
| Decay | To the second point (sustain) |
| Loop | The gray area. Moves to the third point (loop); what happens next depends on the loop type |
| Release | From note-off to the last point |

Drag the **▲** marks below the graph left and right to change the length of each segment (about 1 ms to 10 s).
Horizontal distance is proportional to the logarithm of the time.

While a note is being played, an arrow above the graph shows the playback position.
Note-off is accepted in any segment and moves to the release from the current value.

### level Tab

![level tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopeLevel.png)

The amplitude envelope. Drag each point up and down to change its value.
The start and end are always 0.

### A / B Tab

![A / B tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopeBalance.png)

The mix ratio of A and B: only A at the top, only B at the bottom.

The buttons below the graph enable or disable each point.
A disabled point takes the value of the previous point. The start point on the left is always enabled.

If the release point is disabled, the value does not move toward it after note-off; the loop continues while only the level decays.

### pitch Tab

![pitch tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopePitch.png)

The pitch offset (±64 semitones). Enabling points and the release behavior work the same as in the A / B tab.

### Loop Type

The buttons to the right of the envelope select how the loop segment (the gray area) behaves.
From top to bottom:

| Type | Behavior |
|---|---|
| One-way | Moves through the loop segment once and holds the value at its end |
| Loop | On reaching the end of the loop segment, jumps back to its start and repeats (sawtooth-like) |
| Back and forth | Moves linearly back and forth across the loop segment (triangle-like) |
| Back and forth, sine | Like back and forth, but turns around smoothly at both ends (sine-like) |

The loop type is shared by level, A / B and pitch.
For example, separating the sustain and loop points in A / B makes a timbre whose mix ratio sways back and forth, and doing the same in pitch gives a trill-like effect.

## Bottom: Global Parameters

![Bottom knobs](./Lighden.View.SnapshotTest/Snapshots/Guide/Knobs.png)

| Knob | Description |
|---|---|
| poly / mono / glide | Polyphonic (8 voices) at the minimum; monophonic otherwise. At 0 the pitch changes instantly; above 0 it glides (slower for larger values, up to about 1 second). In monophonic mode, playing legato does not restart the envelope |
| vib.width | Vibrato depth (up to ±1 semitone). Controlled by the modulation wheel |
| vib.rate | Vibrato rate (0–32 Hz) |
| stereo | Spreads partials to the left and right. Higher partials spread wider, and the fundamental stays in the center |
| octave | Transposition in octaves (±8) |
| pan | Overall panning. Controlled by MIDI CC 10 |
| expression | A level multiplier. Controlled by MIDI CC 11 |
| volume | Master volume |

The pitch bend range is ±1 octave (except in [MPE mode](#mpe-mode)).

## If a problem occurs

Please use the link below to describe the issue and attaching `%Temp%\lighden.txt`.
(This file does not contain any personal information.)

https://github.com/mino-ri/Lighden/issues/new
