# Erzeugt Brett-Schatten (9-Slice) und warmen App-Hintergrund (Lampenlicht + Vignette wie im Video-Look "Tisch")
import numpy as np
from PIL import Image, ImageFilter
import sys
ziel = sys.argv[1]
# Schatten: weiches schwarzes Rechteck, 256 px, Rand 96 = Slice
s = Image.new("L", (256, 256), 0)
s.paste(255, (80, 80, 176, 176))
s = s.filter(ImageFilter.GaussianBlur(26))
rgba = Image.merge("RGBA", [Image.new("L", s.size, 0)] * 3 + [s])
rgba.save(f"{ziel}/Brett/brett_schatten.png")
# Hintergrund 540x960
W, H = 540, 960
y, x = np.mgrid[0:H, 0:W].astype(np.float32)
v = y / H
oben, mitte, unten = np.array([0x22, 0x17, 0x0F]), np.array([0x19, 0x11, 0x0B]), np.array([0x0F, 0x0A, 0x07])
farbe = np.where(v[..., None] < 0.45, oben + (mitte - oben) * (v[..., None] / 0.45), mitte + (unten - mitte) * ((v[..., None] - 0.45) / 0.55))
# Lampenlicht über dem Brett
d = np.sqrt(((x - W * 0.5) / (W * 0.85)) ** 2 + ((y - H * 0.46) / (H * 0.42)) ** 2)
licht = np.clip(1 - d, 0, 1) ** 1.6
farbe = farbe + licht[..., None] * np.array([46, 26, 10]) * 0.55
# Vignette
dv = np.sqrt(((x - W * 0.5) / (W * 0.9)) ** 2 + ((y - H * 0.45) / (H * 0.72)) ** 2)
farbe = farbe * (1 - 0.45 * np.clip((dv - 0.5) / 0.6, 0, 1))[..., None]
# feines Rauschen gegen Farbstufen
farbe = farbe + np.random.default_rng(3).normal(0, 0.9, farbe.shape)
Image.fromarray(np.clip(farbe, 0, 255).astype(np.uint8), "RGB").save(f"{ziel}/hintergrund.png")
print("ok")
