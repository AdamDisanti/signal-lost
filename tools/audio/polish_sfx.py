"""Generates the sound-polish pass's new effects (synthesised, no recordings) into Resources/SignalLostAudio.

Built from the same oscillator and filtered-noise helpers as make_sfx.py, so they sit in the same family:
enemy alert chirp, boat creaks, desert creature loops and chirps, the Coreworm's rumble, swamp / cave / wasteland
ambiences, mud / wood / rock footsteps, crystal cave creature sounds, and the finale's shield shatter, robot screech,
warp-in and crab cheer. Picked in "Signal Lost: Sound Effect Ideas" (Nicole, 11-29).

Run from the repo root: python3 tools/audio/polish_sfx.py   (or pass an output folder)
"""
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import make_sfx as m  # noqa: E402  (shared helpers; importing only registers its sounds, it doesn't write them)
from make_sfx import (SR, T, noise, pink, brown, bp, lp, hp, sweep_bp, osc, glide, env_ad, env_bell, fade, mix, at,  # noqa: E402
                      partials, reverb, VOWELS, seamless, norm, write_wav)

m.rng = np.random.default_rng(1129)   # make_sfx's helpers draw from its module rng; reseed for repeatable output
rng = m.rng

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "..", "..", "signal-lost", "Assets", "Audio", "Resources", "SignalLostAudio")

SOUNDS = {}


def sound(name, peak_db=-1.0, loop=False, lufs=None, step_rms=None):
    """Registers a generator. Levelling: by peak (default); `lufs` for beds, matched by perceived loudness like the
    existing ambiences (about -21.5 LUFS); `step_rms` for footsteps, matched by the footfall's average level like
    the existing dirt / sand / grass steps (about -14 dB RMS over the first 0.2 s)."""
    def deco(fn):
        SOUNDS[name] = (fn, peak_db, loop, lufs, step_rms)
        return fn
    return deco


def loudness(x):
    """Integrated loudness in LUFS (ITU-R BS.1770 K-weighting, ungated: fine for steady loops)."""
    from scipy import signal as sg
    def biquad(kind, fc, gain_db, q):
        A = 10 ** (gain_db / 40); w0 = 2 * np.pi * fc / SR; alpha = np.sin(w0) / (2 * q); c = np.cos(w0)
        if kind == 'shelf':
            b = [A * ((A + 1) + (A - 1) * c + 2 * np.sqrt(A) * alpha), -2 * A * ((A - 1) + (A + 1) * c),
                 A * ((A + 1) + (A - 1) * c - 2 * np.sqrt(A) * alpha)]
            a = [(A + 1) - (A - 1) * c + 2 * np.sqrt(A) * alpha, 2 * ((A - 1) - (A + 1) * c),
                 (A + 1) - (A - 1) * c - 2 * np.sqrt(A) * alpha]
        else:
            b = [(1 + c) / 2, -(1 + c), (1 + c) / 2]; a = [1 + alpha, -2 * c, 1 - alpha]
        return b, a
    b1, a1 = biquad('shelf', 1681.97, 4.0, 0.7072)
    b2, a2 = biquad('hp', 38.13, 0.0, 0.5003)
    y = sg.lfilter(b2, a2, sg.lfilter(b1, a1, x))
    return -0.691 + 10 * np.log10(np.mean(y ** 2) + 1e-20)


def clicks(dur, rate, dur_click, lo, hi, amp=(0.3, 1.0), decay=0.002):
    """Random short noise clicks (rattles, gravel, wet pops) at about `rate` per second."""
    x = np.zeros(int(SR * dur))
    tm = rng.exponential(1 / rate)
    while tm < dur:
        c = bp(noise(dur_click), lo, hi) * env_ad(dur_click, 0.0003, decay)
        x += at(c * rng.uniform(*amp), tm, dur)
        tm += rng.exponential(1 / rate)
    return x


def creak(dur, rate0, rate1, res=((420, 0.9), (930, 0.6), (1750, 0.35)), q=7.0):
    """Stick-slip creak: an uneven pulse train (wood or metal grinding) through a few resonances."""
    n = int(SR * dur)
    rate = rate0 * (rate1 / rate0) ** (np.arange(n) / max(1, n - 1))
    rate *= 1 + 0.25 * rng.standard_normal(n).cumsum() / np.sqrt(n) * 3
    ph = np.cumsum(np.abs(rate)) / SR
    pulses = (np.diff(np.floor(ph), prepend=0) > 0).astype(float) * rng.uniform(0.5, 1.0, n)
    pulses = lp(pulses, 6000)
    out = np.zeros(n)
    for f, g in res:
        out += g * bp(pulses, f * (1 - 1 / (2 * q)), f * (1 + 1 / (2 * q)))
    return out


def pluck(f, sec, damp=0.995):
    """Karplus-Strong string (a distant banjo twang for the swamp)."""
    n = int(SR * sec)
    p = int(SR / f)
    buf = rng.uniform(-1, 1, p)
    out = np.zeros(n)
    for i in range(n):
        out[i] = buf[i % p]
        buf[i % p] = damp * 0.5 * (buf[i % p] + buf[(i + 1) % p])
    return out


def voice(f0, formants, breath=0.05, shape='saw'):
    """make_sfx.formant_voice, sized to the pitch curve exactly (f0 is one value per sample)."""
    src = osc(f0, None, shape)
    out = np.zeros(len(src))
    for (fc, bw, g) in formants:
        out += g * bp(src, max(40, fc - bw / 2), fc + bw / 2, order=2)
    out += breath * bp(rng.standard_normal(len(src)), 500, 4000)
    return out


def glass(dur, base, count=6, spread=(1.0, 4.5), tau=(0.05, 0.4)):
    """A cluster of bright inharmonic rings, like a crystal or a shard of glass."""
    fs = base * rng.uniform(*spread, count)
    return partials(fs, rng.uniform(0.2, 1.0, count), rng.uniform(*tau, count), dur)


# ---------------------------------------------------------------- everywhere

@sound('enemy_alert', peak_db=-2)
def _():
    # A cartoon "!": two quick rising blips, the second higher.
    dur = 0.3
    b1 = osc(glide(620, 1250, 0.07), None, 'tri') * env_bell(0.07, 0.25, 1.3)
    b2 = osc(glide(900, 1900, 0.09), None, 'tri') * env_bell(0.09, 0.2, 1.5)
    b2 += osc(glide(1800, 3800, 0.09), None) * env_bell(0.09, 0.2, 1.5) * 0.25
    return fade(reverb(mix(at(b1, 0, dur), at(b2 * 1.1, 0.085, dur)), 0.3, 0.12))


for i, (r0, r1, d) in enumerate([(26, 48, 1.1), (55, 30, 0.9)], 1):
    @sound(f'boat_creak_{i}', peak_db=-3)
    def _(r0=r0, r1=r1, d=d):
        x = creak(d, r0, r1) * env_bell(d, 0.45, 1.4)
        x += lp(noise(d), 300) * env_bell(d, 0.45, 2.0) * 0.08   # the hull's low groan
        return fade(reverb(x, 0.5, 0.15, 3000), 0.01, 0.05)


# ---------------------------------------------------------------- desert

@sound('armadillo_roll', loop=True, peak_db=-3)
def _():
    def gen(d):
        t = T(d)
        roll = 0.6 + 0.4 * np.abs(np.sin(2 * np.pi * 3.2 * t)) ** 2         # the shell's wobble as it turns
        sand = bp(noise(d), 350, 2600) * roll * 0.5
        rumble = lp(brown(d), 160) * 0.8
        rattle = clicks(d, 18, 0.02, 1800, 5000, (0.2, 0.7), 0.004)           # loose bits of hubcap
        ring = np.zeros_like(t)
        tm = 0.0
        while tm < d:                                                          # the rim catching every half turn
            ring += at(partials([1240, 2050, 3120], [0.5, 0.35, 0.2], [0.09, 0.06, 0.04], 0.2) * rng.uniform(0.3, 0.8), tm, d)
            tm += 1 / 6.4 * rng.uniform(0.85, 1.15)
        return sand + rumble + rattle * 0.5 + ring * 0.35
    return seamless(gen, 1.6, 0.3)


@sound('eel_snorkel', loop=True, peak_db=-3)
def _():
    def gen(d):
        t = T(d)
        cycle = 2.2
        k = (t % cycle) / cycle
        breath = np.where(k < 0.42, np.sin(np.pi * k / 0.42), 0) ** 1.5 * 0.8 + \
                 np.where(k > 0.5, np.sin(np.pi * (k - 0.5) / 0.5), 0) ** 1.2      # in, a pause, out
        air = noise(d)
        tube = bp(air, 380, 620) * 1.0 + bp(air, 1150, 1500) * 0.6 + bp(air, 2300, 2700) * 0.25
        wheeze = osc(1350 + 90 * np.sin(2 * np.pi * 0.9 * t), d) * 0.06 * breath ** 2   # the bent pipe whistles
        return tube * breath + wheeze
    return seamless(gen, 4.4, 0.4)


@sound('tick_leap')
def _():
    dur = 0.18
    chirp = osc(glide(2600, 4400, 0.06), None, 'tri') * env_bell(0.06, 0.3, 1.4)
    spark = hp(noise(0.05), 3500) * env_ad(0.05, 0.0005, 0.01) * (rng.random(int(SR * 0.05)) < 0.25)
    return fade(mix(at(chirp, 0, dur), at(spark * 1.5, 0.02, dur)))


@sound('worm_rumble', loop=True, peak_db=-2)
def _():
    def gen(d):
        t = T(d)
        swell = 0.65 + 0.35 * np.sin(2 * np.pi * t / d * 3) * np.sin(2 * np.pi * t / d * 2 + 1)
        deep = lp(brown(d), 110) * 1.4
        sub = osc(38 + 4 * np.sin(2 * np.pi * 0.4 * t), d) * 0.5
        grit = lp(clicks(d, 25, 0.03, 300, 2000, (0.2, 1.0), 0.01), 1500) * 0.6   # sand and rock grinding
        return (deep + sub + grit) * swell
    return seamless(gen, 6.0, 1.0)


# ---------------------------------------------------------------- ambiences

@sound('amb_swamp', loop=True, lufs=-21.5)
def _():
    def gen(d):
        t = T(d)
        bed = lp(pink(d), 450) * 0.5 + bp(pink(d), 1500, 4000) * 0.04
        # Insects: a cricket-ish pulse train that drifts in and out
        x = bed.copy()
        for f, period, pulses, gain in ((4300, 0.62, 4, 0.05), (5050, 0.91, 3, 0.03)):    # two crickets, out of step
            tm = rng.uniform(0, period)
            while tm < d:
                if rng.random() < 0.8:                                                     # the odd skipped chirp
                    for p in range(pulses):
                        pd = 0.018
                        x += at(osc(f, pd) * env_bell(pd, 0.4, 1.5) * gain, tm + p * 0.034, d)
                tm += period * rng.uniform(0.95, 1.05)
        # Frogs: low "brrup" croaks, left of centre and far
        tm = rng.uniform(0, 1.5)
        while tm < d:
            cd = rng.uniform(0.16, 0.3)
            f0 = rng.uniform(110, 190)
            croak = voice(f0 * (1 + 0.15 * np.sign(np.sin(2 * np.pi * 26 * T(cd)))), VOWELS['o'], 0.02)
            croak *= env_bell(cd, 0.3, 1.2)
            for rep in range(rng.integers(1, 4)):
                x += at(croak * rng.uniform(0.12, 0.25), tm + rep * cd * 1.2, d)
            tm += rng.uniform(1.2, 3.5)
        # Mud bubbles: "blub"
        tm = rng.uniform(0, 1)
        while tm < d:
            bd = rng.uniform(0.04, 0.09)
            b = osc(glide(rng.uniform(160, 260), rng.uniform(380, 650), bd), None) * env_bell(bd, 0.3, 1.5)
            x += at(b * rng.uniform(0.08, 0.2), tm, d)
            tm += rng.exponential(0.9)
        # A banjo twang far off, once in a while
        for tm in (d * 0.37, d * 0.81):
            tw = lp(pluck(rng.choice([196.0, 247.0, 294.0]), 1.4, 0.993), 1800) * 0.08
            x += at(tw, tm, d)
        return reverb(x, 1.2, 0.25, 3500)[:len(x)]
    return seamless(gen, 20.0, 2.0)


@sound('amb_cave', loop=True, lufs=-21.5)
def _():
    def gen(d):
        t = T(d)
        room = lp(brown(d), 220) * 0.3 + bp(pink(d), 250, 1500) * 0.06
        hum = (osc(55, d) * 0.25 + osc(110.4, d) * 0.12 + osc(82.6, d) * 0.08) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.13 * t))
        x = room + hum
        # Water drips: a plink that bends up, echoing
        tm = rng.uniform(0, 1)
        while tm < d:
            dd = rng.uniform(0.05, 0.09)
            f0 = rng.uniform(900, 1900)
            drip = osc(glide(f0, f0 * rng.uniform(1.4, 1.9), dd), None) * env_ad(dd, 0.001, dd / 3)
            x += at(drip * rng.uniform(0.08, 0.25), tm, d)
            tm += rng.exponential(1.1)
        # Crystal shimmer: soft, high rings now and then
        tm = rng.uniform(1, 3)
        while tm < d:
            sh = glass(2.5, rng.uniform(1800, 2600), 5, (1.0, 3.2), (0.6, 1.6)) * env_ad(2.5, 0.3, 0.9)
            x += at(sh * 0.025, tm, d)
            tm += rng.uniform(3, 6)
        return reverb(x, 2.4, 0.45, 4000)[:len(x)]
    return seamless(gen, 20.0, 2.0)


@sound('amb_wasteland', loop=True, lufs=-21.5)
def _():
    def gen(d):
        t = T(d)
        gust = 0.55 + 0.45 * np.sin(2 * np.pi * t / d * 3) ** 2 * (0.6 + 0.4 * np.sin(2 * np.pi * t / d * 5 + 1))
        centre = 380 + 420 * gust
        wind = sweep_bp(pink(d), centre, q=2.2) * gust * 1.2 + lp(pink(d), 200) * 0.4
        whistle = sweep_bp(noise(d), centre * 3.2, q=18) * gust ** 3 * 0.25        # wind through scrap
        x = wind + whistle
        # Scrap creaking and the odd far clank
        for tm in (d * 0.12, d * 0.48, d * 0.77):
            cd = rng.uniform(0.9, 1.6)
            c = creak(cd, rng.uniform(20, 35), rng.uniform(35, 60), ((260, 0.8), (640, 0.5), (1430, 0.3)), 9)
            x += at(lp(c * env_bell(cd, 0.5, 1.4), 2500) * 0.25, tm, d)
        for tm in (d * 0.3, d * 0.63, d * 0.92):
            cl = partials([310, 785, 1360, 2150], [0.8, 0.5, 0.3, 0.15], [0.5, 0.35, 0.2, 0.12], 1.2)
            x += at(lp(cl, 1800) * 0.12, tm, d)
        return reverb(x, 1.8, 0.3, 3000)[:len(x)]
    return seamless(gen, 20.0, 2.0)


# ---------------------------------------------------------------- footsteps (mud, wood, rock)

def soften(x, k):
    """Gentle saturation: rounds off a sharp click so the step can play as loud as the others without clipping."""
    x = x / (np.max(np.abs(x)) + 1e-12)
    return np.tanh(k * x) / np.tanh(k)


def step(kind):
    if kind == 'mud':
        dur = 0.3
        squelch = sweep_bp(noise(dur), glide(260, 900, dur), q=3.0) * env_ad(dur, 0.01, 0.06)
        thud = osc(glide(90, 55, dur), None) * env_ad(dur, 0.003, 0.04) * 0.6
        pops = at(clicks(0.16, 30, 0.015, 600, 2200, (0.2, 0.6), 0.004), 0.02, dur)          # suction as the foot lifts
        return squelch + thud + pops * 0.5
    if kind == 'wood':
        dur = 0.22
        s = rng.uniform(0.92, 1.08)
        body = partials([210 * s, 470 * s, 960 * s, 1650 * s], [0.9, 0.55, 0.3, 0.15], [0.05, 0.035, 0.02, 0.012], dur)
        knock = osc(glide(170 * s, 115 * s, dur), None) * env_ad(dur, 0.002, 0.04) * 0.7
        tick = bp(noise(dur), 1500, 5000) * env_ad(dur, 0.0005, 0.006) * 0.5
        return soften(body + knock + tick, 3.0)
    dur = 0.2                                                                         # rock
    s = rng.uniform(0.9, 1.1)
    click = bp(noise(dur), 1800 * s, 6500) * env_ad(dur, 0.0005, 0.012) * 0.8
    knock = osc(glide(150 * s, 95 * s, dur), None) * env_ad(dur, 0.002, 0.025) * 0.6
    grit = clicks(dur, 60, 0.008, 2500, 7000, (0.1, 0.4), 0.002)
    return reverb(soften(click + knock * 1.4 + grit * 0.5, 5.0), 0.35, 0.12, 3500)


for kind in ('mud', 'wood', 'rock'):
    for i in range(1, 5):
        sound(f'footstep_{kind}_{i}', step_rms=-14.5)(lambda kind=kind: fade(step(kind)))


# ---------------------------------------------------------------- crystal caves

@sound('crystal_crack')
def _():
    dur = 1.0
    crack = clicks(0.12, 260, 0.006, 2500, 12000, (0.4, 1.0), 0.0015) * 1.3
    snap = hp(noise(0.05), 1500) * env_ad(0.05, 0.0005, 0.01)
    rings = glass(dur, 2100, 7, (1.0, 3.6), (0.08, 0.5))
    shards = np.zeros(int(SR * dur))
    for _ in range(9):                                                             # bits of crystal tinkling down
        shards += at(glass(0.3, rng.uniform(3000, 6000), 3, (1.0, 2.0), (0.03, 0.1)) * rng.uniform(0.1, 0.35),
                     rng.uniform(0.08, 0.6), dur)
    thump = osc(glide(140, 60, 0.15), None) * env_ad(0.15, 0.002, 0.04) * 0.6
    return fade(reverb(mix(at(snap, 0, dur), at(crack, 0, dur), rings * 0.5, shards, at(thump, 0, dur)), 0.6, 0.2), 0.001, 0.1)


@sound('ram_snort')
def _():
    dur = 0.6
    def puff(d, strength):
        nose = bp(noise(d), 280, 1400) * 0.9 + bp(noise(d), 1800, 3500) * 0.25
        return nose * env_ad(d, 0.01, d / 3.5) * strength
    grunt = voice(glide(115, 85, 0.22), VOWELS['uh'], 0.03) * env_bell(0.22, 0.2, 1.3) * 0.35
    return fade(mix(at(puff(0.14, 0.5), 0, dur), at(puff(0.3, 1.0), 0.17, dur), at(grunt, 0.16, dur)), 0.004, 0.05)


@sound('crystal_ding', peak_db=-2)
def _():
    dur = 1.4
    f = 1568.0                                          # G6, with a bell's inharmonic overtones
    ding = partials([f, f * 2.76, f * 5.40, f * 8.93, f * 0.5], [1.0, 0.45, 0.25, 0.1, 0.2], [0.7, 0.35, 0.18, 0.08, 0.5], dur)
    strike = hp(noise(0.01), 4000) * env_ad(0.01, 0.0002, 0.002) * 0.4
    return fade(reverb(mix(ding, strike), 0.9, 0.25, 6000), 0.0005, 0.2)


@sound('snail_slime', loop=True, peak_db=-3)
def _():
    def gen(d):
        t = T(d)
        slither = bp(noise(d), 180, 1100) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.7 * t) ** 2) * 0.5
        sticky = clicks(d, 7, 0.02, 500, 1800, (0.2, 0.7), 0.006)                    # little wet pops
        return slither + sticky * 0.8
    return seamless(gen, 2.4, 0.4)


@sound('bat_flutter', loop=True, peak_db=-3)
def _():
    def gen(d):
        x = np.zeros(int(SR * d))
        tm = 0.0
        while tm < d:                                                                 # about 11 wingbeats a second
            fd = 0.07
            flap = sweep_bp(noise(fd), glide(700, 2600, fd), q=1.8) * env_bell(fd, 0.35, 1.4)
            x += at(flap * rng.uniform(0.7, 1.0), tm, d)
            if rng.random() < 0.3:                                                    # the crystal wings chime faintly
                x += at(glass(0.12, 3800, 3, (1.0, 1.8), (0.02, 0.06)) * 0.12, tm + 0.02, d)
            tm += 1 / 11 * rng.uniform(0.92, 1.08)
        return x
    return seamless(gen, 1.0, 0.15)


@sound('quill_rattle', peak_db=-2)
def _():
    dur = 0.8
    ramp = np.linspace(0, 1, int(SR * dur)) ** 1.5                                    # builds up: it's the warning
    x = np.zeros(int(SR * dur))
    tm = 0.0
    while tm < dur:
        k = tm / dur
        x += at(glass(0.05, rng.uniform(2800, 5200), 2, (1.0, 1.6), (0.01, 0.03)) * rng.uniform(0.4, 1.0), tm, dur)
        tm += 1 / (25 + 120 * k ** 1.5)
    rustle = bp(noise(dur), 1500, 5000) * ramp * 0.25
    return fade(x * (0.2 + 0.8 * ramp) + rustle, 0.005, 0.03)


# ---------------------------------------------------------------- wasteland finale

@sound('shield_shatter')
def _():
    dur = 2.2
    thump = osc(glide(110, 38, 0.5), None) * env_ad(0.5, 0.002, 0.14) * 1.2
    crash = hp(noise(1.2), 1800) * env_ad(1.2, 0.001, 0.25) * 0.8
    shards = np.zeros(int(SR * dur))
    for _ in range(26):
        tm = rng.exponential(0.25)
        shards += at(glass(0.5, rng.uniform(2200, 7000), 3, (1.0, 2.2), (0.04, 0.25)) * rng.uniform(0.1, 0.45), tm, dur)
    drain = osc(glide(1800, 70, 1.3), None, 'saw') * env_ad(1.3, 0.005, 0.45)          # the shield's energy dying away
    drain = lp(drain, 2500) * 0.3
    return fade(reverb(mix(at(thump, 0, dur), at(crash, 0, dur), shards, at(drain, 0.02, dur)), 1.4, 0.3, 5000), 0.001, 0.3)


@sound('buzzard_screech')
def _():
    dur = 1.1
    f0 = glide(950, 560, dur) * (1 + 0.03 * np.sin(2 * np.pi * 7 * T(dur)))
    throat = voice(f0, VOWELS['e'], 0.15, 'saw') * env_bell(dur, 0.18, 1.2)
    rough = 1 + 0.7 * osc(73, dur, 'square')                                           # grinding, robotic edge
    ring = osc(glide(310, 240, dur), None)                                             # ring modulation = metal throat
    robot = throat * rough * 0.6 + throat * ring * 0.6
    robot = np.round(robot / (np.max(np.abs(robot)) + 1e-9) * 24) / 24                 # a little bit-crush
    servo = osc(glide(1800, 2600, 0.5), None, 'saw') * env_bell(0.5, 0.5, 1.5) * 0.08
    return fade(reverb(mix(lp(robot, 7000), at(servo, 0, dur)), 0.7, 0.2), 0.01, 0.12)


@sound('warp_in', peak_db=-2)
def _():
    dur = 0.55
    f = glide(160, 3200, 0.42)
    sweep = osc(f, None, 'saw') * 0.4 + osc(f * 1.5, None) * 0.3
    sweep = sweep_bp(sweep, glide(400, 6000, 0.42), q=2.0) * env_bell(0.42, 0.85, 1.6)
    sparkle = hp(noise(0.42), 5000) * (rng.random(int(SR * 0.42)) < 0.03) * np.linspace(0, 1, int(SR * 0.42))
    pop = osc(glide(900, 180, 0.12), None) * env_ad(0.12, 0.001, 0.03)
    return fade(reverb(mix(sweep, sparkle * 0.6, at(pop, 0.41, dur)), 0.4, 0.2), 0.002, 0.06)


@sound('crab_cheer')
def _():
    dur = 1.6
    x = np.zeros(int(SR * dur))
    for _ in range(11):                                                                # Eugene and his ten cousins
        vd = rng.uniform(0.45, 0.8)
        f0 = glide(rng.uniform(480, 700), rng.uniform(800, 1150), vd) * (1 + 0.06 * np.sin(2 * np.pi * rng.uniform(9, 14) * T(vd)))
        v = voice(f0, VOWELS[rng.choice(['e', 'i', 'a'])], 0.05, 'saw') * env_bell(vd, 0.35, 1.3)
        x += at(v * rng.uniform(0.25, 0.5), rng.uniform(0, 0.35), dur)
    clacks = np.zeros(int(SR * dur))
    tm = 0.0
    while tm < dur - 0.1:                                                              # claws clacking along
        c = hp(noise(0.012), 3000) * env_ad(0.012, 0.0003, 0.003) + partials([2900, 4300], [0.5, 0.3], [0.03, 0.02], 0.012)
        clacks += at(c * rng.uniform(0.3, 0.8), tm, dur)
        tm += rng.exponential(0.04)
    return fade(reverb(mix(lp(x, 6000), clacks * 0.35), 0.6, 0.2), 0.01, 0.15)


# ---------------------------------------------------------------- scanner upgrades (11-29)

@sound('disruptor_lock', peak_db=-3)
def _():
    # The Crystal Disruptor picks up a creature hiding as a crystal: a bright two-note crystal ping and a digital blip.
    dur = 0.7
    f = 1975.5                                                             # B6, then up a fifth
    p1 = fade(partials([f, f * 2.76, f * 5.4], [1.0, 0.35, 0.12], [0.25, 0.12, 0.06], 0.4), 0.0005, 0.15)
    p2 = fade(partials([f * 1.5, f * 1.5 * 2.76, f * 1.5 * 5.4], [1.0, 0.35, 0.12], [0.35, 0.15, 0.07], 0.55), 0.0005, 0.2)
    blip = osc(glide(900, 1400, 0.05), None, 'square') * env_ad(0.05, 0.001, 0.015) * 0.15
    return fade(reverb(mix(at(blip, 0, dur), at(p1, 0.01, dur), at(p2 * 0.9, 0.11, dur)), 0.5, 0.2, 7000), 0.0005, 0.1)


@sound('disruptor_zap', peak_db=-2)
def _():
    # It shakes the disguise loose: a tuning-fork hum swelling and wobbling faster, then a crystalline zap.
    dur = 1.2
    t = T(0.45)
    wob = 1 + 0.02 * np.sin(2 * np.pi * (6 + 30 * t) * t)
    fork = fade((osc(880 * wob, 0.45) + osc(1320 * wob, 0.45) * 0.5) * (t / 0.45) ** 1.5, 0.0, 0.03)
    zap = osc(glide(3200, 300, 0.25), None, 'saw') * env_ad(0.25, 0.001, 0.06)
    zap = lp(zap, 6000) * 0.5 + hp(noise(0.25), 3000) * env_ad(0.25, 0.0005, 0.03) * 0.5
    shimmer = fade(glass(0.7, 2600, 6, (1.0, 3.0), (0.06, 0.3)), 0.0005, 0.25) * 0.5
    return fade(reverb(mix(fork * 0.6, at(zap, 0.45, dur), at(shimmer, 0.46, dur)), 0.6, 0.25), 0.01, 0.15)


@sound('croak_pulse', peak_db=-2)
def _():
    # Croak Pulse: a deep toad croak through the scanner, then a sonar ping that rings out across the sand.
    dur = 2.0
    cd = 0.32
    f0 = glide(105, 82, cd) * (1 + 0.12 * np.sign(np.sin(2 * np.pi * 24 * T(cd))))    # the ribbit's rattle
    croak = voice(f0, VOWELS['o'], 0.03) * env_bell(cd, 0.25, 1.2)
    sub = osc(glide(70, 55, cd), None) * env_bell(cd, 0.3, 1.5) * 0.5
    ping = osc(glide(1350, 1150, 0.9), None) * env_ad(0.9, 0.002, 0.3)
    ping += osc(glide(2700, 2300, 0.9), None) * env_ad(0.9, 0.002, 0.15) * 0.2
    ping = fade(ping, 0.002, 0.3)
    x = mix(croak + sub, at(ping * 0.55, 0.3, dur))
    return fade(reverb(x, 1.6, 0.35, 5000), 0.005, 0.3)


# ---------------------------------------------------------------- write

def main():
    os.makedirs(OUT, exist_ok=True)
    for name, (fn, peak_db, loop, lufs, step_rms) in SOUNDS.items():
        x = np.asarray(fn(), dtype=float)
        if not np.all(np.isfinite(x)):
            raise ValueError(name + ' has NaN/inf')
        if lufs is not None:
            x = x * 10 ** ((lufs - loudness(x)) / 20)
        elif step_rms is not None:
            head = x[:int(SR * 0.2)]
            x = x / (np.sqrt(np.mean(head ** 2)) + 1e-12) * 10 ** (step_rms / 20)
        else:
            x = norm(x, peak_db)
        if np.max(np.abs(x)) > 10 ** (-1 / 20):                                    # never above -1 dBFS
            x = norm(x, -1.0)
        write_wav(os.path.join(OUT, name + '.wav'), x)
        print(f'{name:22s} {len(x) / SR:6.2f}s {"loop" if loop else ""}')
    print(len(SOUNDS), 'sounds')


if __name__ == '__main__':
    main()
