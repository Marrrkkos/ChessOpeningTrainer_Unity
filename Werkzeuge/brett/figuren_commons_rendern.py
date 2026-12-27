# 08.12.2026: Verkaufsfähige Figuren – Cburnett-Originale von Wikimedia Commons (Datei:Chess_?lt45.svg / ?dt45.svg),
# dort vom Urheber u. a. unter der 3-Klausel-BSD-Lizenz angeboten. Wir wählen BSD (siehe Assets/Ressources/PieceSets/01_Video/QUELLE.txt).
# Rendert 256-px-PNGs mit transparentem Hintergrund über Edge headless direkt in das App-Figurenset (gleiche Dateinamen = gleiche GUIDs).
import os, pathlib, re, subprocess

hier = pathlib.Path(__file__).resolve().parent
quelle = hier / "commons_bsd"
ziel = hier.parent.parent / "Assets" / "Ressources" / "PieceSets" / "01_Video"
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_figuren")
PX = 256

for farbe, c in (("w", "l"), ("b", "d")):
    for art in "KQRBNP":
        svg = (quelle / f"Chess_{art.lower()}{c}t45.svg").read_text(encoding="utf-8")
        # Commons-Dateien haben nur width/height 45 ohne viewBox -> zum Skalieren viewBox setzen
        svg = re.sub(r'width="45"\s+height="45"', f'width="{PX}" height="{PX}" viewBox="0 0 45 45"', svg, count=1)
        assert "viewBox" in svg, art + c
        svg = svg[svg.index("<svg"):]
        html = hier / f"_{farbe}{art}.html"
        html.write_text(f'<!doctype html><html><head><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style></head><body>{svg}</body></html>', encoding="utf-8")
        aus = ziel / f"{farbe}{art}.png"
        subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}", "--default-background-color=00000000",
                        f"--window-size={PX},{PX}", f"--screenshot={aus}", html.as_uri()], capture_output=True)
        html.unlink()
        print(aus.name, aus.exists())
