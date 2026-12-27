# App-Icon "Opening Forge", scharf: Die KI-Vorlage (ki_vorlage.png) wird in Flächen zerlegt
# (Hintergrund, Springer/Amboss hell + dunkel, Glutkante), die Konturen werden geglättet und jede Fläche
# flach in App-Farben neu gefüllt. Gerendert wird doppelt groß und dann verkleinert → saubere, glatte Kanten
# ohne KI-Unschärfe und Rauschen.
# Ausgabe: icon_1024 / icon_512 / icon_vordergrund / icon_hintergrund / icon_rund / icon_vorschau
import pathlib
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

hier = pathlib.Path(__file__).resolve().parent
GROESSE = 1024
SS = 2                              # Supersampling
INHALT_MITTE = (487, 501)           # Mitte von Springer + Amboss in der Vorlage
SKALA = 1.2                         # Inhalt füllt danach ca. 62 % der Höhe (Android-Schutzzone)

# App-Farben
HG_HELL, HG_DUNKEL = np.array([0x33, 0x26, 0x1C]), np.array([0x17, 0x11, 0x0D])
KOERPER = np.array([0x4A, 0x39, 0x2C])
KOERPER_HELL = np.array([0x5C, 0x47, 0x36])
GOLD = np.array([0xFF, 0xC4, 0x6B])
GLUT = (0xFF, 0x9A, 0x3C)

# --- 1) Vorlage zerlegen -------------------------------------------------------------------------
roh = Image.open(hier / "ki_vorlage.png").convert("RGB").filter(ImageFilter.MedianFilter(5))   # Rauschen weg
hsv = np.asarray(roh.convert("HSV")).astype(float)
farbton, saett, hell = hsv[..., 0] * 360 / 255, hsv[..., 1] / 255, hsv[..., 2]

# Kachel-Verlauf als Ebene schätzen; Springer/Amboss sind deutlich heller als dieser Verlauf
ys, xs = np.mgrid[0:1024, 0:1024]
hg = (xs > 160) & (xs < 860) & (ys > 160) & (ys < 860) & ~((xs > 255) & (xs < 725) & (ys > 215) & (ys < 800))
c = np.linalg.lstsq(np.stack([xs[hg], ys[hg], np.ones(hg.sum())], 1), hell[hg], rcond=None)[0]
abstand = hell - (c[0] * xs + c[1] * ys + c[2])

gold = (saett > 0.40) & (farbton > 8) & (farbton < 50) & (hell > 110)
nur_kachel = (xs > 150) & (xs < 875) & (ys > 150) & (ys < 875)          # Schatten/Rand außerhalb ignorieren
glutschein = (farbton < 60) & (saett > 0.15)                          # orange getönter Schein ist kein Körper
koerper = (abstand > 7) & ~gold & ~glutschein & nur_kachel

def oeffnen_schliessen(maske, n):
    """Flecken entfernen (öffnen) und kleine Lücken füllen (schließen)."""
    b = Image.fromarray((maske * 255).astype(np.uint8))
    b = b.filter(ImageFilter.MinFilter(n)).filter(ImageFilter.MaxFilter(n))
    b = b.filter(ImageFilter.MaxFilter(n)).filter(ImageFilter.MinFilter(n))
    return np.asarray(b) > 127

koerper = oeffnen_schliessen(koerper | gold, 7) & ~gold   # Gold mitnehmen, damit keine Spalte zwischen Kante und Körper bleibt

def weich(maske, radius):
    """Maske als weiche Fläche (0..1) – aus ihr wird beim Abtasten eine glatte Kontur."""
    return np.asarray(Image.fromarray((maske * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(radius))).astype(float) / 255

gold = oeffnen_schliessen(gold, 3)                       # einzelne Goldsprenkel weg
ebenen = {"gold": weich(gold, 2.4), "koerper": weich(koerper, 4.0)}

# --- 2) In Zielkoordinaten abtasten (bilinear), Kontur bei 0.5 ------------------------------------
N = GROESSE * SS
v, u = np.mgrid[0:N, 0:N].astype(float)
ox = INHALT_MITTE[0] + (u / SS - GROESSE / 2) / SKALA
oy = INHALT_MITTE[1] + (v / SS - GROESSE / 2) / SKALA

def abtasten(bild):
    x = np.clip(ox, 0, 1022.999); y = np.clip(oy, 0, 1022.999)
    x0 = x.astype(int); y0 = y.astype(int); fx = x - x0; fy = y - y0
    return (bild[y0, x0] * (1 - fx) * (1 - fy) + bild[y0, x0 + 1] * fx * (1 - fy)
            + bild[y0 + 1, x0] * (1 - fx) * fy + bild[y0 + 1, x0 + 1] * fx * fy)

flaeche = {k: abtasten(e) > 0.5 for k, e in ebenen.items()}

# Amboss neu gezeichnet (in der Vorlage hat er 3D-Schatten, die sich nicht sauber zerlegen lassen).
# Koordinaten im fertigen 1024er-Icon, an der Lage des Originals ausgemessen.
def bez(p0, c1, c2, p1, n=32):
    t = np.linspace(0, 1, n)[:, None]
    p0, c1, c2, p1 = map(np.array, (p0, c1, c2, p1))
    return list(map(tuple, (1-t)**3*p0 + 3*(1-t)**2*t*c1 + 3*(1-t)*t**2*c2 + t**3*p1))

def form(*teile):
    m = Image.new("L", (N, N), 0)
    punkte = [(x * SS, y * SS) for teil in teile for (x, y) in (teil if isinstance(teil, list) else [teil])]
    ImageDraw.Draw(m).polygon(punkte, fill=255)
    return np.asarray(m) > 127

AMBOSS_KOERPER = form(
    (418, 642), (764, 642), (764, 668),
    bez((764, 668), (740, 674), (676, 680), (650, 694)),
    bez((650, 694), (626, 708), (618, 732), (621, 752)),
    bez((621, 752), (624, 784), (660, 810), (695, 828)),
    (695, 855), (605, 855),
    bez((605, 855), (600, 818), (572, 800), (538, 800)),
    bez((538, 800), (504, 800), (476, 818), (471, 855)),
    (388, 855), (388, 830),
    bez((388, 830), (412, 816), (446, 806), (459, 776)),
    bez((459, 776), (462, 750), (436, 728), (422, 712)),
    (418, 696),
    bez((418, 704), (362, 712), (290, 702), (256, 652)),
    (256, 648))
AMBOSS_GOLD = (
    form((418, 634), (758, 634), (764, 637), (764, 643), (758, 646), (418, 646))                  # Oberkante
    | form((256, 648), (418, 640), (418, 664), bez((418, 664), (360, 666), (298, 662), (256, 652)))  # Horn
    | form((418, 642), (438, 642), (426, 706), (418, 700))                                          # Kante links
    | form(bez((390, 829), (412, 814), (440, 806), (452, 786)), (460, 790),
           bez((460, 790), (452, 812), (430, 824), (392, 834))))                                    # Fuß links
schnitt = v / SS < 625                                                                              # darüber: Springer aus der Vorlage
flaeche["koerper"] = (flaeche["koerper"] & schnitt) | AMBOSS_KOERPER
flaeche["gold"] = (flaeche["gold"] & schnitt) | AMBOSS_GOLD

# Kopf nachgezeichnet: Unterkiefer liegt in der Vorlage im Schatten und ging verloren (Schnauze wirkte spitz).
# Punkte im Ausschnitt-Raster des Kopfvergleichs gemessen (vergleich_kinn.png), hier ins Icon umgerechnet.
def k(*punkte):
    return [(335.6 + 0.6 * x, 294.8 + 0.6 * y) for x, y in punkte]

def linie(punkte, breite):
    m = Image.new("L", (N, N), 0)
    ImageDraw.Draw(m).line([(x * SS, y * SS) for x, y in punkte], fill=255, width=round(breite * SS), joint="curve")
    return np.asarray(m) > 127

KIEFER = form(*k((40, 236), (46, 262), (70, 286), (104, 304), (150, 304), (196, 290), (238, 268), (282, 246),
                 (306, 232), (306, 196), (200, 206), (100, 222)))
AUGE_FLAECHE = form(*k((172, 44), (258, 44), (258, 98), (172, 98)))
AUGE = form(*k(*[tuple(p) for p in bez((182, 80), (196, 62), (226, 50), (248, 52))],
               *[tuple(p) for p in bez((248, 52), (238, 70), (218, 86), (182, 80))]))
MUND = form(*k((90, 266), (146, 243), (152, 249), (104, 273)))
WANGE_GOLD = form(*k(*[tuple(p) for p in bez((224, 200), (256, 192), (312, 198), (372, 172))],
                     *[tuple(p) for p in bez((372, 172), (330, 236), (262, 244), (220, 214))]))
flaeche["koerper"] |= KIEFER | AUGE_FLAECHE
flaeche["gold"] |= WANGE_GOLD
flaeche["dunkel"] = AUGE | MUND

# Masken für logo_vektor.py (Vektor-Reinzeichnung)
(hier / "_masken").mkdir(exist_ok=True)
for name, maske in flaeche.items():
    Image.fromarray((maske * 255).astype(np.uint8)).save(hier / "_masken" / f"{name}.png")

# --- 3) Neu einfärben ----------------------------------------------------------------------------
t = np.clip((u + v) / (2 * N), 0, 1)[..., None]                       # Verlauf oben links → unten rechts
hintergrund = (HG_HELL * (1 - t) + HG_DUNKEL * t)

vorne = np.zeros((N, N, 4))
for maske, farbe in ((flaeche["koerper"], KOERPER), (flaeche["gold"], GOLD), (flaeche["dunkel"], HG_DUNKEL)):
    vorne[maske, :3] = farbe; vorne[maske, 3] = 255

def bild(arr, modus):
    return Image.fromarray(arr.clip(0, 255).astype(np.uint8), modus).resize((GROESSE, GROESSE), Image.LANCZOS)

vordergrund = bild(vorne, "RGBA")
# Glut: weicher Schein unter der Goldkante (das Einzige, was bewusst weich bleibt)
schein = Image.new("RGBA", (GROESSE, GROESSE), GLUT + (0,))
gold_maske = bild(np.where(flaeche["gold"], 255, 0).astype(float), "L")
schein.putalpha(gold_maske.filter(ImageFilter.GaussianBlur(18)).point(lambda a: int(a * 0.55)))
mit_schein = schein.copy(); mit_schein.alpha_composite(vordergrund)
vordergrund = mit_schein

hintergrund = bild(hintergrund, "RGB").convert("RGBA")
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
