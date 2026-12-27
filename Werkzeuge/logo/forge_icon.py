# App-Icon "Opening Forge" v2: glühender Springer, eigenhändig als Vektor gezeichnet (Proportionen frei nach
# einer KI-Skizze des Users). Flache Farbflächen mit klaren Kanten statt Airbrush.
# Ausgabe wie icon_rendern.py: icon_1024 / icon_512 / icon_vordergrund / icon_hintergrund / icon_rund / icon_vorschau
import os, pathlib, subprocess, sys
from PIL import Image, ImageDraw

hier = pathlib.Path(__file__).resolve().parent
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_icon")

# Umriss Springer (viewBox 512)
KOPF = """
M 228 112 C 236 124, 240 138, 238 150
C 214 154, 194 176, 178 198
C 170 208, 170 222, 180 228
L 196 231
C 204 238, 216 240, 228 234
C 240 228, 252 214, 262 198
C 268 222, 252 238, 230 256
C 208 274, 198 292, 202 308
C 204 316, 208 320, 212 322
L 318 322
C 330 300, 334 262, 332 228
C 330 190, 314 162, 288 146
C 274 138, 262 134, 252 136
L 258 110 L 248 138
C 244 128, 236 118, 228 112 Z"""
# Mähne / Schattenseite (wird auf den Umriss beschnitten)
MAEHNE = """
M 250 104 L 270 124 C 300 136, 340 170, 342 236 C 344 290, 330 316, 318 326 L 290 326
C 300 300, 304 262, 300 226 C 296 190, 280 160, 252 142 Z"""
# Lichtkante vorne am Kopf
LICHT = """
M 238 150 C 214 154, 194 176, 178 198 C 172 206, 171 214, 174 220
C 186 200, 206 176, 240 160 Z"""

HINTERGRUND = """
  <rect width="512" height="512" fill="#1F1813"/>
  <circle cx="256" cy="262" r="196" fill="#2B1D14"/>
  <circle cx="256" cy="262" r="150" fill="#3A2416"/>
"""

def vordergrund():
    return f"""
  <defs>
    <clipPath id="umriss"><path d="{KOPF}"/></clipPath>
    <linearGradient id="gold" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#FFD27A"/><stop offset="1" stop-color="#F29A3A"/>
    </linearGradient>
    <linearGradient id="sockel" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#E8862E"/><stop offset="1" stop-color="#B9581C"/>
    </linearGradient>
  </defs>
  <g>
    <path d="{KOPF}" fill="url(#gold)"/>
    <g clip-path="url(#umriss)">
      <path d="{MAEHNE}" fill="#D9742A"/>
      <path d="{LICHT}" fill="#FFE6A8"/>
    </g>
    <circle cx="214" cy="178" r="5" fill="#7A3A12"/>
    <circle cx="183" cy="212" r="2.6" fill="#7A3A12"/>
    <path d="M 182 226 Q 191 229 200 229" fill="none" stroke="#7A3A12" stroke-width="3" stroke-linecap="round"/>
    <!-- Sockel: Kragen, Bauch, Platte -->
    <rect x="200" y="326" width="128" height="14" rx="7" fill="url(#sockel)"/>
    <path d="M 206 344 L 322 344 C 326 360, 336 370, 342 378 L 186 378 C 192 370, 202 360, 206 344 Z" fill="url(#sockel)"/>
    <rect x="176" y="382" width="176" height="20" rx="6" fill="#A84E18"/>
    <!-- Funken -->
    <g fill="#FFB24F">
      <path d="M 360 150 l 7 -18 l 7 18 l -7 8 z"/>
      <path d="M 388 196 l 5 -12 l 5 12 l -5 6 z"/>
      <path d="M 352 112 l 4 -9 l 4 9 l -4 4 z"/>
      <path d="M 150 262 l 4 -10 l 4 10 l -4 5 z"/>
    </g>
  </g>
"""

def svg(inhalt):
    return f'<svg xmlns="http://www.w3.org/2000/svg" width="1024" height="1024" viewBox="0 0 512 512">{inhalt}</svg>'

def rendern(name, inhalt):
    html = hier / f"_{name}.html"
    html.write_text(f'<html><body style="margin:0;background:transparent">{svg(inhalt)}</body></html>', encoding="utf-8")
    ziel = hier / f"{name}.png"
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}",
                    "--default-background-color=00000000", f"--screenshot={ziel}", "--window-size=1024,1024", html.as_uri()],
                   check=True, timeout=60)
    html.unlink()
    return ziel

if __name__ == "__main__":
    nur_entwurf = "--entwurf" in sys.argv
    voll = rendern("forge_entwurf" if nur_entwurf else "icon_1024", HINTERGRUND + vordergrund())
    if not nur_entwurf:
        rendern("icon_vordergrund", vordergrund())
        rendern("icon_hintergrund", HINTERGRUND)
        bild = Image.open(voll).convert("RGBA")
        bild.resize((512, 512), Image.LANCZOS).save(hier / "icon_512.png")
        for name, form in (("icon_vorschau", "eckig"), ("icon_rund", "rund")):
            maske = Image.new("L", bild.size, 0)
            d = ImageDraw.Draw(maske)
            d.rounded_rectangle([0, 0, 1023, 1023], radius=230, fill=255) if form == "eckig" else d.ellipse([0, 0, 1023, 1023], fill=255)
            aus = Image.new("RGBA", bild.size, (0, 0, 0, 0)); aus.paste(bild, mask=maske); aus.save(hier / f"{name}.png")
    print("fertig")
