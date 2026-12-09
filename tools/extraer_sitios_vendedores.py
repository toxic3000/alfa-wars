"""Saca contenido/vendedores-sitios.json: dónde está cada vendedor (mapa y punto), para que «Llévame» te guíe hasta él.

De la wiki (GNU FDL 1.2): el vendedor «está en» una zona (Located in), y la zona tiene su número de sector del juego (Has sector id).
De la API oficial: el sector dice en qué mapa está y sus coordenadas. Uso (desde la raíz):  python -I tools/extraer_sitios_vendedores.py
"""
import json, time, urllib.request, urllib.parse
from pathlib import Path

RAIZ = Path(__file__).resolve().parent.parent
FUENTES = RAIZ / "src" / "AlfaWars" / "contenido" / "fuentes-wiki.json"
SALIDA = RAIZ / "src" / "AlfaWars" / "contenido" / "vendedores-sitios.json"
UA = {"User-Agent": "AlfaWars-herramientas"}

def wiki(params):
    params = dict(params, format="json")
    for intento in range(4):
        try:
            r = urllib.request.Request("https://wiki.guildwars2.com/api.php?" + urllib.parse.urlencode(params), headers=UA)
            return json.load(urllib.request.urlopen(r, timeout=90))
        except Exception as e:
            print("  reintento", intento + 1, e); time.sleep(5 * (intento + 1))
    raise SystemExit("la wiki no responde")

def api(ruta):
    r = urllib.request.Request("https://api.guildwars2.com/v2/" + ruta, headers=UA)
    return json.load(urllib.request.urlopen(r, timeout=120))

def preguntar(paginas, prop):
    """{página: [valores de prop]} en tandas de 12 (con más, la wiki corta la consulta)."""
    out = {}
    paginas = sorted(paginas)
    for i in range(0, len(paginas), 12):
        tanda = paginas[i:i + 12]
        q = " OR ".join(f"[[{p}]]" for p in tanda) + f"|?{prop}|limit=100"
        d = wiki({"action": "ask", "query": q})
        if "error" in d or "errors" in d.get("query", {}): print("  aviso:", str(d.get("error") or d["query"]["errors"])[:200])
        for nombre, r in (d.get("query", {}).get("results") or {}).items():
            vals = r["printouts"].get(prop, [])
            out[nombre] = [v["fulltext"] if isinstance(v, dict) else v for v in vals]
        time.sleep(0.5)
    return out

fuentes = json.load(open(FUENTES, encoding="utf-8"))
nombres = {v[0] for ofertas in fuentes["vendedores"].values() for v in ofertas if v and "/" not in v[0] and "[" not in v[0] and "|" not in v[0]}
print(len(nombres), "vendedores")
zonas = preguntar(nombres, "Located in")
todas = {z for zs in zonas.values() for z in zs}
print(len(todas), "zonas")
sectores = {z: [int(s) for s in v] for z, v in preguntar(todas, "Has sector id").items() if v}

# Sectores del juego: mapa y coordenadas (Tyria, planta 1)
sec = {}
plantas = api("continents/1/floors/1?lang=es")   # el nombre de la zona, en español
for reg in plantas["regions"].values():
    for mid, m in reg["maps"].items():
        for sid, s in m.get("sectors", {}).items():
            sec[int(sid)] = (int(mid), round(s["coord"][0]), round(s["coord"][1]), s.get("name") or "z_en")
sitios = {}
for v in sorted(nombres):
    for z in zonas.get(v, []):
        hit = next((sec[s] for s in sectores.get(z, []) if s in sec), None)
        if hit: sitios[v] = [hit[0], hit[1], hit[2], hit[3] if hit[3] != "z_en" else z]; break
SALIDA.write_text(json.dumps({"licencia": "Datos de wiki.guildwars2.com bajo GNU FDL 1.2 y de la API oficial", "sitios": sitios}, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
print(len(sitios), "vendedores con sitio de", len(nombres))
