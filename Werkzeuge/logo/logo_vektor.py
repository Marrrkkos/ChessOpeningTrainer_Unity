# Vektor-Reinzeichnung des App-Icons "Opening Forge".
# Liest die Flächen-Masken aus ki_icon_klar.py (_masken/*.png), zieht ihre Konturen nach (Marching Squares),
# glättet sie, entfernt Kleinkram und baut daraus echte SVG-Pfade. Dazu: Körper mit Licht/Schatten,
# Gold mit Verlauf, Glut als Schein. Gerendert per Edge headless.
# Ausgabe: logo.svg (Vektor-Master) + icon_1024 / icon_512 / icon_vordergrund / icon_hintergrund / icon_rund / icon_vorschau
import os, pathlib, subprocess
import numpy as np
from PIL import Image, ImageDraw

hier = pathlib.Path(__file__).resolve().parent
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_icon")
MASKEN_SKALA = 2                      # Masken sind 2048 px, das SVG hat 1024er-Koordinaten

# Lose Teile, die rausfliegen (Mittelpunkt in diesem Rechteck): der Goldstreifen vor dem Ohr
ENTFERNEN = [("gold", (410, 210, 485, 275))]

# --- Konturen ------------------------------------------------------------------------------------
FAELLE = {1: [("l", "b")], 2: [("b", "r")], 3: [("l", "r")], 4: [("t", "r")], 5: [("l", "t"), ("b", "r")],
          6: [("t", "b")], 7: [("l", "t")], 8: [("l", "t")], 9: [("t", "b")], 10: [("t", "r"), ("l", "b")],
          11: [("t", "r")], 12: [("l", "r")], 13: [("b", "r")], 14: [("l", "b")]}

def konturen(maske):
    m = np.pad(maske, 1)
    tl, tr, br, bl = m[:-1, :-1], m[:-1, 1:], m[1:, 1:], m[1:, :-1]
    fall = tl * 8 + tr * 4 + br * 2 + bl
    nachbarn = {}
    for f, kanten in FAELLE.items():
        ys, xs = np.nonzero(fall == f)
        for y, x in zip(ys.tolist(), xs.tolist()):
            pkt = {"t": (2 * x + 1, 2 * y), "r": (2 * x + 2, 2 * y + 1), "b": (2 * x + 1, 2 * y + 2), "l": (2 * x, 2 * y + 1)}
            for a, b in kanten:
                nachbarn.setdefault(pkt[a], []).append(pkt[b]); nachbarn.setdefault(pkt[b], []).append(pkt[a])
    schleifen, besucht = [], set()
    for start in nachbarn:
        if start in besucht: continue
        weg, vorher, jetzt = [start], None, start
        besucht.add(start)
        while True:
            weiter = [n for n in nachbarn[jetzt] if n != vorher and n not in besucht]
            if not weiter: break
            vorher, jetzt = jetzt, weiter[0]
            besucht.add(jetzt); weg.append(jetzt)
        if len(weg) > 8:
            schleifen.append((np.array(weg, float) / 2 - 1) / MASKEN_SKALA)   # zurück in 1024er-Koordinaten
    return schleifen

def flaeche_von(p):
    x, y = p[:, 0], p[:, 1]
    return 0.5 * abs(np.dot(x, np.roll(y, 1)) - np.dot(y, np.roll(x, 1)))

def glaetten(p, sigma):
    n = len(p); r = int(3 * sigma)
    k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); k /= k.sum()
    erw = np.concatenate([p[-r:], p, p[:r]])
    return np.stack([np.convolve(erw[:, i], k, mode="valid") for i in range(2)], 1)[:n]

def pfad(p, schritt=6):
    p = p[::schritt]
    n = len(p); d = []
    d.append(f"M {p[0][0]:.1f} {p[0][1]:.1f}")
    for i in range(n):
        p0, p1, p2, p3 = p[i - 1], p[i], p[(i + 1) % n], p[(i + 2) % n]
        c1 = p1 + (p2 - p0) / 6; c2 = p2 - (p3 - p1) / 6
        d.append(f"C {c1[0]:.1f} {c1[1]:.1f} {c2[0]:.1f} {c2[1]:.1f} {p2[0]:.1f} {p2[1]:.1f}")
    return " ".join(d) + " Z"

def ebene(name, sigma, min_flaeche):
    maske = np.asarray(Image.open(hier / "_masken" / f"{name}.png")) > 127
    teile = []
    for s in konturen(maske):
        if flaeche_von(s) < min_flaeche: continue
        mx, my = s.mean(0)
        if any(n == name and x0 < mx < x1 and y0 < my < y1 for n, (x0, y0, x1, y1) in ENTFERNEN): continue
        teile.append(pfad(glaetten(s, sigma * MASKEN_SKALA)))
    return " ".join(teile)

KOERPER = ebene("koerper", 6.0, 60)
GOLD = ebene("gold", 9.0, 40)
DUNKEL = ebene("dunkel", 1.0, 10)

# --- SVG -----------------------------------------------------------------------------------------
HINTERGRUND = """
  <linearGradient id="hg" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#36281D"/><stop offset="1" stop-color="#150F0B"/></linearGradient>
  <radialGradient id="hof" cx="0.52" cy="0.48" r="0.42"><stop offset="0" stop-color="#6A4424" stop-opacity="0.55"/><stop offset="1" stop-color="#6A4424" stop-opacity="0"/></radialGradient>
"""
def svg(mit_hintergrund=True, mit_vordergrund=True):
    teile = [f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 1024 1024"><defs>{HINTERGRUND}',
             """
  <linearGradient id="koerper" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#5F4939"/><stop offset="1" stop-color="#3C2D22"/></linearGradient>
  <linearGradient id="seite" x1="0" y1="0" x2="1" y2="0"><stop offset="0.35" stop-color="#000" stop-opacity="0"/><stop offset="1" stop-color="#000" stop-opacity="0.28"/></linearGradient>
  <linearGradient id="gold" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#FFDA96"/><stop offset="0.55" stop-color="#FFC46B"/><stop offset="1" stop-color="#EE9B45"/></linearGradient>
  <filter id="schein" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="16"/></filter>
  <filter id="schatten" x="-20%" y="-20%" width="140%" height="140%"><feGaussianBlur stdDeviation="10"/></filter>
""", f'<clipPath id="koerperclip"><path d="{KOERPER}" fill-rule="evenodd"/></clipPath></defs>']
    if mit_hintergrund:
        teile.append('<rect width="1024" height="1024" fill="url(#hg)"/><rect width="1024" height="1024" fill="url(#hof)"/>')
    if mit_vordergrund:
        teile.append(f"""
  <path d="{KOERPER}" fill-rule="evenodd" fill="#000" opacity="0.45" filter="url(#schatten)" transform="translate(6 14)"/>
  <path d="{GOLD}" fill-rule="evenodd" fill="#FF9A3C" opacity="0.55" filter="url(#schein)"/>
  <path d="{KOERPER}" fill-rule="evenodd" fill="url(#koerper)"/>
  <rect width="1024" height="1024" fill="url(#seite)" clip-path="url(#koerperclip)"/>
  <path d="{GOLD}" fill-rule="evenodd" fill="url(#gold)"/>
  <path d="{DUNKEL}" fill-rule="evenodd" fill="#1E1610"/>
""")
    teile.append("</svg>")
    return "".join(teile)

def rendern(name, inhalt):
    html = hier / f"_{name}.html"
    html.write_text(f'<html><body style="margin:0;background:transparent">{inhalt}</body></html>', encoding="utf-8")
    ziel = hier / f"{name}.png"
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}",
                    "--default-background-color=00000000", f"--screenshot={ziel}", "--window-size=1024,1024", html.as_uri()],
                   check=True, timeout=60)
    html.unlink()
    return ziel

(hier / "logo.svg").write_text(svg(), encoding="utf-8")
voll = rendern("icon_1024", svg())
rendern("icon_vordergrund", svg(mit_hintergrund=False))
rendern("icon_hintergrund", svg(mit_vordergrund=False))
bild = Image.open(voll).convert("RGBA")
bild.resize((512, 512), Image.LANCZOS).save(hier / "icon_512.png")
for name, form in (("icon_vorschau", "eckig"), ("icon_rund", "rund")):
    m = Image.new("L", bild.size, 0); d = ImageDraw.Draw(m)
    d.rounded_rectangle([0, 0, 1023, 1023], radius=230, fill=255) if form == "eckig" else d.ellipse([0, 0, 1023, 1023], fill=255)
    aus = Image.new("RGBA", bild.size, (0, 0, 0, 0)); aus.paste(bild, mask=m); aus.save(hier / f"{name}.png")
print("fertig", len(KOERPER), len(GOLD), len(DUNKEL))
