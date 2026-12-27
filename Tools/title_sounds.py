"""Makes the sounds of the title: the air over the sea, and something that falls into it. Needs numpy."""
from pathlib import Path
import wave

import numpy as np

RATE = 44100
EFFECTS = Path(__file__).parent.parent / "Assets/Sound/Effects"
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


save("sea_air", sea_air(), 0.6)
save("splash", splash(), 0.9)
