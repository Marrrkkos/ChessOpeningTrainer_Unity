# Rendert die Video-Figuren (cburnett-SVG) als 256-px-PNG mit transparentem Hintergrund über Edge headless.
import subprocess, os, pathlib
hier = pathlib.Path(__file__).resolve().parent
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_figuren")
for f in "wK wQ wR wB wN wP bK bQ bR bB bN bP".split():
    html = hier / f"_{f}.html"
    html.write_text(f'<!doctype html><html><head><style>html,body{{margin:0;background:transparent}}img{{width:256px;height:256px;display:block}}</style></head><body><img src="{f}.svg"></body></html>')
    subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}", "--default-background-color=00000000",
                    "--window-size=256,256", f"--screenshot={hier / (f + '.png')}", html.as_uri()], capture_output=True)
    html.unlink()
    print(f, (hier / (f + ".png")).exists())
