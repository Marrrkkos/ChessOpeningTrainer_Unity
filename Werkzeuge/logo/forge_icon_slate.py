# App-Icon "Opening Forge" v3 (Slate): dunkelgrauer Springer auf Amboss, orange Glut-Kanten und glühende Mähne.
# Look frei nach einer KI-Skizze des Users, Formen eigenhändig gezeichnet (Springer-Umriss aus forge_icon.py).
# Ausgabe wie forge_icon.py: icon_1024 / icon_512 / icon_vordergrund / icon_hintergrund / icon_rund / icon_vorschau
import sys
from PIL import Image, ImageDraw
from forge_icon import KOPF, hier, rendern

GLUT = "#FF8A1E"
GLUT_HELL = "#FFB35C"
STAHL = "#434954"
STAHL_DUNKEL = "#2C3037"

# Springer etwas kleiner und tiefer, damit er auf dem Amboss steht (Fuß bei y = 300)
SPRINGER = 'transform="translate(24 10) scale(0.9)"'

AMBOSS = """
M 150 300 L 356 300 L 356 326 L 322 326
C 300 322, 288 334, 288 350 C 288 362, 298 370, 314 374 L 318 392
L 196 392 L 200 374 C 216 370, 226 362, 226 350 C 226 334, 214 322, 196 318
C 176 322, 150 316, 130 304 Z"""

HINTERGRUND = """
  <defs>
    <linearGradient id="platte" x1="0" y1="0" x2="1" y2="1">
      <stop offset="0" stop-color="#262A31"/><stop offset="1" stop-color="#15171B"/>
    </linearGradient>
  </defs>
  <rect width="512" height="512" fill="url(#platte)"/>
"""

def vordergrund():
    return f"""
  <defs>
    <filter id="schein" x="-30%" y="-30%" width="160%" height="160%">
      <feGaussianBlur stdDeviation="6"/>
    </filter>
    <linearGradient id="maehne" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="{GLUT_HELL}"/><stop offset="1" stop-color="{GLUT}"/>
    </linearGradient>
  </defs>
  <g transform="translate(256 262) scale(1.12) translate(-243 -252)">
  <!-- Mähne: Glutbogen hinter dem Springer, mit leichtem Schein -->
  <g {SPRINGER}>
    <path d="M 264 122 C 300 124, 344 160, 346 228 C 348 272, 340 304, 330 322" fill="none" stroke="{GLUT}" stroke-width="16" stroke-linecap="round" filter="url(#schein)" opacity="0.7"/>
    <path d="M 264 122 C 300 124, 344 160, 346 228 C 348 272, 340 304, 330 322" fill="none" stroke="url(#maehne)" stroke-width="14" stroke-linecap="round"/>
    <!-- Lichtkante: orange Kopie leicht nach links versetzt, darüber der Stahl -->
    <path d="{KOPF}" fill="{GLUT}" transform="translate(-6 -1)"/>
    <path d="{KOPF}" fill="{STAHL}"/>
    <!-- Auge und Nüster -->
    <path d="M 206 178 L 222 172 L 218 182 Z" fill="#15171B"/>
    <circle cx="183" cy="212" r="3" fill="#15171B"/>
  </g>
  <!-- Amboss: Glutkante oben und links, Körper in Stahl, Schattenseite rechts -->
  <path d="{AMBOSS}" fill="{GLUT}" transform="translate(-4 -5)"/>
  <path d="{AMBOSS}" fill="{STAHL}"/>
  <path d="M 226 393 C 236 378, 278 378, 288 393 Z" fill="#1A1D22"/>
  </g>
"""

if __name__ == "__main__":
    entwurf = "--entwurf" in sys.argv
    voll = rendern("forge_entwurf" if entwurf else "icon_1024", HINTERGRUND + vordergrund())
    if not entwurf:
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
