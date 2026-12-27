"""Recreate the original synthesized effects in Temp/legacy-sounds for comparison. Needs numpy."""
from pathlib import Path
import wave

import numpy as np

RATE = 44100
EFFECTS = Path(__file__).parent.parent / "Temp/legacy-sounds"
EFFECTS.mkdir(parents=True, exist_ok=True)
random = np.random.default_rng(4)


def band(noise, low, high):
    """Only the frequencies in between, with soft edges. The result loops without a click."""
    spectrum = np.fft.rfft(noise)
    frequency = np.fft.rfftfreq(len(noise), 1 / RATE)
    spectrum *= 1 / (1 + (low / np.maximum(frequency, 1)) ** 4) / (1 + (frequency / high) ** 4)
    sound = np.fft.irfft(spectrum, len(noise))
    return sound / np.abs(sound).max()


def save(name, sound, loudness):
    sound = np.clip(sound / np.abs(sound).max() * loudness, -1, 1)
    with wave.open(str(EFFECTS / f"{name}.wav"), "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(RATE)
        file.writeframes((sound * 32767).astype("<i2").tobytes())


def sea_air(seconds=16):
    count = seconds * RATE
    t = np.arange(count) / count * 2 * np.pi  # Once around the loop
    noise = random.standard_normal(count)
    wash = 0.5 + 0.3 * np.sin(t * 3) + 0.2 * np.sin(t * 5 + 1)
    lap = np.maximum(np.sin(t * 9 + 0.8 * np.sin(t * 2)), 0) ** 6
    wind = 0.6 + 0.4 * np.sin(t * 2 + 2)
    return (band(noise, 90, 520) * wash + band(random.standard_normal(count), 400, 1900) * wind * 0.28
            + band(random.standard_normal(count), 900, 5200) * lap * 0.16)


def splash(seconds=2.2):
    count = int(seconds * RATE)
    t = np.arange(count) / RATE
    hit = band(random.standard_normal(count), 250, 6500) * np.exp(-t * 11) * np.minimum(t * 400, 1)
    drops = band(random.standard_normal(count), 1800, 9000) * np.exp(-np.abs(t - 0.45) * 5) * 0.16
    drops *= 0.4 + 0.6 * (random.random(count // 700 + 1).repeat(700)[:count] > 0.6)
    # The hole in the water closes with a deep gulp, and bubbles rise after it.
    gulp = np.sin(2 * np.pi * np.cumsum(70 + 190 * np.exp(-((t - 0.24) * 9) ** 2)) / RATE) * np.exp(-((t - 0.24) * 7) ** 2) * 0.75
    bubbles = np.zeros(count)
    for at in np.sort(random.uniform(0.35, 1.7, 26)):
        s = t - at
        pitch = random.uniform(330, 1100)
        bubbles += np.where(s > 0, np.sin(2 * np.pi * pitch * s * (1 + s * 5)) * np.exp(-np.maximum(s, 0) * 42), 0) * random.uniform(0.05, 0.2)
    fade = np.clip((seconds - t) * 4, 0, 1)
    return (hit + drops + gulp + bubbles) * fade


def tone(pitch, t):
    """A voice under water: a few soft overtones, for a pitch that may change over time."""
    phase = 2 * np.pi * np.cumsum(np.broadcast_to(pitch, t.shape)) / RATE
    return np.sin(phase) + 0.42 * np.sin(2 * phase + 0.4) + 0.2 * np.sin(3 * phase + 1) + 0.08 * np.sin(5 * phase)


def hurt(seconds=0.75):
    count = int(seconds * RATE)
    t = np.arange(count) / RATE
    # A blow that is felt more than heard, teeth, and a short yelp.
    blow = np.sin(2 * np.pi * np.cumsum(46 + 120 * np.exp(-t * 26)) / RATE) * np.exp(-t * 8)
    crunch = band(random.standard_normal(count), 500, 3800) * (np.exp(-t * 42) + 0.6 * np.exp(-np.maximum(t - 0.06, 0) * 48) * (t > 0.06))
    yelp = tone(210 + 260 * np.exp(-t * 7) + 14 * np.sin(2 * np.pi * 27 * t), t) * np.exp(-((t - 0.13) * 9) ** 2)
    ends = np.minimum(t * 900, 1) * np.clip((seconds - t) * 8, 0, 1)
    return np.tanh((1.1 * blow + 0.8 * crunch + 0.3 * yelp) * 1.5) * ends


def friend_dies(seconds=1.9):
    count = int(seconds * RATE)
    t = np.arange(count) / RATE
    sound = np.zeros(count)
    # Two sighs, the second lower, sinking away.
    for at, high, low, length, loud in ((0.0, 620, 440, 0.42, 1.0), (0.36, 470, 215, 1.05, 0.9)):
        s = np.clip((t - at) / length, 0, 1)
        pitch = low + (high - low) * (1 - s) ** 1.6 + 9 * np.sin(2 * np.pi * 5.6 * t) * s
        sound += tone(pitch, t) * np.sin(np.pi * s ** 0.55) ** 1.3 * loud * 0.4
    thud = np.sin(2 * np.pi * np.cumsum(50 + 70 * np.exp(-t * 20)) / RATE) * np.exp(-t * 7) * 0.7
    for at in np.sort(random.uniform(0.7, 1.6, 9)):
        s = np.maximum(t - at, 0)
        sound += np.sin(2 * np.pi * random.uniform(380, 760) * s * (1 + s * 6)) * np.exp(-s * 38) * (t > at) * 0.14
    echo = np.zeros(count)
    for delay, loud in ((0.11, 0.3), (0.23, 0.18), (0.37, 0.1)):
        shift = int(delay * RATE)
        echo[shift:] += sound[:-shift] * loud
    return (sound + echo + thud) * np.minimum(t * 200, 1) * np.clip((seconds - t) * 5, 0, 1)


save("sea_air", sea_air(), 0.6)
save("splash", splash(), 0.9)
save("hurt", hurt(), 0.92)
save("friend_dies", friend_dies(), 0.8)
