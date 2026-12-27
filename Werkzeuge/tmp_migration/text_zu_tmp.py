# 08.12.: Legacy-Text -> TextMeshProUGUI direkt in den YAML-Dateien (Szenen + Prefabs).
# Die fileID der Komponente bleibt gleich -> alle Referenzen (auch über Prefab-Grenzen) bleiben erhalten.
# Prefab-Overrides (m_Text, m_FontData.*) werden auf die TMP-Feldnamen umgeschrieben.
# Texte, die ein InputField benutzt (textComponent/placeholder), bleiben Legacy (InputField braucht Text).
# Aufruf: python text_zu_tmp.py <Projektordner> [--trocken]
import json, os, re, sys

TEXT_GUID = "5f7201a12d95ffc409449d95f23cf332"
TMP_GUID = "f4688fdb7df04437aeb418b961361dc5"
INPUT_GUID = "d199490a83bb2b844b9695cbf13b01ef"
MASKE = 0x7FFFFFFFFFFFFFFF

# Inter-TTF -> Inter-SDF (Rest -> Regular)
SCHRIFT = {
    "e7ac47daa9ac73442b2ddacb1377a9b8": "a0cfc98e9955d4142869bd8791aee6fd",
    "d30a24bba4a66d649ad5db16f4361bc6": "31182a05efb345549af8e711b57d9596",
    "d3e19066b2ca39b45b98e7b994ae9d83": "7232925bffad84448b3004b0a0eb3037",
    "d8de7facf33bd8a45872ad1840a323bf": "5a6edbbeb1e59b1429396977762a29b9",
}
REGULAR = "a0cfc98e9955d4142869bd8791aee6fd"

projekt = sys.argv[1]
trocken = "--trocken" in sys.argv
assets = os.path.join(projekt, "Assets")

dateien = []
for wurzel, ordner, namen in os.walk(assets):
    if "_Recovery" in wurzel:
        continue
    for n in namen:
        if n.endswith(".prefab") or n.endswith(".unity"):
            dateien.append(os.path.join(wurzel, n))


def guid_von(pfad):
    with open(pfad + ".meta", encoding="utf-8") as f:
        return re.search(r"guid: (\w+)", f.read()).group(1)


KOPF = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?")


def zerlegen(text):
    """-> Liste [kopfzeile|None, [zeilen]]"""
    docs, aktuell = [], [None, []]
    for z in text.split("\n"):
        if z.startswith("--- !u!"):
            docs.append(aktuell)
            aktuell = [z, []]
        else:
            aktuell[1].append(z)
    docs.append(aktuell)
    return docs


inhalt = {}
for d in dateien:
    with open(d, encoding="utf-8", newline="") as f:
        inhalt[d] = f.read()

guids = {d: guid_von(d) for d in dateien}
pfad_von_guid = {g: d for d, g in guids.items()}
geparst = {d: zerlegen(inhalt[d].replace("\r\n", "\n")) for d in dateien}


def ist_text(body):
    return any(l.startswith("  m_Script:") and TEXT_GUID in l for l in body)


def feld(body, name):
    for l in body:
        if l.startswith("  " + name + ":"):
            return l.split(":", 1)[1].strip()
    return None


# Texte, die von InputFields benutzt werden (gleiche Datei)
geschuetzt = {}
for d, docs in geparst.items():
    s = set()
    for kopf, body in docs:
        if kopf and any(INPUT_GUID in l for l in body if l.startswith("  m_Script:")):
            for l in body:
                m = re.match(r"  (m_TextComponent|m_Placeholder): \{fileID: (-?\d+)\}", l)
                if m and m.group(2) != "0":
                    s.add(int(m.group(2)))
    geschuetzt[d] = s

# eigene Text-IDs je Datei
eigene = {}
for d, docs in geparst.items():
    ids = set()
    for kopf, body in docs:
        if not kopf:
            continue
        m = KOPF.match(kopf)
        if m.group(1) == "114" and not m.group(3) and ist_text(body):
            fid = int(m.group(2))
            if fid not in geschuetzt[d]:
                ids.add(fid)
    eigene[d] = ids

# alle Text-IDs eines Prefabs inkl. verschachtelter Prefabs
_memo = {}


def alle_ids(guid, tiefe=0):
    if guid in _memo:
        return _memo[guid]
    d = pfad_von_guid.get(guid)
    if d is None or tiefe > 10:
        return set()
    ids = set(eigene[d])
    for kopf, body in geparst[d]:
        if not kopf:
            continue
        m = KOPF.match(kopf)
        if m.group(1) == "1001":   # PrefabInstance
            p = int(m.group(2))
            src = None
            for l in body:
                mm = re.match(r"  m_SourcePrefab: \{fileID: \d+, guid: (\w+)", l)
                if mm:
                    src = mm.group(1)
            if src:
                for t in alle_ids(src, tiefe + 1):
                    ids.add((p ^ t) & MASKE)
    _memo[guid] = ids
    return ids


# Plausibilitätsprüfung der XOR-Regel an „stripped“-Einträgen
pruef_ok = pruef_n = 0
for d, docs in geparst.items():
    for kopf, body in docs:
        if kopf and KOPF.match(kopf).group(3):
            fid = int(KOPF.match(kopf).group(2))
            cs = re.search(r"m_CorrespondingSourceObject: \{fileID: (-?\d+)", "\n".join(body))
            pi = re.search(r"m_PrefabInstance: \{fileID: (-?\d+)", "\n".join(body))
            if cs and pi:
                pruef_n += 1
                if ((int(pi.group(1)) ^ int(cs.group(1))) & MASKE) == fid:
                    pruef_ok += 1
                elif pruef_n - pruef_ok < 4:
                    print("  abweichend:", os.path.basename(d), fid, pi.group(1), cs.group(1))
print(f"XOR-Regel: {pruef_ok}/{pruef_n} stripped-Einträge passen")


def farbe(s):
    m = re.search(r"r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+), a: ([\d.e-]+)", s)
    return [float(x) for x in m.groups()] if m else [1, 1, 1, 1]


def ausrichtung(a):
    a = int(a)
    return [1, 2, 4][a % 3], [256, 512, 1024][a // 3]


def text_wert(body):
    """m_Text auslesen (einzeilig oder mehrzeilig, quoted/plain) per PyYAML."""
    import yaml
    i = next(k for k, l in enumerate(body) if l.startswith("  m_Text:"))
    stueck = [body[i]]
    for l in body[i + 1:]:
        if l.startswith("  m_"):
            break
        stueck.append(l)
    return yaml.safe_load("\n".join(stueck))["m_Text"] or ""


def konvertieren(body):
    kopf_teil = []
    for l in body:
        if l.startswith("  m_Material:"):
            break
        if l.startswith("  m_Script:"):
            l = f"  m_Script: {{fileID: 11500000, guid: {TMP_GUID}, type: 3}}"
        if l.startswith("  m_EditorClassIdentifier:"):
            l = "  m_EditorClassIdentifier: Unity.TextMeshPro::TMPro.TextMeshProUGUI"
        kopf_teil.append(l)
    fd = {}
    infd = False
    for l in body:
        if l.startswith("  m_FontData:"):
            infd = True
            continue
        if infd:
            if l.startswith("    "):
                k, v = l.strip().split(":", 1)
                fd[k] = v.strip()
            else:
                infd = False
    r, g, b, a = farbe(feld(body, "m_Color") or "")
    gm = re.search(r"guid: (\w+)", fd.get("m_Font", ""))
    schrift = SCHRIFT.get(gm.group(1) if gm else "", REGULAR)
    h, v = ausrichtung(fd.get("m_Alignment", "0"))
    groesse = float(fd.get("m_FontSize", "14"))
    stil = int(fd.get("m_FontStyle", "0"))
    tmp_stil = {0: 0, 1: 1, 2: 2, 3: 3}.get(stil, 0)
    umbruch = 0 if fd.get("m_HorizontalOverflow", "0") == "1" else 1
    ueberlauf = 0 if fd.get("m_VerticalOverflow", "0") == "1" else 3   # Truncate wie Legacy
    rgba = (int(round(a * 255)) << 24) | (int(round(b * 255)) << 16) | (int(round(g * 255)) << 8) | int(round(r * 255))
    txt = text_wert(body)
    neu = kopf_teil + [
        "  m_Material: {fileID: 0}",
        f"  m_Color: {{r: 1, g: 1, b: 1, a: 1}}",
        f"  m_RaycastTarget: {feld(body, 'm_RaycastTarget') or '1'}",
        "  m_RaycastPadding: {x: 0, y: 0, z: 0, w: 0}",
        f"  m_Maskable: {feld(body, 'm_Maskable') or '1'}",
        "  m_OnCullStateChanged:",
        "    m_PersistentCalls:",
        "      m_Calls: []",
        "  m_text: " + json.dumps(txt, ensure_ascii=True),
        "  m_isRightToLeft: 0",
        f"  m_fontAsset: {{fileID: 11400000, guid: {schrift}, type: 2}}",
        "  m_sharedMaterial: {fileID: 0}",
        "  m_fontSharedMaterials: []",
        "  m_fontMaterial: {fileID: 0}",
        "  m_fontMaterials: []",
        "  m_fontColor32:",
        "    serializedVersion: 2",
        f"    rgba: {rgba}",
        f"  m_fontColor: {{r: {r}, g: {g}, b: {b}, a: {a}}}",
        "  m_enableVertexGradient: 0",
        "  m_colorMode: 3",
        f"  m_fontSize: {groesse}",
        f"  m_fontSizeBase: {groesse}",
        "  m_fontWeight: 400",
        f"  m_enableAutoSizing: {fd.get('m_BestFit', '0')}",
        f"  m_fontSizeMin: {fd.get('m_MinSize', '10')}",
        f"  m_fontSizeMax: {fd.get('m_MaxSize', '72')}",
        f"  m_fontStyle: {tmp_stil}",
        f"  m_HorizontalAlignment: {h}",
        f"  m_VerticalAlignment: {v}",
        "  m_textAlignment: 65535",
        "  m_characterSpacing: 0",
        "  m_wordSpacing: 0",
        f"  m_lineSpacing: 0",
        "  m_lineSpacingMax: 0",
        "  m_paragraphSpacing: 0",
        "  m_charWidthMaxAdj: 0",
        f"  m_TextWrappingMode: {umbruch}",
        "  m_wordWrappingRatios: 0.4",
        f"  m_overflowMode: {ueberlauf}",
        "  m_enableKerning: 1",
        "  m_enableExtraPadding: 0",
        "  checkPaddingRequired: 0",
        f"  m_isRichText: {fd.get('m_RichText', '1')}",
        "  m_EmojiFallbackSupport: 1",
        "  m_parseCtrlCharacters: 1",
        "  m_isOrthographic: 1",
        "  m_isCullingEnabled: 0",
        "  m_horizontalMapping: 0",
        "  m_verticalMapping: 0",
        "  m_uvLineOffset: 0",
        "  m_geometrySortingOrder: 0",
        "  m_IsTextObjectScaleStatic: 0",
        "  m_VertexBufferAutoSizeReduction: 0",
        "  m_useMaxVisibleDescender: 1",
        "  m_pageToDisplay: 1",
        "  m_margin: {x: 0, y: 0, z: 0, w: 0}",
        "  m_isUsingLegacyAnimationComponent: 0",
        "  m_isVolumetricText: 0",
        "  m_hasFontAssetChanged: 0",
        "  m_baseMaterial: {fileID: 0}",
        "  m_maskOffset: {x: 0, y: 0, z: 0, w: 0}",
    ]
    return neu


def override_umschreiben(eintrag):
    """eintrag = Zeilen eines m_Modifications-Elements -> Liste neuer Einträge (Zeilenlisten)"""
    pp = eintrag[1].split("propertyPath:", 1)[1].strip()
    val_zeilen = eintrag[2:-1]
    obj = eintrag[-1]
    val = val_zeilen[0].split("value:", 1)[1].strip() if val_zeilen else ""

    def e(p, v=None, o=None):
        z = [eintrag[0], f"      propertyPath: {p}"]
        if v is None:
            z += val_zeilen
        else:
            z.append(f"      value: {v}")
        z.append(o if o is not None else obj)
        return z

    if pp == "m_Text":
        return [e("m_text")]
    if pp.startswith("m_Color."):
        return [e(pp), e("m_fontColor." + pp.split(".", 1)[1])]
    if pp == "m_FontData.m_FontSize":
        return [e("m_fontSize"), e("m_fontSizeBase")]
    if pp == "m_FontData.m_Font":
        gm = re.search(r"guid: (\w+)", obj)
        sg = SCHRIFT.get(gm.group(1) if gm else "", REGULAR)
        return [e("m_fontAsset", "", f"      objectReference: {{fileID: 11400000, guid: {sg}, type: 2}}")]
    if pp == "m_FontData.m_Alignment":
        h, v = ausrichtung(val or "0")
        return [e("m_HorizontalAlignment", str(h)), e("m_VerticalAlignment", str(v))]
    if pp == "m_FontData.m_BestFit":
        return [e("m_enableAutoSizing")]
    if pp == "m_FontData.m_MinSize":
        return [e("m_fontSizeMin")]
    if pp == "m_FontData.m_MaxSize":
        return [e("m_fontSizeMax")]
    if pp == "m_FontData.m_HorizontalOverflow":
        return [e("m_TextWrappingMode", "0" if val == "1" else "1")]
    if pp == "m_FontData.m_VerticalOverflow":
        return [e("m_overflowMode", "0" if val == "1" else "3")]
    if pp == "m_FontData.m_RichText":
        return [e("m_isRichText")]
    if pp.startswith("m_FontData."):
        return []
    return [eintrag]


statistik = {}
for d, docs in geparst.items():
    n_text = n_ovr = 0
    for doc in docs:
        kopf, body = doc
        if not kopf:
            continue
        m = KOPF.match(kopf)
        fid = int(m.group(2))
        if m.group(1) == "114" and not m.group(3) and fid in eigene[d]:
            doc[1] = konvertieren(body)
            n_text += 1
        elif m.group(1) == "1001":
            # m_Modifications umschreiben
            neu, i = [], 0
            while i < len(body):
                l = body[i]
                mt = re.match(r"    - target: \{fileID: (-?\d+), guid: (\w+)", l)
                if mt:
                    j = i + 1
                    while j < len(body) and not body[j].startswith("    - ") and body[j].startswith("      "):
                        j += 1
                    eintrag = body[i:j]
                    if int(mt.group(1)) in alle_ids(mt.group(2)) and len(eintrag) >= 4:
                        ersatz = override_umschreiben(eintrag)
                        for z in ersatz:
                            neu += z
                        n_ovr += 1
                    else:
                        neu += eintrag
                    i = j
                else:
                    neu.append(l)
                    i += 1
            doc[1] = neu
    statistik[d] = (n_text, n_ovr, len(geschuetzt[d]))
    if n_text or n_ovr:
        text = "\n".join(("\n".join([k] + b) if k else "\n".join(b)) for k, b in docs)
        if "\r\n" in inhalt[d]:
            text = text.replace("\n", "\r\n")
        if not trocken:
            with open(d, "w", encoding="utf-8", newline="") as f:
                f.write(text)

for d, (a, b, c) in statistik.items():
    if a or b or c:
        print(f"{os.path.relpath(d, projekt)}: {a} Texte, {b} Overrides, {c} InputField-Texte bleiben Legacy")
print("trocken" if trocken else "geschrieben")
