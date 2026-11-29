"""Qué objetos comerciables desbloquean cada aspecto, mini y tinte, desde la API oficial de GW2.

La API dice qué aspecto, mini o tinte tiene cada objeto («default_skin», «details.minipet_id», «details.color_id»),
pero no al revés. Aquí se recorren todos los objetos una vez y se guardan solo los que se pueden comprar en el Bazar
(sin «AccountBound» ni «SoulbindOnAcquire»), para responder «¿qué me falta que pueda comprar barato?»:

    src/AlfaWars/contenido/desbloqueos.json
        "aspectos": { id de aspecto: [ids de objetos comerciables] }
        "minis":    { id de mini:    [ids de objetos comerciables] }
        "tintes":   { id de tinte:   [ids de objetos comerciables] }
        "aspectos_ligados", "minis_ligados": lo mismo con objetos ligados a la cuenta (para las rutas de colecciones)
        "pasos":    { id de logro: [[índice del paso, "s" (aspecto) o "m" (mini), id]] }
                    los pasos de colección que piden desbloquear un aspecto o una mini (la app los veía como texto)

Tarda unos minutos y solo hace falta cuando salen objetos nuevos:

    python -I tools/extraer_desbloqueos.py
"""
import json
import pathlib
import sys
import time
import urllib.request

API = "https://api.guildwars2.com/v2/"
UA = "AlfaWars/0.5.1 (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)"
RAIZ = pathlib.Path(__file__).resolve().parent.parent
SALIDA = RAIZ / "src" / "AlfaWars" / "contenido" / "desbloqueos.json"
LIGADO = {"AccountBound", "SoulbindOnAcquire"}   # «NoSell» es no vender al mercader, no al Bazar


def pedir(url, intentos=6):
    for i in range(intentos):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.load(r)
        except urllib.error.HTTPError as e:
            if e.code in (400, 404):
                return None
        except Exception:  # noqa: BLE001
            pass
        espera = 5 * (i + 1)
        print(f"  reintento en {espera}s", file=sys.stderr)
        time.sleep(espera)
    raise RuntimeError(f"no se pudo leer {url}")


def nombres_de(pasos):
    """Nombre en español de cada aspecto («s123») y mini («m7») que piden los pasos de colección."""
    nombres = {}
    for tipo, ruta in (("s", "skins"), ("m", "minis")):
        ids = sorted({p[2] for lista in pasos.values() for p in lista if p[1] == tipo})
        for i in range(0, len(ids), 200):
            for x in pedir(f"{API}{ruta}?lang=es&ids=" + ",".join(map(str, ids[i:i + 200]))) or []:
                if x.get("name"):
                    nombres[f"{tipo}{x['id']}"] = x["name"]
    return nombres


def main():
    aspectos, minis, tintes = {}, {}, {}
    aspectos_l, minis_l = {}, {}
    pagina = 0
    while True:
        lote = pedir(f"{API}items?page_size=200&page={pagina}")
        if not lote:
            break
        for o in lote:
            d = o.get("details") or {}
            if LIGADO & set(o.get("flags", [])):
                if o.get("default_skin") and o.get("type") in ("Weapon", "Armor", "Back"):
                    aspectos_l.setdefault(o["default_skin"], []).append(o["id"])
                if "minipet_id" in d:
                    minis_l.setdefault(d["minipet_id"], []).append(o["id"])
                continue
            if o.get("default_skin") and o.get("type") in ("Weapon", "Armor", "Back"):
                aspectos.setdefault(o["default_skin"], []).append(o["id"])
            if "minipet_id" in d:
                minis.setdefault(d["minipet_id"], []).append(o["id"])
            if "color_id" in d:
                tintes.setdefault(d["color_id"], []).append(o["id"])
        pagina += 1
        if pagina % 50 == 0:
            print(f"  {pagina} páginas", file=sys.stderr)
        if len(lote) < 200:
            break
    print("Logros (pasos de aspecto y de mini)", file=sys.stderr)
    pasos = {}
    ids = pedir(f"{API}achievements")
    for i in range(0, len(ids), 200):
        for a in pedir(f"{API}achievements?ids=" + ",".join(map(str, ids[i:i + 200]))) or []:
            p = [[j, "s" if b["type"] == "Skin" else "m", b["id"]] for j, b in enumerate(a.get("bits") or [])
                 if b.get("type") in ("Skin", "Minipet") and "id" in b]
            if p:
                pasos[str(a["id"])] = p
    nombres = nombres_de(pasos)
    datos = {
        "fecha": time.strftime("%Y-%m-%d"),
        "fuente": "API oficial de Guild Wars 2",
        "aspectos": {str(k): v for k, v in sorted(aspectos.items())},
        "minis": {str(k): v for k, v in sorted(minis.items())},
        "tintes": {str(k): v for k, v in sorted(tintes.items())},
        "aspectos_ligados": {str(k): v for k, v in sorted(aspectos_l.items())},
        "minis_ligados": {str(k): v for k, v in sorted(minis_l.items())},
        "pasos": pasos,
        "nombres": nombres,
    }
    SALIDA.write_text(json.dumps(datos, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"Listo: {len(aspectos)} aspectos, {len(minis)} minis y {len(tintes)} tintes con objetos comerciables; "
          f"{len(aspectos_l)} aspectos y {len(minis_l)} minis con objetos ligados; {len(pasos)} logros con pasos de aspecto o mini "
          f"({SALIDA.stat().st_size // 1024} KB)", file=sys.stderr)


if __name__ == "__main__":
    main()
