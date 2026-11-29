"""Extrae de la wiki oficial de Guild Wars 2 (Semantic MediaWiki) las recetas de la Forja Mística,
que la API no publica. Tarda unos minutos y solo hace falta cuando salen legendarias o expansiones nuevas.
Los vendedores los consulta la propia app a demanda (solo los objetos de tus rutas).

Escribe src/AlfaWars/contenido/fuentes-wiki.json. Se ejecuta a mano antes de publicar una versión:

    python -I tools/extraer_wiki.py

Los datos de la wiki están bajo la licencia GNU FDL 1.2 (https://wiki.guildwars2.com/wiki/Guild_Wars_2_Wiki:Copyrights).
Pide las páginas despacio (una cada medio segundo) para no cargar la wiki.
"""
import json
import pathlib
import sys
import time
import urllib.parse
import urllib.request

WIKI = "https://wiki.guildwars2.com/api.php"
API = "https://api.guildwars2.com/v2/"
UA = "AlfaWars/0.3.7 (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)"
RAIZ = pathlib.Path(__file__).resolve().parent.parent
SALIDA = RAIZ / "src" / "AlfaWars" / "contenido" / "fuentes-wiki.json"
CACHE = RAIZ / "tools" / ".cache-wiki"


def pedir(url, intentos=10):
    for i in range(intentos):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=240) as r:
                return json.load(r)
        except Exception as e:  # noqa: BLE001
            espera = 10 * (i + 1)
            print(f"  reintento en {espera}s ({e})", file=sys.stderr)
            time.sleep(espera)
    raise RuntimeError(f"no se pudo leer {url}")


def preguntar(consulta):
    """Todas las filas de una consulta #ask. Cada consulta terminada se guarda en caché para poder reanudar."""
    import hashlib
    CACHE.mkdir(exist_ok=True)
    f = CACHE / ("q-" + hashlib.sha1(consulta.encode()).hexdigest()[:16] + ".json")
    if f.exists():
        return json.loads(f.read_text(encoding="utf-8"))
    filas = _preguntar(consulta)
    f.write_text(json.dumps(filas, ensure_ascii=False), encoding="utf-8")
    return filas


def _preguntar(consulta):
    filas, desde = {}, 0
    while True:
        antes = len(filas)
        q = f"{consulta}|limit=100|offset={desde}"
        r = pedir(WIKI + "?" + urllib.parse.urlencode({"action": "ask", "format": "json", "query": q}))
        res = r["query"]["results"]
        filas.update(res if isinstance(res, dict) else {})
        sig = r.get("query-continue-offset")
        print(f"  {consulta[:60]}… {len(filas)}", file=sys.stderr)
        # La wiki corta en unas 5000 filas: a partir de ahí repite la misma página. Sin filas nuevas, se acabó.
        if not sig or len(filas) == antes:
            if sig and len(filas) >= 4900:
                print(f"  límite de la wiki en: {consulta[:50]}", file=sys.stderr)
            return filas
        desde = sig
        time.sleep(1)


def numeros(fila, prop):
    return [v for v in fila["printouts"].get(prop, []) if isinstance(v, (int, float))]


def forja():
    """Recetas de la Forja. Cada receta trae sus ingredientes dentro (registro con id, cantidad y posición)."""
    print("Recetas de la Forja Mística", file=sys.stderr)
    recetas = preguntar("[[Has context::Recipe]][[Has recipe source::Mystic forge]]"
                        "|?Has output game id|?Has output quantity|?Has ingredient with id")
    salida = []
    for f in recetas.values():
        out = numeros(f, "Has output game id")
        if not out:
            continue
        cant = (numeros(f, "Has output quantity") or [1])[0]
        ings = []
        for reg in f["printouts"].get("Has ingredient with id", []):
            if not isinstance(reg, dict):
                continue
            def valor(clave):
                v = reg.get(clave, {}).get("item", [])
                return v[0] if v and isinstance(v[0], (int, float)) else None
            iid, n, idx = valor("Has ingredient id"), valor("Has ingredient quantity"), valor("Has ingredient index") or 0
            if iid and n:
                ings.append((idx, int(iid), int(n)))
        if ings:
            ings.sort()
            salida.append([int(out[0]), int(cant), [[a, b] for _, a, b in ings]])
    print(f"  {len(salida)} recetas con ingredientes", file=sys.stderr)
    return salida


def nombres_api():
    """Nombre en inglés → id, para objetos y monedas (los vendedores de la wiki usan nombres)."""
    print("Nombres de la API", file=sys.stderr)
    objetos, pagina = {}, 0
    while True:
        try:
            lote = pedir(f"{API}items?lang=en&page_size=200&page={pagina}", intentos=2)
        except RuntimeError:
            break
        if not lote:
            break
        for o in lote:
            objetos.setdefault(o["name"], []).append(o["id"])
        pagina += 1
        if pagina % 50 == 0:
            print(f"  {pagina} páginas", file=sys.stderr)
    unicos = {n: ids[0] for n, ids in objetos.items() if len(ids) == 1}
    monedas = {m["name"]: m["id"] for m in pedir(f"{API}currencies?ids=all&lang=en")}
    monedas["Coin"] = 1
    return unicos, monedas


def vendedores(objetos, monedas):
    print("Vendedores", file=sys.stderr)
    # Se parte por el comienzo del nombre del objeto; si un trozo llega al límite de la wiki, se parte más.
    filas = {}
    def bajar(prefijo, nivel=1):
        trozo = preguntar(f"[[Sells item::~{prefijo}*]]|?Sells item|?Has vendor|?Has item cost|?Has item quantity|?Is historical")
        if len(trozo) >= 4900 and nivel < 3:
            for c in "abcdefghijklmnopqrstuvwxyz '-":
                bajar(prefijo + c, nivel + 1)
        else:
            filas.update(trozo)
    for inicio in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789'\"(":
        bajar(inicio)
    salida = {}
    for f in filas.values():
        p = f["printouts"]
        if not p.get("Sells item") or not p.get("Has item cost"):
            continue
        # Ofertas que ya no existen (de eventos pasados, vendedores retirados): fuera
        if p.get("Is historical") and p["Is historical"][0] in (True, "t", "true"):
            continue
        item = objetos.get(p["Sells item"][0]["fulltext"])
        if item is None:
            continue
        coste = []
        for c in p["Has item cost"]:
            try:
                valor = int(str(c["Has item value"]["item"][0]).replace(",", ""))
                moneda = c["Has item currency"]["item"][0]
            except (KeyError, IndexError, ValueError):
                continue
            # Moneda → su id (positivo); objeto usado como pago → -id; desconocido → el nombre tal cual.
            if moneda in monedas:
                coste.append([monedas[moneda], valor])
            elif moneda in objetos:
                coste.append([-objetos[moneda], valor])
            else:
                coste.append([moneda, valor])
        if not coste:
            continue
        vendedor = p["Has vendor"][0]["fulltext"] if p.get("Has vendor") else ""
        # «10 por 1»: lo que se recibe en cada compra (la caja de marcas da 10 esquirlas)
        cantidad = int((numeros(f, "Has item quantity") or [1])[0]) or 1
        fila = [vendedor, coste] + ([cantidad] if cantidad > 1 else [])
        # Hasta 6 ofertas distintas: el mismo precio en otro vendedor no aporta y dejaría fuera una oferta mejor
        lista = salida.setdefault(str(item), [])
        if len(lista) < 6 and not any(x[1:] == fila[1:] for x in lista):
            lista.append(fila)
    print(f"  {len(salida)} objetos con vendedor", file=sys.stderr)
    return salida




def por_fases(nombre, funcion):
    """Ejecuta una fase o reutiliza su resultado si ya se descargó (para reanudar)."""
    CACHE.mkdir(exist_ok=True)
    f = CACHE / f"{nombre}.json"
    if f.exists():
        print(f"{nombre}: reutilizo lo ya descargado", file=sys.stderr)
        return json.loads(f.read_text(encoding="utf-8"))
    r = funcion()
    f.write_text(json.dumps(r, ensure_ascii=False), encoding="utf-8")
    return r


def main():
    """Solo refresca las recetas de la Forja (cambian poco: al salir legendarias o expansiones).
    Los vendedores ya no se descargan aquí: la app los pide a demanda (ver Datos/VendedoresWiki.cs).
    Con --vendedores se rehace también la base de vendedores incluida (lento; casi nunca hace falta)."""
    previo = json.loads(SALIDA.read_text(encoding="utf-8")) if SALIDA.exists() else {}
    for f in CACHE.glob("forja.json") if CACHE.exists() else []:
        f.unlink()   # la forja siempre se pide de nuevo
    datos = {
        "fecha": time.strftime("%Y-%m-%d"),
        "licencia": "Datos de wiki.guildwars2.com bajo GNU FDL 1.2",
        "forja": por_fases("forja", forja),
        "vendedores": previo.get("vendedores", {}),
    }
    if "--vendedores" in sys.argv:
        objetos, monedas = por_fases("nombres", nombres_api)
        datos["vendedores"] = por_fases("vendedores", lambda: vendedores(objetos, monedas))
    SALIDA.write_text(json.dumps(datos, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"Listo: {SALIDA} ({SALIDA.stat().st_size // 1024} KB) · {len(datos['forja'])} recetas de la Forja", file=sys.stderr)


if __name__ == "__main__":
    main()
