"""Every small sound of the app once, one after the other, for listening without a headset (Phase 6.5).

  blender -b --python-exit-code 1 --python Tools/Art/mix_object_preview.py -- <Assets/Audio/Perfume> <out.wav>

The files as they are, at the volumes the app gives them, all raised by the same amount as in mix_sound_preview.py so both
can be compared. Prints the second at which each one starts.
"""
import sys
import wave

import numpy as np

source, out = sys.argv[sys.argv.index("--") + 1:][:2]
RATE, WIND = 48000, 0.4
SOUNDS = (("Button_Click", 0.6), ("Cap_Click", 1), ("Glass_Clink", 1), ("Spray_Hiss", 1), ("Cedar_Tone", 0.35), ("Naseberry_Bloom", 0.45),
          ("Magnolia_Breath", 0.2), ("Magnolia_Bloom", 0.25), ("Magnolia_Pad", 0.12), ("Mojave/Mojave_Raven_2", 0.4 * 6 / 22), ("RoomTone", 0.18))

parts, at = [np.zeros(RATE)], 1.0
for name, volume in SOUNDS:
    with wave.open(f"{source}/{name}.wav") as f:
        rate, a = f.getframerate(), np.frombuffer(f.readframes(f.getnframes()), "<i2") / 32768
        assert f.getnchannels() == 1 and f.getsampwidth() == 2, name
    a = np.interp(np.arange(int(len(a) * RATE / rate)) * rate / RATE, np.arange(len(a)), a) * volume / WIND
    print(f"SOUND {at:5.1f} s  {name}  {len(a) / RATE:.1f} s long, volume {volume:.2f}, peak {20 * np.log10(np.abs(a).max()):.1f} dB")
    length = int(np.ceil(len(a) / RATE + 1.5)) * RATE
    parts.append(np.pad(a, (0, length - len(a))))
    at += length / RATE
mix = np.concatenate(parts)
peak = np.abs(mix).max()
# One factor for all of them, only if the loudest would clip.
mix /= max(1, peak / 0.95)
print(f"SOUND all lowered by {20 * np.log10(max(1, peak / 0.95)):.1f} dB")
with wave.open(out, "wb") as f:
    f.setnchannels(1), f.setsampwidth(2), f.setframerate(RATE)
    f.writeframes((mix * 32767).astype("<i2").tobytes())
