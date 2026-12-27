# App-Icon aus der KI-Vorlage des Users (ki_vorlage.png, 1024 px, Kachel mit Schatten auf dunklem Grund).
# Macht daraus ein randloses Icon: Kachel-Hintergrund wird als glatter Verlauf nachgebaut und über den ganzen
# Rand gezogen, Springer + Amboss werden mittig und etwas größer daraufgesetzt (weicher Übergang).
# Ausgabe: icon_1024 / icon_512 / icon_vordergrund / icon_hintergrund / icon_rund / icon_vorschau
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

hier = pathlib.Path(__file__).resolve().parent

# App-Farben: Grau → Walnussbraun (wie der App-Hintergrund #1F1813), Orange → Gold (#FFC46B). Helligkeit bleibt.
APP_FARBEN = True

def umfaerben(bild):
    h, s, v = [np.asarray(k).astype(float) for k in bild.convert("HSV").split()]
    s /= 255
    w = np.clip((s - 0.25) / 0.3, 0, 1)          # 0 = grau, 1 = orange
    h = (1 - w) * 18 + w * 25                     # 26° Braun bzw. 35° warmes Gold (Skala 0–255)
    s = (1 - w) * 0.40 + w * (s * 0.80)
    v = np.clip(v * (1 + 0.10 * w), 0, 255)       # Glut etwas heller, damit Gold leuchtet (Brauntöne nicht abdunkeln: sonst verschwindet der Springer)
    hsv = np.stack([h, s * 255, v], axis=-1).astype(np.uint8)
    return Image.fromarray(hsv, "HSV").convert("RGB")

quelle = Image.open(hier / "ki_vorlage.png").convert("RGB")
if APP_FARBEN:
    quelle = umfaerben(quelle)
vorlage = np.asarray(quelle).astype(float)

# Inhalt (Springer + Amboss) in der Vorlage und Ausschnitt, der sicher innerhalb der Kachel liegt
INHALT_MITTE = (487, 501)
AUSSCHNITT = (175, 189, 799, 813)   # x0, y0, x1, y1
GROESSE = 1024
SKALA = 1.2                          # Inhalt füllt danach ca. 62 % der Höhe (passt in die Android-Schutzzone)

# 1) Kachel-Verlauf als Ebene r/g/b = a*x + b*y + c anpassen (nur Hintergrundpixel, Inhalt ausgespart)
ys, xs = np.mgrid[0:1024, 0:1024]
hg = (xs > 160) & (xs < 860) & (ys > 160) & (ys < 860) & ~((xs > 255) & (xs < 725) & (ys > 215) & (ys < 800))
A = np.stack([xs[hg], ys[hg], np.ones(hg.sum())], axis=1)
ebene = [np.linalg.lstsq(A, vorlage[..., k][hg], rcond=None)[0] for k in range(3)]

# 2) Hintergrund für das neue Icon: derselbe Verlauf, auf die neuen Koordinaten umgerechnet
u, v = np.mgrid[0:GROESSE, 0:GROESSE][::-1]
ox = INHALT_MITTE[0] + (u - GROESSE / 2) / SKALA
oy = INHALT_MITTE[1] + (v - GROESSE / 2) / SKALA
hintergrund = np.stack([e[0] * ox + e[1] * oy + e[2] for e in ebene], axis=-1).clip(0, 255).astype(np.uint8)
hintergrund = Image.fromarray(hintergrund, "RGB").convert("RGBA")

# 3) Inhalt: Ausschnitt skaliert in die Mitte, Ränder weich auslaufend
x0, y0, x1, y1 = AUSSCHNITT
teil = quelle.convert("RGBA").crop(AUSSCHNITT)
b, h = round((x1 - x0) * SKALA), round((y1 - y0) * SKALA)
teil = teil.resize((b, h), Image.LANCZOS)
maske = Image.new("L", (b, h), 0)
ImageDraw.Draw(maske).rectangle([40, 40, b - 41, h - 41], fill=255)
teil.putalpha(maske.filter(ImageFilter.GaussianBlur(22)))
links = round(GROESSE / 2 - (INHALT_MITTE[0] - x0) * SKALA)
oben = round(GROESSE / 2 - (INHALT_MITTE[1] - y0) * SKALA)

vordergrund = Image.new("RGBA", (GROESSE, GROESSE), (0, 0, 0, 0))
vordergrund.alpha_composite(teil, (links, oben))
voll = hintergrund.copy(); voll.alpha_composite(vordergrund)

voll.save(hier / "icon_1024.png")
voll.resize((512, 512), Image.LANCZOS).save(hier / "icon_512.png")
vordergrund.save(hier / "icon_vordergrund.png")
hintergrund.save(hier / "icon_hintergrund.png")
for name, form in (("icon_vorschau", "eckig"), ("icon_rund", "rund")):
    m = Image.new("L", voll.size, 0); d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, GROESSE - 1, GROESSE - 1], radius=230, fill=255) if form == "eckig" else d.ellipse([0, 0, GROESSE - 1, GROESSE - 1], fill=255)
    aus = Image.new("RGBA", voll.size, (0, 0, 0, 0)); aus.paste(voll, mask=m); aus.save(hier / f"{name}.png")
print("fertig")
