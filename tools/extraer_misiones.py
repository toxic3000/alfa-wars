# extraer_misiones.py: genera contenido/mapas-puntos.json y contenido/misiones.json (3.3: «llévame a esta misión»).
# - Misiones de historia en español y sus objetivos: API oficial (/v2/quests, /v2/stories, /v2/stories/seasons).
# - En qué lugares ocurre cada una: la ficha «Story infobox» de la wiki (id = el número de la misión en la API).
# - Dónde está cada lugar: las zonas y puntos del mapa de la API (en inglés para casar, en español para enseñar).
# Uso: python -I tools/extraer_misiones.py
import json, re, sys, time, urllib.parse, urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

SALIDA = Path(__file__).resolve().parent.parent / "src/AlfaWars/contenido/misiones.json"
API, WIKI = "https://api.guildwars2.com/v2/", "https://wiki.guildwars2.com/api.php?"

def pedir(url, veces=4):
    for i in range(veces):
        try:
            r = urllib.request.Request(url, headers={"User-Agent": "AlfaWars (herramienta de fans para GW2)"})
            return json.load(urllib.request.urlopen(r, timeout=60))
        except urllib.error.HTTPError as e:
            if e.code == 404: return None
            time.sleep(3 * (i + 1))
        except Exception:
            time.sleep(3 * (i + 1))
    return None

def wiki(**p):
    return pedir(WIKI + urllib.parse.urlencode({"format": "json", "formatversion": 2, **p}))

es = {q["id"]: q for q in pedir(API + "quests?ids=all&lang=es")}
en = {q["id"]: q for q in pedir(API + "quests?ids=all&lang=en")}
historias = {s["id"]: s for s in pedir(API + "stories?ids=all&lang=es")}
temporadas = {s["id"]: s for s in pedir(API + "stories/seasons?ids=all&lang=es")}
mapas = [m for m in pedir(API + "maps?ids=all&lang=en") if m["type"] == "Public" and m.get("region_id")]
print(len(es), "misiones,", len(mapas), "mapas")

# --- los mapas: cada uno en TODAS sus plantas y versiones (con solo la planta por defecto, Path of Fire entero da 404 y el
#     Umbral Verdeante sale vacío). Se juntan sus puntos y se guarda contenido/mapas-puntos.json.
def norma(t): return re.sub(r"\s+", " ", re.sub(r"\s*\((area|location|landmark|zone|map|point of interest|explorable|instance)\)$", "", t.strip().replace("’", "'"), flags=re.I)).lower()

def leer_mapa(t):
    m, f = t
    base = f"{API}continents/{m['continent_id']}/floors/{f}/regions/{m['region_id']}/maps/{m['id']}"
    en = pedir(base + "?lang=en")
    if en is None and m["continent_id"] == 1:   # 3.4: la API tiene algún mapa en otra región que la que dice (Monte Vorágine…)
        for reg in (8, 20, 4, 5, 10):
            base = f"{API}continents/1/floors/{f}/regions/{reg}/maps/{m['id']}"
            en = pedir(base + "?lang=en")
            if en: break
    return m, f, en, pedir(base + "?lang=es") if en else None

es_mapas = {m["id"]: m for m in pedir(API + "maps?ids=all&lang=es")}
grupos = {}
for m in mapas: grupos.setdefault((es_mapas[m["id"]]["name"], es_mapas[m["id"]]["region_name"]), []).append(m)
with ThreadPoolExecutor(6) as ex: leidos = list(ex.map(leer_mapa, [(m, f) for m in mapas for f in m["floors"]]))
lugares, puntos_mapas = {}, []
for (nombre, region), ms in sorted(grupos.items()):
    ids = {m["id"] for m in ms}
    canon = min(ids)
    rs = [(m, f, a, b) for m, f, a, b in leidos if m["id"] in ids and a and b]
    if not rs: continue
    cuanto = lambda r: sum(len(r.get(k, [])) for k in ("points_of_interest", "tasks", "skill_challenges", "mastery_points"))
    mejor = max(rs, key=lambda x: (cuanto(x[2]), x[0]["id"] == canon))
    rect = mejor[2]["continent_rect"]
    pts = {}
    def poner(tipo, i, nom, c, nivel=0, chat=None):
        if not (rect[0][0] - 5 <= c[0] <= rect[1][0] + 5 and rect[0][1] - 5 <= c[1] <= rect[1][1] + 5): return
        pts.setdefault((tipo, i), [tipo, i, nom or "", round(c[0], 1), round(c[1], 1), nivel, chat or ""])
    for m, f, a, b in [mejor] + [x for x in rs if x is not mejor]:
        def apuntar(n, x, y, nes, prio):
            if n and not any(l[0] == canon and abs(l[1] - x) + abs(l[2] - y) < 5 for l in lugares.get(norma(n), [])):
                lugares.setdefault(norma(n), []).append((canon, round(x), round(y), nes or n, prio))
        for k, s in a.get("sectors", {}).items(): apuntar(s.get("name"), *s["coord"], b["sectors"].get(k, {}).get("name"), 1)
        for k, s in a["points_of_interest"].items():
            e = b["points_of_interest"].get(k, {})
            apuntar(s.get("name"), *s["coord"], e.get("name"), 0)
            t = {"waypoint": 0, "landmark": 1, "vista": 2}.get(s["type"])
            if t is not None: poner(t, s["id"], e.get("name"), s["coord"], 0, s.get("chat_link"))
        for t in b["tasks"].values(): poner(3, t["id"], t["objective"], t["coord"], t["level"], t.get("chat_link"))
        for n, d in enumerate(b["skill_challenges"], 1):
            x = re.fullmatch(r"(\d+)-(\d+)", d.get("id") or "")
            poner(4, 1_000_000 + int(x[1]) * 1000 + int(x[2]) if x else n, "Desafío de héroe", d["coord"])
        for d in b.get("mastery_points", []): poner(5, d["id"], "Punto de dominio", d["coord"])
    apuntar(mejor[2]["name"], (rect[0][0] + rect[1][0]) / 2, (rect[0][1] + rect[1][1]) / 2, nombre, 2)
    v = [0]
    for q in sorted(pts.values(), key=lambda q: (q[0], q[1])):
        if not q[2]: v[0] += 1; q[2] = f"Vista {v[0]}" if q[0] == 2 else "Punto sin nombre"
    puntos_mapas.append({"id": canon, "c": mejor[0]["continent_id"], "f": mejor[1], "r": [round(x) for e in rect for x in e], "p": sorted(pts.values(), key=lambda q: (q[0], q[1]))})
(SALIDA.parent / "mapas-puntos.json").write_text(json.dumps(puntos_mapas, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
print(len(lugares), "lugares;", len(puntos_mapas), "mapas;", [sum(1 for m in puntos_mapas for q in m["p"] if q[0] == t) for t in range(6)], "por tipo")

# --- fichas de la wiki
fichas, cont = {}, {}
while True:
    d = wiki(action="query", generator="embeddedin", geititle="Template:Story infobox", geilimit=50, prop="revisions", rvprop="content", rvslots="main", **cont)
    for p in d.get("query", {}).get("pages", []):
        t = p.get("revisions", [{}])[0].get("slots", {}).get("main", {}).get("content", "")
        if (i := re.search(r"\{\{Story infobox(.*?)\n\}\}", t, re.S | re.I)) is None: continue
        c = {k.strip().lower(): v.strip() for k, v in re.findall(r"^\s*\|\s*([\w ]+?)\s*=(.*)$", i.group(1), re.M)}
        for n in re.findall(r"\d+", c.get("id", "")): fichas[int(n)] = (p["title"], c)
    if "continue" not in d: break
    cont = d["continue"]
print(len(fichas), "fichas de la wiki con número")

por_titulo = {t.lower(): i for i, (t, _) in fichas.items()}
por_titulo.update({q["name"].lower(): i for i, q in en.items() if i not in fichas})
salida, sin = [], []
for i, q in sorted(es.items()):
    titulo, c = fichas.get(i, (None, {}))
    nombres = [re.sub(r"\[\[(?:[^|\]]*\|)?([^\]]*)\]\]", r"\1", x).strip() for x in re.split(r"[;\n]|<br\s*/?>", c.get("location", ""))]
    paradas, mapa_ant = [], None
    cand = [lugares[norma(n)] for n in nombres if norma(n) in lugares]
    cuenta = {}
    for l in cand:
        for m in {x[0] for x in l}: cuenta[m] = cuenta.get(m, 0) + 1
    for l in cand:
        # el mapa más repetido entre los lugares de la misión; si empata, el del lugar anterior
        x = min(l, key=lambda x: (-cuenta[x[0]], x[0] != mapa_ant, x[4], x[0]))
        mapa_ant = x[0]
        if not any(p["m"] == x[0] and abs(p["x"] - x[1]) + abs(p["y"] - x[2]) < 5 for p in paradas):
            paradas.append({"m": x[0], "x": x[1], "y": x[2], "n": x[3], **({"z": 1} if x[4] == 2 else {})})
    if not paradas: sin.append((i, en[i]["name"], c.get("location", "-" if titulo else "SIN FICHA")))
    h = historias.get(q["story"], {})
    t = temporadas.get(h.get("season"), {})
    ant = [por_titulo[x.lower()] for x in (re.sub(r"\[\[(?:[^|\]]*\|)?([^\]]*)\]\]", r"\1", y).strip() for y in re.split(r";", c.get("prev", ""))) if x.lower() in por_titulo]
    salida.append({"id": i, "n": q["name"], "nivel": q.get("level", 0), "h": h.get("name", ""), "t": t.get("name", ""), "o": t.get("order", 0) * 1000 + h.get("order", 0),
                   "raza": h.get("races", []), "meta": [g["active"] for g in q.get("goals", []) if g.get("active")][:6], "ant": ant, "p": paradas})
SALIDA.write_text(json.dumps(salida, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
con = [s for s in salida if s["p"]]
print(f"{len(con)} de {len(salida)} misiones con sitio; {sum(1 for s in con if any('z' not in p for p in s['p']))} con sitio exacto; {sum(1 for s in salida if s['ant'])} con anterior; {SALIDA.stat().st_size//1024} KB")
for s in sin[:int(sys.argv[1]) if len(sys.argv) > 1 else 40]: print("  sin:", s)
