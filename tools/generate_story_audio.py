# Sounds for the final demo's story moments (Shubh). Run from the repo root:
#   python tools/generate_story_audio.py   -> LastDelivery/Assets/Resources/Audio/monitor_beep.wav, bridge_rumble.wav, water_rush.wav
# monitor_beep: the heart monitor from her hospital room (bedside cards, story notes, the ending).
import wave
import numpy as np

RATE = 44100
OUT = "LastDelivery/Assets/Resources/Audio"

def save(name, samples):
    data = (np.clip(samples, -1, 1) * 32767 * 0.8).astype(np.int16)
    with wave.open(f"{OUT}/{name}.wav", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes(data.tobytes())

t = np.arange(int(RATE * 0.22)) / RATE
env = np.minimum(1, t / 0.005) * np.exp(-t * 18)
beep = (np.sin(2 * np.pi * 980 * t) * 0.7 + np.sin(2 * np.pi * 1960 * t) * 0.15) * env
save("monitor_beep", beep)
print("wrote monitor_beep.wav")

# bridge_rumble: Friday, halfway across Mill Bridge. A deep groan that builds, with wood and steel cracking.
rng = np.random.default_rng(385)
dur = 2.8
t = np.arange(int(RATE * dur)) / RATE
noise = rng.standard_normal(t.size)
low = np.convolve(noise, np.ones(400) / 400, mode="same") * 9          # very low rumble
groan = np.sin(2 * np.pi * (42 + 18 * t) * t) * 0.5 + np.sin(2 * np.pi * (63 + 10 * t) * t) * 0.25
env = np.minimum(1, t / 1.6) * np.minimum(1, (dur - t) / 0.4)
rumble = (low + groan) * env
for at in (0.7, 1.15, 1.4, 1.9, 2.2):                                 # cracks
    i0 = int(at * RATE)
    n = int(0.12 * RATE)
    crack = rng.standard_normal(n) * np.exp(-np.arange(n) / RATE * 40) * 1.4
    rumble[i0:i0 + n] += crack[: max(0, min(n, rumble.size - i0))]
save("bridge_rumble", rumble / np.max(np.abs(rumble)))
print("wrote bridge_rumble.wav")

# water_rush: the river coming up over everything. Filtered noise that swells, then a deep muffled hold.
dur = 3.2
t = np.arange(int(RATE * dur)) / RATE
noise = rng.standard_normal(t.size)
mid = np.convolve(noise, np.ones(18) / 18, mode="same")
deep = np.convolve(noise, np.ones(240) / 240, mode="same") * 6
swell = np.minimum(1, t / 0.5) * np.exp(-np.maximum(0, t - 0.9) * 1.1)
under = np.minimum(1, np.maximum(0, t - 0.6) / 0.6) * np.minimum(1, (dur - t) / 0.8)
water = mid * swell * 1.2 + deep * under * 0.8
save("water_rush", water / np.max(np.abs(water)))
print("wrote water_rush.wav")
