# Lighden User Guide

[日本語](./GUIDE-ja.md)

## What Is an Additive Synthesizer?

Additive synthesis builds a sound by adding many sine waves together.
Instead of carving a harmonically rich waveform with a filter, as subtractive synthesis does, you shape the timbre by setting the level of each harmonic directly.

Lighden sums 256 sine waves (partials) at integer multiples of the fundamental frequency.
The core ideas are:

- There are two spectra, **A** and **B**, and an envelope can move the mix between them over time
- Each spectrum has a bell-shaped **filter** that acts on the partial levels
- A **tuning** (`.tun` file) can be set for each MIDI channel, so microtonal scales are supported

## The Whole Screen

![The whole screen](./Lighden.View.SnapshotTest/Snapshots/Guide/Overview.png)

The screen has three parts:

- **Top**: viewing and editing spectra (`monitor` / `A` / `B` / `tuning` tabs)
- **Middle**: editing the envelope (`level` / `A / B` / `pitch` tabs and the loop type on the right)
- **Bottom**: knobs for global parameters

### Common Controls

- Drag knobs and sliders up and down (the time sliders left and right), or use the mouse wheel
- Double-click to reset to the default value

## Top: Spectra

### monitor Tab

![monitor tab](./Lighden.View.SnapshotTest/Snapshots/Guide/Monitor.png)

Shows the spectrum actually sounding for the most recent note.
It reflects the envelope, the A / B balance and the filters.
It does not reflect level changes from expression, volume, velocity, pan and stereo, nor pitch changes.

The horizontal axis is logarithmic (octaves), with the fundamental at the left edge.

### A / B Tabs

A and B have the same layout, and each has its own spectrum and filter.
Switch views with `template` / `partial` / `filter` on the right.

#### template

![template](./Lighden.View.SnapshotTest/Snapshots/Guide/Template.png)

Pick a template and adjust it with the three knobs to generate all partial levels at once.
While a template is selected, every knob change overwrites the partial levels.

The template knob values are not saved in presets; only the generated partial levels are.

##### Harmonics / Octaves / Primes

These split the partials into two groups, and amount changes the mix between the two groups.
With amount at the center, both groups have the same weight; turning it one way weakens one of the groups.
ratio decides how the partials are grouped.

- **Harmonics**: partials whose number is a multiple of ratio, and the rest
- **Octaves**: partials at powers of ratio (1, r, r², ...), and the rest
- **Primes**: partials at ratio × a prime, and the rest

For example, with Harmonics, setting ratio to 2 and turning amount all the way to remove the group of multiples of 2 leaves only the odd harmonics.

##### Pulse

Creates the spectrum of a pulse wave. ratio and amount change the duty cycle; the larger ratio is, the narrower the pulse.
With ratio at 1 and amount at the center, it is a square wave.

##### FM

Creates the spectrum resulting from FM between two sine waves.
ratio is the modulator frequency ratio, and amount is the modulation depth.

##### Random

Scatters the partial levels randomly.
ratio is the random seed, so each value gives a different pattern. amount is the amount of scattering.

##### color (all templates)

**color** tilts the whole spectrum. At 0 the levels follow 1/n (the slope of a sawtooth wave); positive values are brighter and negative values darker.

#### partial

![partial](./Lighden.View.SnapshotTest/Snapshots/Guide/Partial.png)

Draw the levels of the 256 partials directly with the mouse. The horizontal axis is the partial number (linear).
Double-click to reset all partials to their default (1/n).

#### filter

![filter](./Lighden.View.SnapshotTest/Snapshots/Guide/Filter.png)

A filter that acts on the partial levels. The horizontal axis is logarithmic, and the cutoff is set relative to the fundamental (up to 8 octaves), so it follows the pitch.
The pale bars are the levels before filtering, and the gray line is the filter response.

- **◆ (cutoff)**: drag left and right to move the cutoff, up and down to change the filter amount. The lower it is, the more strongly ◁ and ▷ attenuate
- **◁ (low side)**: how steeply partials below the cutoff are attenuated. The closer to ◆, the steeper
- **▷ (high side)**: how steeply partials above the cutoff are attenuated. The closer to ◆, the steeper

Using only ◁ acts like a high-pass filter, only ▷ like a low-pass filter, and both like a band-pass filter.
When both ◁ and ▷ are 0 (the default), the filter does not change the sound.

The filter settings of A and B are interpolated according to the A / B balance.

### tuning Tab

![tuning tab](./Lighden.View.SnapshotTest/Snapshots/Guide/Tuning.png)

Sets a tuning for each MIDI channel 1–16.
Drag and drop an AnaMark `.tun` file onto a channel's slot to replace the pitches of notes received on that channel.
A configured slot changes its look; double-click it to return to 12-tone equal temperament.

- The `[Tuning]` and `[Exact Tuning]` sections are supported (`[Exact Tuning]` wins if both exist)
- `[Functional Tuning]` is not supported
- For files with multiple scales, only the first scale is loaded

## Middle: Envelope

The envelope shares one time axis and drives three values: level, A / B balance and pitch.
The value of the selected tab is drawn solid and the others are drawn faintly.

The time axis has four segments:

| Segment | Description |
|---|---|
| Attack | From note-on to the first point |
| Decay | To the second point (sustain) |
| Loop | The gray area. Moves to the third point (loop); what happens next depends on the loop type |
| Release | From note-off to the last point |

Drag the **▲** marks below the graph left and right to change the length of each segment (about 1 ms to 10 s).
Horizontal distance is proportional to the logarithm of the time, and moving a ▲ also moves the ▲ marks to its right.

While a note is playing, an arrow above the graph shows the playback position.
Note-off is accepted in any segment and moves to the release from the current value.

### level Tab

![level tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopeLevel.png)

The amplitude envelope. Drag each point up and down to change its value.
The start and end are always 0.

### A / B Tab

![A / B tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopeBalance.png)

The mix between the A and B spectra: only A at the top, only B at the bottom.

The buttons below the graph enable or disable each point.
A disabled point takes the value of the previous point. The start point on the left is always enabled.

If the release point is disabled, the value does not move toward it after note-off; it keeps following the loop while only the level decays.

### pitch Tab

![pitch tab](./Lighden.View.SnapshotTest/Snapshots/Guide/EnvelopePitch.png)

The pitch offset (±64 semitones). Enabling points and the release behavior work the same as in the A / B tab.

### Loop Type

The buttons to the right of the envelope select how the loop segment (from the sustain point to the loop point) behaves.
From top to bottom:

| Type | Behavior |
|---|---|
| One-way (→) | Moves from the sustain point to the loop point once and holds the loop point's value |
| Loop (⇉) | On reaching the loop point, jumps back to the sustain point's value and repeats (sawtooth-like) |
| Back and forth (zigzag) | Moves linearly back and forth between the sustain point and the loop point (triangle-like) |
| Back and forth, sine (wavy) | Like back and forth, but turns around smoothly at both ends (sine-like) |

The loop period is set by the length of the loop segment; for the back-and-forth types, one way takes that length.
The loop type is shared by level, A / B and pitch.
For example, separating the sustain and loop points in A / B makes the timbre sway between A and B, and doing the same in pitch gives a trill-like effect.

## Bottom: Global Parameters

![Bottom knobs](./Lighden.View.SnapshotTest/Snapshots/Guide/Knobs.png)

| Knob | Description |
|---|---|
| glide | Polyphonic (8 voices) at the minimum; monophonic otherwise. At 0 the pitch changes instantly; above 0 it glides (slower for larger values, up to about 1 second). In monophonic mode, playing legato does not restart the envelope |
| vib.width | Vibrato depth (up to ±1 semitone). Controlled by the modulation wheel |
| vib.rate | Vibrato rate (0–32 Hz) |
| stereo | Spreads partials to the left and right. Higher partials spread wider, and the fundamental stays in the center |
| octave | Transposition in octaves (±8) |
| pan | Overall panning. Controlled by MIDI CC 10 |
| expression | A level multiplier. Controlled by MIDI CC 11 |
| volume | Master volume |

The pitch bend range is ±12 semitones.
