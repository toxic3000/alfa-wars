"""Qué hay que hacer para aprender cada receta de artesanía, desde la API oficial de GW2.

La API dice en cada receta si se aprende sola al subir de nivel («AutoLearned»), con una hoja de receta («LearnedFromItem»)
o descubriéndola en la estación de artesanía (sin ninguna de las dos). Pero no dice qué hoja enseña cada receta: eso solo
viene en cada objeto («details.recipe_id»). Aquí se recorren todos los objetos y recetas una vez y se guarda:

    src/AlfaWars/contenido/recetas-aprender.json
        "hojas":     { id de receta: id del objeto «Receta: …» que la enseña }
        "descubrir": [ ids de recetas que se descubren en la estación ]

Tarda unos minutos y solo hace falta cuando salen recetas nuevas:

    python -I tools/extraer_recetas.py
"""
import json
import pathlib
import sys
import time
import urllib.request

API = "https://api.guildwars2.com/v2/"
UA = "AlfaWars/0.4.8 (herramienta de fans para GW2; github.com/toxic3000/alfa-wars)"
RAIZ = pathlib.Path(__file__).resolve().parent.parent
SALIDA = RAIZ / "src" / "AlfaWars" / "contenido" / "recetas-aprender.json"


def pedir(url, intentos=6):
    for i in range(intentos):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": UA})
            with urllib.request.urlopen(req, timeout=120) as r:
                return json.load(r)
        except urllib.error.HTTPError as e:
            if e.code in (400, 404):
                return None      # fin de las páginas
            espera = 5 * (i + 1)
        except Exception:  # noqa: BLE001
            espera = 5 * (i + 1)
        print(f"  reintento en {espera}s", file=sys.stderr)
        time.sleep(espera)
    raise RuntimeError(f"no se pudo leer {url}")


def todas(ruta):
    """Todas las páginas de un endpoint, de 200 en 200."""
    r, pagina = [], 0
    while True:
        lote = pedir(f"{API}{ruta}?page_size=200&page={pagina}")
        if not lote:
            return r
        r += lote
        pagina += 1
        if pagina % 50 == 0:
            print(f"  {ruta}: {len(r)}", file=sys.stderr)
        if len(lote) < 200:
            return r


def main():
    print("Recetas", file=sys.stderr)
    recetas = todas("recipes")
    print(f"  {len(recetas)} recetas", file=sys.stderr)
    print("Objetos (buscando hojas de receta)", file=sys.stderr)
    hojas = {}
    for o in todas("items"):
        d = o.get("details") or {}
        if d.get("unlock_type") != "CraftingRecipe":
            continue
        for rid in ([d["recipe_id"]] if "recipe_id" in d else []) + d.get("extra_recipe_ids", []):
            # Si varias hojas enseñan la misma receta, la de id más bajo (la original)
            if rid not in hojas or o["id"] < hojas[rid]:
                hojas[rid] = o["id"]
    descubrir = sorted(r["id"] for r in recetas
                       if "AutoLearned" not in r.get("flags", []) and "LearnedFromItem" not in r.get("flags", []))
    con_hoja = {r["id"] for r in recetas if "LearnedFromItem" in r.get("flags", [])}
    sin_hoja = sorted(con_hoja - hojas.keys())
    datos = {
        "fecha": time.strftime("%Y-%m-%d"),
        "fuente": "API oficial de Guild Wars 2",
        "hojas": {str(k): v for k, v in sorted(hojas.items()) if k in con_hoja},
        "descubrir": descubrir,
    }
    SALIDA.write_text(json.dumps(datos, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    print(f"Listo: {len(datos['hojas'])} recetas con hoja, {len(descubrir)} por descubrir, "
          f"{len(sin_hoja)} con hoja que no se encontró ({SALIDA.stat().st_size // 1024} KB)", file=sys.stderr)


if __name__ == "__main__":
    main()
