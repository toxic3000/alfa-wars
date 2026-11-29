"""Qué se puede comprar con cada moneda de la cartera, desde la wiki de GW2 (una vez, para incluirlo en la app).

La API oficial no dice qué venden los vendedores. La app pregunta a la wiki solo por los objetos de tus rutas, así que no
sabe qué se compra con Magia volátil, Contratos comerciales, Esquirlas espirituales… y no puede decir cuánto oro valen.
Aquí se pregunta, moneda por moneda, por todas las ofertas que se pagan con ella (sola o con algo de oro) y se guarda:

    src/AlfaWars/contenido/tiendas-monedas.json
        { id de moneda: [[id del objeto, cuánta moneda, cuánto oro (cobre), cuántos objetos da], ...] }

Solo ofertas vigentes («Is historical» falso). Tarda un par de minutos; solo hace falta cuando cambian las tiendas:

    python -I tools/extraer_monedas.py
"""
import json
import pathlib
import sys
import time
import urllib.parse
import urllib.request

WIKI = "https://wiki.guildwars2.com/api.php"
API = "https://api.guildwars2.com/v2/"
UA = "AlfaWars/0.5.9 (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)"
RAIZ = pathlib.Path(__file__).resolve().parent.parent
SALIDA = RAIZ / "src" / "AlfaWars" / "contenido" / "tiendas-monedas.json"
# Oro y gemas no se convierten; el karma sí se mira (con sus precios de la wiki)
FUERA = {1, 4}


def pedir(url, intentos=6):
    for i in range(intentos):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.load(r)
        except Exception as e:  # noqa: BLE001
            espera = 5 * (i + 1)
            print(f"  {e} · reintento en {espera}s", file=sys.stderr)
            time.sleep(espera)
    raise RuntimeError(f"no se pudo leer {url}")


def numero(x):
    try:
        return int(str(x).replace(",", "").strip())
    except ValueError:
        return None


def ofertas(nombre):
    """Todas las ofertas vigentes que cobran en esta moneda (de 500 en 500)."""
    r, offset = [], 0
    while True:
        q = (f"[[Has item cost.Has item currency::{nombre}]]|?Sells item.Has game id|?Has item cost|?Has item quantity"
             f"|?Is historical|limit=500|offset={offset}")
        d = pedir(f"{WIKI}?action=ask&format=json&query={urllib.parse.quote(q)}")
        res = d.get("query", {}).get("results") or {}
        for fila in (res.values() if isinstance(res, dict) else []):
            p = fila.get("printouts", {})
            if any(str(h).lower() in ("t", "true") for h in p.get("Is historical", [])):
                continue
            ids = [g for g in p.get("Has game id", []) if isinstance(g, int)]
            if not ids:
                continue
            cantidad = p.get("Has item quantity") or [1]
            cantidad = int(cantidad[0]) if isinstance(cantidad[0], (int, float)) and cantidad[0] >= 1 else 1
            costes = {}
            for c in p.get("Has item cost", []):
                try:
                    costes[c["Has item currency"]["item"][0]] = numero(c["Has item value"]["item"][0])
                except (KeyError, IndexError, TypeError):
                    pass
            r.append((ids[0], costes, cantidad))
        siguiente = d.get("query-continue-offset")
        if not siguiente or siguiente <= offset or offset > 5000:
            return r
        offset = siguiente
        time.sleep(1)


def main():
    monedas = pedir(f"{API}currencies?ids=all&lang=en")
    salida = {}
    for m in monedas:
        if m["id"] in FUERA:
            continue
        nombre = m["name"]
        lista = set()
        for item, costes, cantidad in ofertas(nombre):
            valor = costes.get(nombre)
            otras = {k for k in costes if k not in (nombre, "Coin")}
            # Solo lo que se paga con esta moneda (y, si acaso, algo de oro): con dos monedas no se puede repartir el valor
            if not valor or otras:
                continue
            lista.add((item, valor, costes.get("Coin") or 0, cantidad))
        if lista:
            salida[str(m["id"])] = sorted(lista)
        print(f"{m['id']:>4} {nombre}: {len(lista)} ofertas", file=sys.stderr)
        time.sleep(0.5)
    SALIDA.write_text(json.dumps(salida, separators=(",", ":")), encoding="utf-8")
    print(f"Guardado {SALIDA} · {len(salida)} monedas · {sum(len(v) for v in salida.values())} ofertas", file=sys.stderr)


if __name__ == "__main__":
    main()
