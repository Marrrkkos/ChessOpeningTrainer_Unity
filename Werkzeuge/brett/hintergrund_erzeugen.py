# Erzeugt Assets/Ressources/UI/Design/hintergrund.png: Grundton 15100C, warmer Lichtschein hinter dem Brett, Vignette, Dither gegen Banding.
import numpy as np
from PIL import Image
B, H = 1080, 1920
y, x = np.mgrid[0:H, 0:B].astype(np.float32)
basis = np.array([0x15, 0x10, 0x0C], np.float32)
licht = np.array([0x30, 0x23, 0x17], np.float32)   # Mitte des Scheins
rand = np.array([0x0C, 0x09, 0x07], np.float32)    # Ecken
# Lichtschein: Ellipse um die Brettmitte (~y 1000)
d = np.sqrt(((x - 540) / 980) ** 2 + ((y - 1000) / 1150) ** 2)
schein = np.clip(1 - d, 0, 1) ** 1.1
# Vignette: zu den Ecken dunkler
v = np.sqrt(((x - 540) / 540) ** 2 + ((y - 960) / 960) ** 2) / 1.414
vig = np.clip((v - 0.45) / 0.55, 0, 1) ** 1.5
farbe = basis[None, None] + (licht - basis)[None, None] * schein[..., None]
farbe = farbe + (rand - farbe) * vig[..., None]
farbe += np.random.default_rng(1).uniform(-0.5, 0.5, (H, B, 1))
Image.fromarray(np.clip(np.round(farbe), 0, 255).astype(np.uint8)).save("Assets/Ressources/UI/Design/hintergrund.png")
print("ok")
