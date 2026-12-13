"""Render the Crown of Feathers OST with Python 3 and its standard library.

Run from the Unity project: python Tools/Audio/render_crown_ost.py
Optional positional arguments select tracks by filename stem.
"""
from array import array
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from math import cos, exp, pi, sin, sqrt
from pathlib import Path
from random import Random
import sys
import wave

from crown_ost_score import SCORES

RATE = 44100
TAU = 2 * pi
OUTPUT = Path(__file__).resolve().parents[2] / "Assets/Danmaku/Audio/Music/GeneratedOST"
# attack, release, (harmonic, level, decay time); 0 decay means sustained
VOICES = {
    "celesta": (.004, .48, ((1, .73, .46), (2, .20, .23), (3.02, .22, .11), (5.03, .12, .07))),
    "bell": (.004, .60, ((1, .66, .56), (2.01, .25, .32), (2.76, .16, .16), (4.08, .10, .09))),
    "piano": (.003, .15, ((1, .61, .72), (2, .23, .45), (3, .17, .26), (4.013, .11, .19), (6.03, .07, .08))),
    "harpsi": (.002, .065, ((1, .61, .29), (2, .20, .21), (3, .18, .17), (4, .12, .12), (5, .13, .09), (7, .06, .08))),
    "pluck": (.004, .11, ((1, .69, .29), (2, .25, .14), (3, .16, .09), (4, .12, .07))),
    "lead": (.014, .115, ((1, .78, 0), (2, .16, 0), (3, .20, .28), (5, .08, 0))),
    "brass": (.038, .11, ((1, .66, 0), (2, .31, 0), (3, .15, 0), (4, .12, .26), (5, .08, .23), (7, .05, .18))),
    "strings": (.14, .35, ((1, .57, 0), (1.003, .25, 0), (.996, .19, 0), (2, .20, 0), (3, .12, 0), (4, .07, 0))),
    "bass": (.008, .075, ((1, .82, 0), (2, .16, .27), (3, .18, .20), (4, .07, .09))),
}


@lru_cache(maxsize=280)
def voice(name, midi, gate):
    attack, release, partials = VOICES[name]
    frequency = 440 * 2 ** ((midi - 69) / 12)
    # One recursive oscillator and damping per partial keeps this dependency-free.
    count = gate + round(release * RATE)
    samples = [0.] * count
    for harmonic, gain, decay in partials:
        hz = frequency * harmonic
        if hz > RATE * .44:
            continue
        w = TAU * hz / RATE
        damp = exp(-1 / (decay * RATE)) if decay else 1.
        coefficient = 2 * cos(w) * damp
        feedback = damp * damp
        a, b = 0., gain * sin(w) * damp
        for i in range(count):
            samples[i] += a
            a, b = b, coefficient * b - feedback * a
    a = max(1, min(gate, round(attack * RATE)))
    r = count - gate
    for i in range(a):
        samples[i] *= .5 - .5 * cos(pi * i / a)
    for i in range(r):
        samples[gate + i] *= .5 + .5 * cos(pi * (i + 1) / r)
    return array("f", samples)


@lru_cache(maxsize=None)
def drum(kind):
    duration = {"kick": .20, "snare": .16, "hat": .085, "tick": .075}[kind]
    rng = Random(173 + len(kind))
    data = array("f")
    low = 0.
    for i in range(round(RATE * duration)):
        t = i / RATE
        gate = min(1., t / .002) * max(0., 1 - t / duration) ** 1.5
        noise = rng.uniform(-1., 1.)
        low = .74 * low + .26 * noise
        if kind == "kick":
            phase = TAU * (49 * t + 54 * .023 * (1 - exp(-t / .023)))
            sample = .92 * sin(phase) * exp(-t / .105) + .08 * noise * exp(-t / .012)
        elif kind == "snare":
            sample = .58 * (noise - low * .65) * exp(-t / .067) + .34 * sin(TAU * 184 * t) * exp(-t / .038)
        elif kind == "hat":
            sample = .58 * (noise - low) * exp(-t / .043)
        else:
            sample = (.65 * sin(TAU * 1430 * t) + .2 * sin(TAU * 2227 * t)) * exp(-t / .023)
        data.append(gate * sample)
    return data


def arrange(score):
    events = []
    beat_seconds = 60 / score.bpm
    bar = 0
    style = score.style
    calm = style in ("menu", "clear")

    def key(degree, octave=0):
        return score.root + score.scale[degree % 7] + 12 * (degree // 7 + octave)

    def note(at, duration, patch, degree, gain, pan=0., octave=0, room=False):
        samples = round(max(.02, duration * beat_seconds) * RATE / 32) * 32
        events.append(((bar * 4 + at) * beat_seconds, patch, key(degree, octave), samples, gain, pan, room))

    def hit(at, patch, gain, pan=0.):
        events.append(((bar * 4 + at) * beat_seconds, patch, None, 0, gain, pan, False))

    for form in score.form:
        section = form[0]
        expanded = form.endswith("+")
        chords, phrases = score.harmony[section], score.melody[section]
        assert len(chords) == len(phrases)
        for index, (root, phrase) in enumerate(zip(chords, phrases)):
            triad = (root, root + 2, root + 4, root + 7)
            # Open voicings give the lead room and avoid dense low-register chords.
            pad = (root - 7, root + 4, root + 9)
            contrast = section == "B"
            final_bar = style == "clear" and index == 4
            patch = {
                "menu": "piano" if contrast else "celesta", "clear": "piano",
                "flight": "piano" if section == "C" else "lead",
                "royal": "harpsi" if contrast else "brass",
                "clockwork": "pluck" if section in ("I", "C") else "lead",
                "gothic": "piano" if contrast else "lead",
            }[style]

            at = 0
            for token in phrase.split():
                value, length = token.split(":")
                length = int(length)
                if value != "x":
                    pitch = int(value)
                    gain = (.255 if calm else .195) * (1.09 if at % 8 == 0 else 1.)
                    note(at / 4, length / 4 * (.94 if length > 2 else .81), patch, pitch, gain, -.07, room=True)
                    if (expanded or (style == "gothic" and section == "C")) and length >= 3:
                        note(at / 4 + .018, length / 4 * .87, "brass" if style == "gothic" else "piano",
                             pitch, .063, .18, octave=-1)
                at += length
            assert at == 16, (score.filename, section, index, at)

            if calm or expanded or section in ("B", "C") or style in ("gothic", "royal"):
                for voice_index, degree in enumerate(pad):
                    note(.02 * voice_index, 2.6 if final_bar else 3.83, "strings", degree,
                         .058 if calm else .039, (voice_index - 1) * .45, octave=-1, room=True)

            if calm:
                note(0, 2.2 if final_bar else 3.6, "bass", root, .156, octave=-2)
                if not final_bar:
                    for slot, degree in enumerate((root, root + 4, root + 2, root + 7) if index % 2 == 0
                                                  else (root, root + 2, root + 4, root + 2)):
                        note(slot + .02, .83, "piano", degree, .114, -.38, octave=-1, room=True)
                    if index % 2 == 1 or style == "clear":
                        note(2.5, 1.1, "bell", root + 4, .082, .38, room=True)
                if style == "clear" and index in (0, 3, 4):
                    for slot, degree in enumerate(triad[:3]):
                        note(slot * .09, 1.1, "celesta", degree, .112, (slot - 1) * .36, room=True)
                bar += 1
                continue

            basses = {
                "flight": ((0, 0), (.75, 0), (1.5, 4), (2, 0), (2.75, 7), (3.5, 4)),
                "royal": ((0, 0), (.5, 7), (1, 4), (2, 0), (2.5, 7), (3.5, 4)),
                "clockwork": ((0, 0), (.75, 7), (1.25, 0), (2, 4), (2.75, 0), (3.25, 7)),
                "gothic": ((0, 0), (.75, 0), (1.5, 4), (2, 7), (2.75, 0), (3.5, 4)),
            }[style]
            if contrast and style != "clockwork":
                basses = ((0, 0), (1.5, 4), (2.5, 7), (3.25, 0))
            for slot, (offset, degree) in enumerate(basses):
                gap = (basses[slot + 1][0] if slot < len(basses) - 1 else 4) - offset
                note(offset, gap * .75, "bass", root + degree, .225 if offset == 0 else .185,
                     octave=-3 if root >= 4 else -2 - (1 if degree >= 4 else 0))

            arp = "piano" if style == "flight" else "harpsi"
            arp_pattern = {
                "flight": (0, 2, 1, 3, 2, 1, 0, 2), "royal": (0, 1, 2, 3, 2, 1, 3, 2),
                "clockwork": (1, 3, 0, 2, 3, 1, 2, 0), "gothic": (0, 2, 1, 3, 2, 0, 1, 2),
            }[style]
            if style == "gothic" and (contrast or index % 4 == 3):
                # Twelve ticks in a bar, with accents grouped 3+3+2+4.
                for step in range(12):
                    degree = triad[arp_pattern[step % len(arp_pattern)]]
                    note(step / 3, .22, arp, degree, .097 if step in (0, 3, 6, 8) else .058,
                         -.36 if step % 3 == 0 else .44, octave=-1, room=step in (0, 8))
            else:
                for step, order in enumerate(arp_pattern):
                    if contrast and step in (2, 5):
                        continue
                    clock_shift = .25 if style == "clockwork" and step % 2 else .04
                    note(step * .5 + clock_shift, .26 if style == "clockwork" else .38, arp, triad[order],
                         .110 if step % 2 == 0 else .078, -.48 if step % 2 == 0 else .33, octave=-1)
                    if (style in ("royal", "clockwork") or expanded) and not contrast and step in (0, 2, 4, 6):
                        note(step * .5 + .27, .15, "pluck", triad[(order + index + 1) % 4],
                             .066, .51, room=True)
            if style == "gothic" and index % 4 == 0:
                for step, degree in enumerate((0, 4, 6)):
                    note(.03 + step * .75, .31, "bell", degree, .102, .46, room=True)
            elif index % 4 == 2:
                note(3.5, .45, "bell", root + 4, .093, .40, room=True)
            if index % 4 == 3 and (expanded or style in ("royal", "gothic")):
                for step in range(4):
                    note(3 + step * .25, .15, "piano", root + 7 + step * 2, .102, -.2, room=True)
            if style in ("flight", "royal"):
                kicks = (0, 1.5, 2, 3.5) if expanded else (0, 2, 2.75)
                snares = (1, 3)
            elif style == "clockwork":
                kicks = (0, 1.25, 2.75) if index % 2 else (0, 1.5, 2.5)
                snares = (1, 3)
            else:
                kicks = (0, .75, 1.5, 2.5) if contrast else (0, 1.5, 2, 3.25)
                snares = (1.5, 3) if contrast else (1, 3)
            for offset in kicks:
                hit(offset, "kick", .29 if offset == 0 else .225)
            for offset in snares:
                hit(offset, "snare", .19 if style == "gothic" else .17, .04)
            for step in range(8):
                hat = "tick" if style == "clockwork" and step in (1, 3, 5, 7) else "hat"
                hit(step * .5, hat, .076 if step % 2 else .051, .29 if step % 2 else -.25)
            if index % 4 == 3:
                hit(3.5, "snare", .105, -.18)
                hit(3.75, "snare", .082, .20)
            bar += 1
    return events, round(bar * 4 * beat_seconds * RATE)


def render(score):
    events, size = arrange(score)
    loop = score.style != "clear"
    left, right = array("f", [0.]) * size, array("f", [0.]) * size

    def accumulate(buffer, samples, start, gain):
        if loop:
            start %= size
        stop = min(len(samples), size - start)
        for i in range(stop):
            buffer[start + i] += gain * samples[i]
        if loop and stop < len(samples):
            for i in range(len(samples) - stop):
                buffer[i] += gain * samples[stop + i]

    for time, patch, pitch, gate, gain, pan, room in events:
        clip = voice(patch, pitch, gate) if pitch is not None else drum(patch)
        start = round(time * RATE)
        l_gain, r_gain = gain * sqrt((1 - pan) / 2), gain * sqrt((1 + pan) / 2)
        accumulate(left, clip, start, l_gain)
        accumulate(right, clip, start, r_gain)
        if room:
            accumulate(left, clip, start + 2227, r_gain * .135)
            accumulate(right, clip, start + 3121, l_gain * .128)
    voice.cache_clear()

    # Whole-track gain preserves dynamics. Wrap delays and note tails on loops.
    mean_l = sum(left) / size if loop else 0.
    mean_r = sum(right) / size if loop else 0.
    power = (sum(v * v for v in left) + sum(v * v for v in right)) / (2 * size)
    peak = max(max(left), -min(left), max(right), -min(right))
    gain = min(.75 / peak, (.116 if score.style == "menu" else .145) / sqrt(power))
    pcm = array("h")
    for l, r in zip(left, right):
        pcm.append(round((l - mean_l) * gain * 32767))
        pcm.append(round((r - mean_r) * gain * 32767))
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(OUTPUT / (score.filename + ".wav")), "wb") as file:
        file.setparams((2, 2, RATE, size, "NONE", "not compressed"))
        file.writeframes(pcm.tobytes())
    return score.filename, size / RATE, peak * gain


if __name__ == "__main__":
    OUTPUT.mkdir(parents=True, exist_ok=True)
    selection = [score for score in SCORES if not sys.argv[1:] or score.filename in sys.argv[1:]]
    if not selection:
        sys.exit("No matching tracks.")
    for score in selection:
        arrange(score)  # Check score syntax before launching the render workers.
    with ProcessPoolExecutor(max_workers=min(3, len(selection))) as workers:
        for filename, duration, peak in workers.map(render, selection):
            print(f"{filename}: {duration:.3f}s, peak {peak:.3f}", flush=True)
