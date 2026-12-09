"""Saca contenido/exploradores.json: qué partes de cada logro «Explorador» (Explorer) son de qué mapa.

Con eso, Alfa Wars sabe qué mapas tienes explorados del todo leyendo tus logros de la API (account/achievements), aunque no los
hicieras con la guía. Uso (desde la raíz del proyecto):  python -I tools/extraer_exploradores.py
"""
import json, urllib.request
from pathlib import Path

API = "https://api.guildwars2.com/v2/"
SALIDA = Path(__file__).resolve().parent.parent / "src" / "AlfaWars" / "contenido" / "exploradores.json"

def pedir(ruta):
    req = urllib.request.Request(API + ruta, headers={"User-Agent": "AlfaWars-herramientas"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)

cat = [c for c in pedir("achievements/categories?ids=all&lang=en") if c["name"] == "Explorer"][0]
logros = pedir("achievements?lang=en&ids=" + ",".join(map(str, cat["achievements"])))
logros = [l for l in logros if l["name"].endswith("Explorer") and l.get("bits")]
mapas = pedir("maps?ids=all&lang=en")
# Mapas públicos por nombre en inglés (si hay varios con el mismo nombre, el de id más bajo: el original)
por_nombre = {}
for m in sorted(mapas, key=lambda m: m["id"]):
    if m.get("type") == "Public": por_nombre.setdefault(m["name"], m["id"])
salida, faltan = [], []
for l in sorted(logros, key=lambda l: l["id"]):
    partes = {}
    for i, b in enumerate(l["bits"]):
        t = b.get("text", "")
        if not t: continue   # zonas que ya no existen
        nombre = t.split(":")[0] if ":" in t else l["name"][: -len(" Explorer")]
        mid = por_nombre.get(nombre) or por_nombre.get("The " + nombre)
        if mid is None: faltan.append((l["name"], nombre)); continue
        partes.setdefault(mid, []).append(i)
    for mid, bits in sorted(partes.items()):
        salida.append({"logro": l["id"], "mapa": mid, "bits": bits})
SALIDA.write_text(json.dumps({"mapas": salida}, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
print(len(salida), "mapas;", "sin mapa:", sorted(set(faltan)))
