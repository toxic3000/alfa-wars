"""Escribe contenido/datos-indice.json: la huella de cada archivo de datos que se puede corregir sin versión nueva (3.8).

    py -3.11 tools/indice_datos.py            (con la fecha de hoy)
    py -3.11 tools/indice_datos.py 2026-12-31

Hay que pasarlo siempre que cambie uno de esos archivos: si no, la prueba «El_indice_de_datos_esta_al_dia» falla. Al subirlo a main,
las copias instaladas lo ven en un día como mucho."""
import datetime
import hashlib
import json
import pathlib
import sys

CONTENIDO = pathlib.Path(__file__).resolve().parent.parent / "src" / "AlfaWars" / "contenido"
ARCHIVOS = ["eventos-es.json", "eventos-sitios.json", "exploradores.json", "farmeo.json", "fractales.json", "mapas-puntos.json", "misiones.json",
            "tiendas-monedas.json", "vendedores-sitios.json"]

fecha = sys.argv[1] if len(sys.argv) > 1 else datetime.date.today().isoformat()
datetime.date.fromisoformat(fecha)
huella = {n: hashlib.sha256((CONTENIDO / n).read_bytes().replace(b"\r", b"")).hexdigest() for n in ARCHIVOS}
(CONTENIDO / "datos-indice.json").write_text(json.dumps({"formato": 1, "fecha": fecha, "archivos": huella}, indent=1) + "\n", encoding="utf-8", newline="\n")
print(f"datos-indice.json: {len(huella)} archivos, {fecha}")
