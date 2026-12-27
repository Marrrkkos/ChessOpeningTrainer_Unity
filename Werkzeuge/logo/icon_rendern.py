# App-Icon "Opening Forge" / "Eröffnungsschmiede": Springer (Cburnett, BSD) auf goldenem Amboss mit Funken.
# Rendert per Edge headless:
#   icon_1024.png          komplettes Icon, randlos (Play Store / Unity)
#   icon_512.png           Play-Store-Icon (512 x 512)
#   icon_vordergrund.png   Android Adaptive Icon: Vordergrund (transparent)
#   icon_hintergrund.png   Android Adaptive Icon: Hintergrund
#   icon_vorschau.png      wie auf dem Handy (abgerundet), nur zum Ansehen
import os, pathlib, re, subprocess
from PIL import Image, ImageDraw

hier = pathlib.Path(__file__).resolve().parent
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_icon")

# Springer aus dem App-Figurenset (nur die <g>-Gruppe), Kontur warm-dunkel statt schwarz
springer = (hier.parent / "brett" / "commons_bsd" / "Chess_nlt45.svg").read_text(encoding="utf-8")
springer = springer[springer.index("<g"):springer.rindex("</svg>")]
springer = springer.replace("#ffffff", "#FFF8EE").replace("#000000", "#1F1813")

HINTERGRUND = """
  <defs>
    <radialGradient id="bg" cx="50%" cy="58%" r="70%">
      <stop offset="0" stop-color="#3A2A1E"/><stop offset="1" stop-color="#140E0A"/>
    </radialGradient>
  </defs>
  <rect width="512" height="512" fill="url(#bg)"/>
"""

VORDERGRUND = f"""
  <defs>
    <radialGradient id="glut" cx="50%" cy="50%" r="50%">
      <stop offset="0" stop-color="#FF9A3C" stop-opacity="0.45"/><stop offset="1" stop-color="#FF9A3C" stop-opacity="0"/>
    </radialGradient>
    <linearGradient id="gold" x1="0" y1="0" x2="0" y2="1">
      <stop offset="0" stop-color="#FFD58A"/><stop offset="0.45" stop-color="#F2B25A"/><stop offset="1" stop-color="#B8792C"/>
    </linearGradient>
  </defs>
  <g transform="translate(0 -24)">
    <!-- Glut hinter dem Springer -->
    <ellipse cx="256" cy="300" rx="210" ry="170" fill="url(#glut)"/>
    <!-- Amboss -->
    <path d="M 92 314 L 408 310 L 408 350 L 360 350 Q 332 356 330 384 L 330 404 Q 352 414 372 430 L 372 448
             L 148 448 L 148 430 Q 168 414 190 404 L 190 384 Q 188 358 168 352 Q 120 348 92 314 Z"
          fill="url(#gold)" stroke="#1F1813" stroke-width="6" stroke-linejoin="round"/>
    <path d="M 110 318 L 400 315" stroke="#FFE7B8" stroke-width="5" stroke-linecap="round" opacity="0.8"/>
    <!-- Funken -->
    <g stroke="#FFC46B" stroke-linecap="round">
      <path d="M 150 292 L 112 262" stroke-width="9"/>
      <path d="M 132 312 L 84 300" stroke-width="7"/>
      <path d="M 362 290 L 400 256" stroke-width="9"/>
      <path d="M 384 306 L 430 290" stroke-width="7"/>
    </g>
    <g fill="#FFD58A">
      <circle cx="98" cy="246" r="6"/><circle cx="140" cy="214" r="5"/><circle cx="416" cy="236" r="6"/><circle cx="444" cy="270" r="4"/>
    </g>
    <!-- Springer, Fuß auf dem Amboss -->
    <g transform="translate(120 70) scale(6.2)">{springer}</g>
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

voll = rendern("icon_1024", HINTERGRUND + VORDERGRUND)
rendern("icon_vordergrund", VORDERGRUND)
rendern("icon_hintergrund", HINTERGRUND)

bild = Image.open(voll).convert("RGBA")
bild.resize((512, 512), Image.LANCZOS).save(hier / "icon_512.png")

# Vorschau mit abgerundeten Ecken (so ungefähr schneidet Android es zu)
maske = Image.new("L", bild.size, 0)
ImageDraw.Draw(maske).rounded_rectangle([0, 0, 1023, 1023], radius=230, fill=255)
vorschau = Image.new("RGBA", bild.size, (0, 0, 0, 0)); vorschau.paste(bild, mask=maske)
vorschau.save(hier / "icon_vorschau.png")
print("fertig")
