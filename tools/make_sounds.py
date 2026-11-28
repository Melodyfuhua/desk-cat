"""Generate original, local cartoon cat effects. Requires numpy only to rebuild assets."""
from pathlib import Path
import wave
import numpy as np

RATE = 44100
ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / 'assets' / 'sounds'
OUT.mkdir(parents=True, exist_ok=True)
rng = np.random.default_rng(71)


def envelope(t, duration, attack=.035, release=.08):
    return np.sin(np.minimum(t / attack, 1) * np.pi / 2) ** 2 * np.sin(
        np.minimum((duration - t) / release, 1) * np.pi / 2
    ) ** 2


def vocal(duration, pitch, formants, roughness=.1):
    t = np.arange(round(duration * RATE)) / RATE
    f0 = pitch(t)
    phase = 2 * np.pi * np.cumsum(f0) / RATE
    result = np.zeros_like(t)
    f1, f2 = formants(t)
    for harmonic in range(1, 31):
        freq = f0 * harmonic
        tract = .12 + 1.7 * np.exp(-.5 * ((freq - f1) / 180) ** 2)
        tract += .8 * np.exp(-.5 * ((freq - f2) / 260) ** 2)
        result += tract / harmonic ** .9 * np.sin(harmonic * phase + .06 * np.sin(phase / 2))
    result += roughness * np.sin(phase / 2) + .05 * rng.normal(size=len(t))
    return result * envelope(t, duration), t


def save(name, samples, peak=.48):
    samples = samples - np.mean(samples)
    samples = samples * (peak / max(np.max(np.abs(samples)), 1e-9))
    pcm = np.rint(np.clip(samples, -1, 1) * 32767).astype('<i2')
    with wave.open(str(OUT / name), 'wb') as stream:
        stream.setnchannels(1)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())
    return pcm.astype(float) / 32767


# A wavering low "oow-rrow-rrow" rather than a spoken phrase.
growl, t = vocal(
    1.05,
    lambda t: 153 + 24 * np.sin(2 * np.pi * 5.7 * t) + 35 * t,
    lambda t: (490 + 170 * np.sin(2 * np.pi * 5.7 * t), 1050 + 160 * np.sin(2 * np.pi * 5.7 * t)),
    .3,
)
growl *= .64 + .36 * np.sin(2 * np.pi * 5.7 * t) ** 2
growl = save('confront.wav', growl, .46)

# A short, breathy hiss as the new cat lunges.
t = np.arange(round(.34 * RATE)) / RATE
noise = rng.normal(size=len(t))
noise = np.convolve(noise, [1, -.85], mode='same')
hiss = save('hiss.wav', noise * envelope(t, .34, .018, .11), .33)

# A frightened, rising then falling cartoon meow.
yowl, t = vocal(
    .95,
    lambda t: np.interp(t, [0, .11, .3, .95], [460, 860, 720, 290]) + 22 * np.sin(2 * np.pi * 10 * t),
    lambda t: (np.interp(t, [0, .3, .95], [1050, 1450, 620]), np.interp(t, [0, .3, .95], [2100, 2700, 1250])),
    .12,
)
yowl = save('scared.wav', yowl, .45)

# A compact audition file; the application's cues use the animation timeline.
save('audition.wav', np.concatenate([growl, np.zeros(round(.12 * RATE)), hiss, yowl]), .46)
print('Generated 4 PCM mono WAV files at 44100 Hz.')
