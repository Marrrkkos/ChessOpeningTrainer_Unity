# 08.12.: Einheitliches Linien-Icon-Set (24er-Raster, Strich 2, runde Enden) – weiß, wird in Unity eingefärbt.
# Ersetzt die gemischten Icons (dickes Zahnrad, dünnes Buch, Clip-Art-Kreise der Aktionsbuttons).
# Rendern über Edge headless (wie Werkzeuge/brett/figuren_rendern.py), Ausgabe direkt nach Assets/Ressources/UI/Design/Icons.
import math, os, pathlib, subprocess

hier = pathlib.Path(__file__).resolve().parent
ziel = hier.parent.parent / "Assets" / "Ressources" / "UI" / "Design" / "Icons"
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_icons")
PX = 128


def zahnrad():
    zaehne, ra, ri = 8, 10.2, 7.6
    pkte = []
    for i in range(zaehne):
        w = 2 * math.pi * i / zaehne
        for dw, r in ((-0.20, ri), (-0.13, ra), (0.13, ra), (0.20, ri)):
            pkte.append((12 + r * math.cos(w + dw), 12 + r * math.sin(w + dw)))
    d = "M" + " L".join(f"{x:.2f} {y:.2f}" for x, y in pkte) + "Z"
    return f'<path d="{d}"/><circle cx="12" cy="12" r="3.2"/>'


ICONS = {
    "pfeil_zurueck": '<path d="M19 12H5"/><path d="M11 18l-6-6 6-6"/>',
    "zahnrad": zahnrad(),
    "buch": '<path d="M2.5 5h5.5a4 4 0 0 1 4 4v11a3 3 0 0 0-3-3H2.5z"/><path d="M21.5 5H16a4 4 0 0 0-4 4v11a3 3 0 0 1 3-3h6.5z"/>',
    "datenbank": '<ellipse cx="12" cy="5.5" rx="8" ry="3"/><path d="M4 5.5v13c0 1.66 3.58 3 8 3s8-1.34 8-3v-13"/><path d="M4 12c0 1.66 3.58 3 8 3s8-1.34 8-3"/>',
    "chevron_l": '<path d="M15 18l-6-6 6-6"/>',
    "chevron_r": '<path d="M9 18l6-6-6-6"/>',
    "chevron_ll": '<path d="M12 18l-6-6 6-6"/><path d="M18.5 18l-6-6 6-6"/>',
    "chevron_rr": '<path d="M12 18l6-6-6-6"/><path d="M5.5 18l6-6-6-6"/>',
    "drehen": '<path d="M20 11a8 8 0 0 0-14.2-4.9L3.5 8.5"/><path d="M3.5 3.5v5h5"/><path d="M4 13a8 8 0 0 0 14.2 4.9l2.3-2.4"/><path d="M20.5 20.5v-5h-5"/>',
    "muell": '<path d="M3.5 6.5h17"/><path d="M18.5 6.5V19a2 2 0 0 1-2 2h-9a2 2 0 0 1-2-2V6.5"/><path d="M8.5 6.5V4.5a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v2"/><path d="M10 11v6"/><path d="M14 11v6"/>',
    "icon_start": '<path d="M7.5 4.8v14.4a.8.8 0 0 0 1.2.7l11.3-7.2a.8.8 0 0 0 0-1.4L8.7 4.1a.8.8 0 0 0-1.2.7z"/>',
    "icon_speichern": '<path d="M20 6.5L9.5 17 4 11.5"/>',
    "icon_loeschen": '<path d="M3.5 6.5h17"/><path d="M18.5 6.5V19a2 2 0 0 1-2 2h-9a2 2 0 0 1-2-2V6.5"/><path d="M8.5 6.5V4.5a2 2 0 0 1 2-2h3a2 2 0 0 1 2 2v2"/><path d="M10 11v6"/><path d="M14 11v6"/>',
    "plus": '<path d="M12 5v14"/><path d="M5 12h14"/>',
}

for name, inhalt in ICONS.items():
    svg = (f'<svg xmlns="http://www.w3.org/2000/svg" width="{PX}" height="{PX}" viewBox="0 0 24 24" fill="none" stroke="#fff" '
           f'stroke-width="2" stroke-linecap="round" stroke-linejoin="round">{inhalt}</svg>')
    html = hier / f"_{name}.html"
    html.write_text(f'<!doctype html><html><head><style>html,body{{margin:0;background:transparent}}svg{{display:block}}</style></head><body>{svg}</body></html>')
    aus = ziel / f"{name}.png"
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}", "--default-background-color=00000000",
                    f"--window-size={PX},{PX}", f"--screenshot={aus}", html.as_uri()], capture_output=True)
    html.unlink()
    print(name, aus.exists())
