# Rendert logo_test.svg per Edge headless nach Assets/Ressources/UI/Design/logo_test.png (1024 px)
import os, pathlib, subprocess, shutil
hier = pathlib.Path(__file__).parent
edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
profil = os.path.join(os.environ.get("TEMP", str(hier)), "edge_logo")
svg = (hier / "logo_test.svg").read_text(encoding="utf8")
html = hier / "_logo.html"
html.write_text(f'<html><body style="margin:0;background:transparent">{svg}</body></html>', encoding="utf8")
ziel = hier / "logo_test.png"
subprocess.run([edge, "--headless=new", "--disable-gpu", "--hide-scrollbars", f"--user-data-dir={profil}", "--default-background-color=00000000",
                f"--screenshot={ziel}", "--window-size=1024,1024", html.as_uri()], check=True, timeout=60)
html.unlink()
shutil.copy(ziel, hier.parent.parent / "Assets/Ressources/UI/Design/logo_test.png")
print(ziel)
