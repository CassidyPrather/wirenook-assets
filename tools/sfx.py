#!/usr/bin/env python3
"""Makes the shared sound effects, reproducibly.

    tools/sfx.py                    # writes Packages/net.wirenook.assets/Sounds/*.wav
    tools/sfx.py --out DIR [name...]  # writes there instead, all of them or the ones named

Every sound is cut from CC0 recordings kept in tools/recorded/, each
credited in CREDITS.md: trimmed, laid over one another where a cue is made
of two, and looped where it plays round and round. Nothing is synthesised.
Mono, 44.1 kHz, 16-bit, each about a second or less apart from the loops:
these play from an avatar, where short is polite.

Every sound is written at the same loudness (see LOUDNESS), so features can
all play them at one volume and none drowns another. How loud they are in
VRChat is then set in one place, WirenookSounds.cs.
"""

import pathlib
import wave

import numpy as np

RATE = 44100
OUT = pathlib.Path(__file__).resolve().parents[1] / "Packages" / "net.wirenook.assets" / "Sounds"

# The recordings the sounds are cut from: mono, 44.1 kHz, 16-bit, as their
# authors published them apart from the decoding (and, for the 48 kHz and
# stereo ones, the resampling and the mix to mono). CC0, every one;
# CREDITS.md says where each came from.
SOURCES = pathlib.Path(__file__).resolve().parent / "recorded"

# A recording's peaks stand far higher over its body than a smooth
# synthesised tone's, so under the PEAK ceiling alone most would come out
# much quieter than LOUDNESS. They are let up to HEADROOM dB over it first
# and a limiter then holds the peaks down to it (see `limit`). They still
# never come out over LOUDNESS.
HEADROOM = 6.0

# The loudness every sound is brought to, in dB relative to full scale: the
# level of its loudest 200 ms after K-weighting (the ITU-R BS.1770 filter,
# which follows the ear better than plain RMS: a bell and a thump of equal
# RMS are not equally loud). 200 ms is about how long the ear takes to judge
# loudness; the standard's own 400 ms window under-reads sounds that decay
# as fast as these do.
LOUDNESS = -17.0

# Sounds that are meant to stand out from the rest, in dB over LOUDNESS.
TRIM = {"megaphone": 2.0, "buzz": -10.0, "hum": -8.0}

# Sounds that play round and round. They are written so that the end runs
# into the start, and are not faded at the ends.
LOOPS = {"buzz", "hum", "crackle"}

# No sample goes above this, in dB relative to full scale. VRChat runs avatar
# audio through a compressor and advises files normalised to between -6 and
# -12 dB to stay clear of it. A sound too short and sharp to reach LOUDNESS
# under this ceiling (the click) is left quieter instead.
PEAK = -6.0

# Below this fraction of a recording's peak counts as the silence around it.
QUIET = 0.01


def recording(name, start=0.0, end=None, fade=0.03, trim=True):
    """A stretch of one of the recordings in tools/recorded/, in seconds from its start, faded out at its end.

    With `trim`, the silence before the sound starts and after it dies
    away is left out (the interface recordings carry a tenth of a second
    or so of it, which would make a cue late).
    """
    with wave.open(str(SOURCES / f"{name}.wav"), "rb") as source:
        if (source.getnchannels(), source.getsampwidth(), source.getframerate()) != (1, 2, RATE):
            raise ValueError(f"{name}.wav is not mono 16-bit at {RATE} Hz")
        data = np.frombuffer(source.readframes(source.getnframes()), dtype="<i2") / 32768.0
    cut = data[int(RATE * start) : None if end is None else int(RATE * end)].copy()
    if trim:
        loud = np.flatnonzero(np.abs(cut) > QUIET * np.max(np.abs(cut)))
        # A few milliseconds are kept before the first sound so its attack is whole.
        first = max(0, loud[0] - int(RATE * 0.004))
        cut = cut[first : loud[-1] + 1]
    tail = min(len(cut), int(RATE * fade))
    cut[len(cut) - tail :] *= np.linspace(1, 0, tail) ** 2
    return cut


def lay(seconds, *parts):
    """Recordings laid over one another: each part is (signal, the second it starts at, level)."""
    mix = np.zeros(int(RATE * seconds))
    for signal, at, level in parts:
        start = int(RATE * at)
        signal = signal[: len(mix) - start]
        mix[start : start + len(signal)] += signal * level
    return mix


def swell(signal, attack, curve=2.0):
    """A stretch of a steady recording given a beginning and an end: up over `attack` seconds, then dying away."""
    samples = len(signal)
    time = np.arange(samples) / RATE
    seconds = samples / RATE
    rise = np.clip(time / max(attack, 1e-6), 0, 1)
    fall = np.clip((seconds - time) / max(seconds - attack, 1e-6), 0, 1) ** curve
    return signal * rise * fall


def soften(signal, cutoff):
    """A recording with its hiss taken off: a one-pole low-pass at `cutoff` Hz."""
    alpha = 1 - np.exp(-2 * np.pi * cutoff / RATE)
    out = np.empty_like(signal)
    value = 0.0
    for index, sample in enumerate(signal):
        value += alpha * (sample - value)
        out[index] = value
    return out


def loop(name, start, seconds, overlap):
    """`seconds` of a steady recording from `start`, made to run round: the stretch after the end is folded over the beginning.

    The one fades in as the other fades out at equal power (the two are
    stretches of the recording far enough apart to be unrelated, so their
    powers add), and the end then runs into the start as the recording ran on.
    """
    take = recording(name, start, start + seconds + overlap, fade=0.0, trim=False)
    samples, fold = int(RATE * seconds), int(RATE * overlap)
    turn = np.linspace(0, np.pi / 2, fold)
    out = take[:samples].copy()
    out[:fold] = take[:fold] * np.sin(turn) + take[samples : samples + fold] * np.cos(turn)
    return out


def pop_in():
    """A rising blip: something has appeared."""
    return recording("highUp", fade=0.06)


def pop_out():
    """The same blip falling: something has gone."""
    return recording("highDown", fade=0.06)


def click():
    """A soft switch click for torches and pointers: a recorded switch."""
    return recording("switch2", 0.0, 0.16, fade=0.04)


def chime():
    """Two steel-drum notes rising: a notice has gone up."""
    return recording("jingles_STEEL09", fade=0.12)


def portal():
    """A swelling shimmer with a falling tail: a doorway opening."""
    return recording("forceField_002", fade=0.15)


def megaphone():
    """A rising run of three bleeps: attention."""
    return recording("threeTone2", fade=0.08)


def ping():
    """A glassy ring: look over here."""
    return recording("glass_001", fade=0.06)


def bonk():
    """A mallet landing: a recorded punch, soft and hollow."""
    return recording("impactPunch_medium_001", fade=0.08)


def poof():
    """A soft burst of air over a low whump that trails off: something has vanished in smoke."""
    # A recorded rush of air, its hiss taken off so it puffs rather than sprays.
    puff = soften(recording("sfx100v2_air_02", 0.0, 0.6, fade=0.3), 2500)
    whump = recording("lowFrequency_explosion_001", 0.0, 0.6, fade=0.3)
    return lay(0.6, (puff, 0.0, 1.0), (whump, 0.0, 0.5))


def collect():
    """A quick run up a chord: something has been picked up."""
    return recording("confirmation_004", fade=0.08)


def unplug():
    """A falling electric whine: something that was connected has powered down."""
    return recording("phaserDown3", fade=0.08)


def plug():
    """The whine rising: it is powered up again."""
    return recording("phaserUp3", fade=0.08)


def buzz():
    """A computer's whine and chatter, to loop under something that has stopped working."""
    return loop("computerNoise_000", 0.5, 3.0, 0.3)


def sizzle():
    """Something hot against something that minds: a hiss that crackles out."""
    hiss = swell(recording("thrusterFire_000", 1.0, 1.6, fade=0.0, trim=False), 0.01, 2.0)
    snaps = swell(recording("fire", 3.0, 3.6, fade=0.0, trim=False), 0.02, 1.5)
    return lay(0.6, (hiss, 0.0, 0.8), (snaps, 0.0, 0.9))


def frost():
    """Ice forming: a recording of ice crackling, with a glassy tap where it starts."""
    crackle_ = recording("ice", 0.0, 0.7, fade=0.15)
    return lay(0.6, (crackle_, 0.0, 1.0), (recording("impactGlass_light_001", fade=0.05), 0.0, 0.5))


def splash():
    """A drop into water: a recorded splash."""
    return recording("splash_01", 0.0, 0.6, fade=0.15)


def whoosh():
    """A gust going past: a recorded rush of air that swells and thins."""
    return recording("air_move", 0.1, 0.95, fade=0.2)


def boing():
    """A spring let go: a jump that wobbles as it goes."""
    return recording("phaseJump1", fade=0.08)


def crackle():
    """A small wood fire, recorded, to loop while something burns.

    Six seconds of a fireplace, long enough that the ear does not find the
    pattern of the snaps.
    """
    return loop("fire", 0.2, 6.0, 0.5)


def nom():
    """A bite: a soft clap of the mouth closing and a small pleased pluck after it."""
    return lay(0.3, (recording("bookClose", fade=0.05), 0.0, 1.0), (recording("pluck_002", fade=0.05), 0.08, 0.4))


def dice():
    """Dice shaken in the hand and thrown down: a recording of each, the shake running into the throw."""
    shake = recording("dice-shake-2", 0.25, 0.62, fade=0.06, trim=False)
    shake[: int(RATE * 0.02)] *= np.linspace(0, 1, int(RATE * 0.02))
    throw = recording("dice-throw-3", 0.03, 0.56, fade=0.12, trim=False)
    # The shake is the quieter half: the throw is what the cue is for.
    return lay(0.87, (shake, 0.0, 0.4), (throw, 0.34, 1.0))


def pause():
    """Plucked strings stepping down: everything holds still."""
    return recording("jingles_PIZZI01", fade=0.12)


def resume():
    """The same strings stepping up: on we go."""
    return recording("jingles_PIZZI02", fade=0.12)


def hum():
    """A low engine drone: something open that should not be. Loops."""
    return loop("spaceEngineLow_003", 0.3, 4.0, 0.5)


def rattle():
    """A lock shaken on its hasp and holding: a recording of two metal clicks."""
    return recording("metalClick", 0.06, 0.42, fade=0.05, trim=False)


def unlock():
    """A lock springing open and a lid lifting: a recorded latch, then a recorded hinge."""
    latch = recording("metalLatch", 0.0, 0.2, fade=0.05, trim=False)
    hinge = recording("creak3", 0.03, 0.33, fade=0.06, trim=False)
    return lay(0.5, (latch, 0.0, 1.0), (hinge, 0.17, 0.45))


def thud():
    """Something heavy coming up through the ground: a recording of a pick striking rock."""
    return recording("impactMining_000", 0.0, 0.6, fade=0.12, trim=False)


def plank():
    """A board coming off and landing: a recording of a plank struck."""
    return recording("impactPlank_medium_003", 0.0, 0.3, fade=0.1, trim=False)


def seal():
    """A tear in the air drawing shut: air drawn in hard, ending on one soft glassy note."""
    return lay(0.85, (recording("doorClose_000", fade=0.02), 0.0, 1.0), (recording("glass_001", fade=0.06), 0.5, 0.5))


SOUNDS = {
    "pop-in": pop_in,
    "crackle": crackle,
    "nom": nom,
    "pop-out": pop_out,
    "click": click,
    "chime": chime,
    "portal": portal,
    "megaphone": megaphone,
    "ping": ping,
    "bonk": bonk,
    "poof": poof,
    "collect": collect,
    "unplug": unplug,
    "plug": plug,
    "buzz": buzz,
    "sizzle": sizzle,
    "frost": frost,
    "splash": splash,
    "whoosh": whoosh,
    "boing": boing,
    "dice": dice,
    "pause": pause,
    "resume": resume,
    "hum": hum,
    "rattle": rattle,
    "unlock": unlock,
    "thud": thud,
    "plank": plank,
    "seal": seal,
}


def biquad(signal, b, a):
    """One second-order filter section, direct form 1; `a[0]` is taken as 1."""
    out = np.empty_like(signal)
    x1 = x2 = y1 = y2 = 0.0
    for index, x in enumerate(signal):
        y = b[0] * x + b[1] * x1 + b[2] * x2 - a[1] * y1 - a[2] * y2
        x2, x1 = x1, x
        y2, y1 = y1, y
        out[index] = y
    return out


def k_weighted(signal):
    """The ITU-R BS.1770 pre-filter: a high shelf for the head, then a high-pass.

    The standard tabulates coefficients for 48 kHz only; these are the same
    two filters derived for RATE from their analogue prototypes.
    """
    k = np.tan(np.pi * 1681.974450955533 / RATE)
    q = 0.7071752369554196
    high = 10 ** (3.999843853973347 / 20)
    band = high**0.4996667741545416
    a0 = 1 + k / q + k * k
    shelved = biquad(
        signal,
        [(high + band * k / q + k * k) / a0, 2 * (k * k - high) / a0, (high - band * k / q + k * k) / a0],
        [1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0],
    )
    k = np.tan(np.pi * 38.13547087602444 / RATE)
    q = 0.5003270373238773
    a0 = 1 + k / q + k * k
    return biquad(shelved, [1.0, -2.0, 1.0], [1.0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0])


def loudness(signal, seconds=0.2):
    """K-weighted level of the loudest `seconds` of a sound, in dB relative to full scale.

    A sound shorter than the window is measured as if followed by silence,
    so a 50 ms click does not count as loud as 200 ms of the same level.
    """
    window = int(RATE * seconds)
    weighted = k_weighted(signal)
    weighted = np.concatenate([weighted, np.zeros(max(0, window - len(weighted)))])
    energy = np.cumsum(np.concatenate([[0.0], weighted**2]))
    mean_square = np.max(energy[window:] - energy[:-window]) / window
    # The constant is the standard's: a full-scale 997 Hz sine reads -3.01.
    return -0.691 + 10 * np.log10(max(mean_square, 1e-12))


def peak(signal):
    return 20 * np.log10(max(np.max(np.abs(signal)), 1e-12))


def limit(signal, ceiling):
    """Holds a signal's peaks down to `ceiling` (linear), leaving the rest as it is.

    A gain that follows the signal: where a peak would go over, the gain
    has come down over the 2 ms before it and comes back over the 30 ms
    after it, so the wave is turned down around the peak, not clipped.
    """
    wanted = np.minimum(1.0, ceiling / np.maximum(np.abs(signal), 1e-9))
    ahead = int(RATE * 0.002)
    padded = np.concatenate([wanted, np.ones(ahead)])
    held = np.min(np.lib.stride_tricks.sliding_window_view(padded, ahead + 1), axis=1)
    release = np.exp(-1.0 / (RATE * 0.03))
    eased = np.empty_like(held)
    value = 1.0
    for index, target in enumerate(held):
        value = min(target, 1.0 - (1.0 - value) * release)
        eased[index] = value
    # Averaged over the same 2 ms, the gain comes down as a ramp and is still low enough at the peak.
    padded = np.concatenate([np.ones(ahead), eased])
    gain = np.mean(np.lib.stride_tricks.sliding_window_view(padded, ahead + 1), axis=1)
    return signal * gain


def finish(name, signal):
    """Fades the ends and brings the sound to the shared loudness."""
    # A few milliseconds of fade at both ends guarantees no click at the cut.
    edge = int(RATE * 0.003)
    signal = signal.copy()
    if name not in LOOPS:
        signal[:edge] *= np.linspace(0, 1, edge)
        signal[-edge:] *= np.linspace(1, 0, edge)

    wanted = LOUDNESS + TRIM.get(name, 0.0) - loudness(signal)
    gain = min(wanted, PEAK - peak(signal) + HEADROOM)
    return limit(signal * 10 ** (gain / 20), 10 ** (PEAK / 20))


def write(name, signal):
    OUT.mkdir(parents=True, exist_ok=True)
    data = np.round(np.clip(signal, -1, 1) * 32767).astype("<i2")
    with wave.open(str(OUT / f"{name}.wav"), "wb") as out:
        out.setnchannels(1)
        out.setsampwidth(2)
        out.setframerate(RATE)
        out.writeframes(data.tobytes())
    written = data / 32767
    print(f"sfx: {name}.wav ({len(data) / RATE:.2f}s, loudness {loudness(written):.1f}, peak {peak(written):.1f} dB)")


if __name__ == "__main__":
    import sys

    arguments = sys.argv[1:]
    if arguments[:1] == ["--out"]:
        OUT = pathlib.Path(arguments[1])
        arguments = arguments[2:]
    for sound_name, build in SOUNDS.items():
        if not arguments or sound_name in arguments:
            write(sound_name, finish(sound_name, build()))
