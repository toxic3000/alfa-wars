"""Arma el manual de usuario de Alfa Wars en PDF, uno por idioma (docs/manual/).

Uso (desde la raíz del proyecto):
  python -I tools/manual.py                     los 10 PDF
  python -I tools/manual.py esMX deDE           solo esos idiomas
  python -I tools/manual.py --version 1.0.1     otra versión en la portada (si no, la del .csproj)
  python -I tools/manual.py --capturas CARPETA  antes, copia las capturas de CARPETA (con capt310/
                                                e inst310/ dentro) a docs/manual/imagenes/
  python -I tools/manual.py --html CARPETA      deja también el HTML de cada idioma
  python -I tools/manual.py --revisar CARPETA   pinta cada página a PNG (y una hoja de muestra)

Cómo está hecho (adaptado del generador de Alfa Forever, el addon de La Jauría para WoW):
  - Los textos de cada idioma están en docs/manual/textos/<idioma>.json (mismo orden y
    mismos bloques en todos; el español de México manda). Ver docs/manual/LEEME.md.
  - Las capturas van en docs/manual/imagenes/ tal cual salen de la app; los recortes y las
    llamadas numeradas se aplican aquí (RECORTES y MARCAS), en cada corrida.
  - El logo se lee de src/AlfaWars/Interfaz/Logo.xaml (vectorial) y se dibuja como SVG; los
    íconos son trazos SVG sencillos (ICONOS), sin archivos aparte.
  - La plantilla es HTML y CSS; Microsoft Edge (sin ventana, con Playwright) la imprime a PDF.
    Si Playwright no está, se usa msedge --print-to-pdf (sin la revisión previa).
  - Dos pasadas: la primera mide en qué página empieza cada capítulo (con el índice del PDF)
    y la segunda escribe esos números en el índice.
  - Letras: Inter y Fira Sans (SIL OFL 1.1, en docs/manual/letras) y, para coreano y chino,
    las del sistema (Malgun Gothic, Microsoft YaHei y Microsoft JhengHei).
  - Revisión: antes de imprimir se buscan textos que se salgan de su caja; después, páginas
    vacías o casi vacías y letras que ninguna fuente tenga (cuadritos).
Hecho por toxic3000 / La Jauría.
"""
import base64
import html
import json
import pathlib
import re
import shutil
import subprocess
import sys
import tempfile

from PIL import Image

RAIZ = pathlib.Path(__file__).resolve().parent.parent
MANUAL = RAIZ / "docs" / "manual"
TEXTOS = MANUAL / "textos"
IMAGENES = MANUAL / "imagenes"
LETRAS = MANUAL / "letras"
CSPROJ = RAIZ / "src" / "AlfaWars" / "AlfaWars.csproj"
LOGO_XAML = RAIZ / "src" / "AlfaWars" / "Interfaz" / "Logo.xaml"

# La versión que se publica con este manual. Si el .csproj dice una menor (porque aún no
# se subió el número), la portada dice esta; si dice una mayor, manda la del .csproj.
PUBLICACION = "3.8.0"
REPO = "https://github.com/toxic3000/alfa-wars"

# idioma: (archivo PDF, etiqueta HTML, letra para su escritura)
IDIOMAS = {
    "esMX": ("AlfaWars-Manual-Espanol-Mexico.pdf", "es-MX", None),
    "esES": ("AlfaWars-Manual-Espanol-Espana.pdf", "es-ES", None),
    "enUS": ("AlfaWars-Manual-English.pdf", "en", None),
    "deDE": ("AlfaWars-Manual-Deutsch.pdf", "de", None),
    "frFR": ("AlfaWars-Manual-Francais.pdf", "fr", None),
    "ptBR": ("AlfaWars-Manual-Portugues-Brasil.pdf", "pt-BR", None),
    "ruRU": ("AlfaWars-Manual-Russian.pdf", "ru", None),
    "koKR": ("AlfaWars-Manual-Korean.pdf", "ko", ("Malgun Gothic", ["malgun.ttf", "malgunbd.ttf"])),
    "zhCN": ("AlfaWars-Manual-Chinese-Simplified.pdf", "zh-Hans", ("Microsoft YaHei", ["msyh.ttc", "msyhbd.ttc"])),
    "zhTW": ("AlfaWars-Manual-Chinese-Traditional.pdf", "zh-Hant", ("Microsoft JhengHei", ["msjh.ttc", "msjhbd.ttc"])),
}

# Capturas (--capturas CARPETA): id -> archivo dentro de CARPETA. Se copian tal cual a
# docs/manual/imagenes/<id>.png (la del instalador con la carpeta de usuario tapada).
CAPTURAS = {
    "panel": "capt310/00-panel.png", "inicio": "capt350/d1-inicio.png", "inicio-meta": "capt310/01b-inicio-meta.png",
    "inicio-vistazo": "capt310/01b-inicio-vistazo.png", "inicio-parati": "capt310/01b-inicio-parati.png",
    "metas": "capt310/02-metas-oro.png", "metas-plan-oro": "capt310/02d-metas-plan-oro.png",
    "metas-nivel": "capt310/02c-metas-nivel.png", "metas-legendarias": "capt310/02b-metas-legendarias.png",
    "hoy": "capt310/02-hoy.png",
    "hoy-fractales": "capt310/02b-hoy-fractales.png",
    "hoy-temporada": "capt310/02c-hoy-temporada.png", "hoy-incursiones": "capt310/02d-hoy-incursiones.png",
    "hoy-rutina": "capt310/02e-hoy-rutina.png", "hoy-mcm": "capt310/02f-hoy-mcm.png",
    "cuenta-pilas": "capt310/04b-cuenta-pilas.png", "cuenta-jcj": "capt310/04c-cuenta-jcj.png",
    "personajes-guia": "capt310/05b-personajes-guia.png", "personajes-revisar": "capt310/05c-personajes-revisar.png",
    "enciclopedia-filtros": "capt310/21-enciclopedia-filtros.png", "buscar-en-todo": "capt310/22-buscar-en-todo.png",
    "hoy-semana": "capt310/02g-hoy-semana.png",
    "cuenta-progreso": "capt310/04d-cuenta-progreso.png",
    "cuenta-maestrias": "capt310/04-cuenta-maestrias.png", "cuenta-maestrias-pistas": "capt310/04b-cuenta-maestrias-pistas.png",
    "cuenta-maestrias-logros": "capt310/04b-cuenta-maestrias-pistas.png",
    "paleta-maestria": "capt310/05-paleta-maestria.png",
    "cuenta-armeria": "capt310/04-cuenta-armeria.png", "cuenta-armeria-huecos": "capt310/04b-cuenta-armeria-huecos.png",
    "paleta-armeria": "capt310/05-paleta-armeria.png",
    "hoy-plegadas": "capt180/02d-hoy-incursiones.png",
    "eventos": "capt340/eventos.png", "cuenta": "capt310/04-cuenta.png",
    "personajes": "capt310/05-personajes.png", "logros": "capt310/06-logros.png",
    "objetivos": "capt310/07-objetivos.png", "guias": "capt330/guias.png", "ajustes": "capt350/d4-ajustes.png",
    "oro-resumen": "capt310/10-oro-resumen.png", "oro-vender": "capt310/11-oro-vender.png",
    "oro-fabricar": "capt310/12-oro-fabricar.png", "oro-reventa": "capt310/13-oro-reventa.png",
    "oro-bazar": "capt310/14-oro-bazar.png", "oro-seguimiento": "capt310/15-oro-seguimiento.png",
    "oro-gemas": "capt310/16-oro-gemas.png", "oro-sesion": "capt310/17-oro-sesion.png",
    "ficha-ecto": "capt310/18-ficha-ecto.png", "ficha-legendaria": "capt310/19-ficha-legendaria.png",
    "ficha-nota": "capt310/06b-ficha-nota.png",
    "paleta": "capt310/20-paleta.png",
    "instalador-1": "inst310/instalador-1.png", "instalador-2": "inst310/instalador-2.png",
    "instalador-3": "inst310/instalador-3.png", "instalador-4": "inst310/instalador-4.png",
    "asistente": "capt350/d8-asistente.png",
    # 3.2: el aviso de versión nueva, «Calibrar con el juego» y la salud de Alfa Wars
    "inicio-version": "capt320/01-inicio-version.png", "ajustes-juego": "capt350/d9-ajustes-juego.png",
    "ajustes-salud": "capt350/d6-salud.png",
    # 3.3: Guías con misiones y los dibujos de muestra de dentro del juego (no son capturas de GW2)
    "guias-mision": "capt330/guias-mision.png", "juego-camino": "capt330/juego-camino.png",
    "juego-menu": "capt340/juego-menu.png", "juego-cuadro": "capt330/juego-cuadro.png",
    # 3.5: los grupos, Ajustes en dos niveles, el asistente de dos preguntas, el plan de 1 hora y el 👍/👎 de la flecha
    "inicio-plan": "capt350/d2-plan.png", "juego-voto": "capt350/e3-voto.png",
    # 3.8: el resumen de la partida, los datos y la prueba en Salud, repetir una partida y dos dibujos del juego
    "inicio-partida": "capt380/inicio-partida.png", "ajustes-salud-juego": "capt380/salud.png",
    "salud-repetir": "capt380/repetir.png", "juego-atascado": "capt380/juego-atascado.png",
    "juego-fijar": "capt380/juego-fijar.png",
    # 3.9: «Tu semana» en Para ti y «Tus rutas» en el menú del lobo
    "inicio-semana": "capt390/inicio-semana.png", "juego-misrutas": "capt390/juego-misrutas.png",
    # 4.0: pasar tus rutas al gremio y «Vuelta hecha» en el cuadro del juego
    "rutas-pasar": "capt400/rutas-pasar.png", "juego-vuelta": "capt400/juego-vuelta.png",
    # 4.1: una ruta dibujada con sus notas, y la nota en el cuadro del juego
    "rutas-ver": "capt410/rutas-ver.png", "juego-nota": "capt410/juego-nota.png",
}
INSTALADOR = (0, 0, 624, 431)       # la ventana del instalador, sin el borde negro de la captura
# Recortes que se aplican al armar: id -> (x0, y0, x1, y1) en pixeles de la captura.
RECORTES = {
    "rutas-ver": (0, 0, 1240, 1040),                   # 4.1: el dibujo y las primeras notas (con la del 4)
    "hoy-plegadas": (20, 250, 1320, 705),
    "cuenta-progreso": (20, 120, 1320, 210),
    "cuenta-maestrias": (20, 120, 1320, 785),          # 2.3: la tarjeta Maestrías entera, con «Para conseguir más»
    "cuenta-maestrias-pistas": (20, 642, 1320, 792),   # 2.3: las pistas de Secrets of the Obscure desplegada
    "cuenta-maestrias-logros": (20, 466, 1320, 697),   # 2.3: SotO desplegada: los logros que dan punto más cerca
    "paleta-maestria": (360, 97, 1000, 322),           # 2.3: Ctrl+K con «puntos de maestria»
    "cuenta-armeria": (20, 120, 1320, 738),            # 2.2: la tarjeta Armería legendaria entera (2.8: con «Lo que más te sirve»)
    "cuenta-armeria-huecos": (20, 160, 1320, 506),     # 2.2: ligera y runas desplegadas
    "paleta-armeria": (360, 97, 1000, 550),            # 2.2: Ctrl+K con «legendaria»
    "hoy-semana": (20, 120, 1320, 300),
    "enciclopedia-filtros": (20, 105, 450, 560),
    "buscar-en-todo": (360, 97, 1000, 570),
    "personajes-guia": (284, 120, 1320, 496),
    "personajes-revisar": (802, 381, 1321, 676),     # 2.4: la tarjeta «Revisar el equipo»
    "ficha-nota": (470, 128, 1125, 505),             # 2.5: la ficha con su nota de «Cómo se consigue»
    "instalador-1": INSTALADOR, "instalador-2": INSTALADOR, "instalador-3": INSTALADOR, "instalador-4": INSTALADOR,
    "inicio": (0, 0, 1360, 740),                     # 3.5: los grupos, «Hola», ¿Qué hago ahora?, los ocho botones y «Ver todos mis datos»
    "inicio-plan": (0, 140, 1360, 580),              # 3.5: ¿Qué hago ahora? con 1 hora y el plan
    "inicio-meta": (25, 272, 1328, 652),             # 2.9: «Tu plan de hoy» con el aviso del evento de mapa
    "inicio-vistazo": (20, 484, 1320, 618),          # 3.0: «Tu cuenta en un vistazo» y sus cuatro cifras
    "inicio-parati": (20, 368, 1320, 636),           # 3.1: «Para ti», las cuatro recomendaciones
    "metas": (0, 52, 1360, 365),                     # 3.1: las pestañas, las tres tarjetas de Metas y «Hacer oro»
    "metas-plan-oro": (20, 318, 1320, 412),          # 3.1: el plan de oro, con la meta ya conseguida
    "metas-nivel": (20, 238, 1320, 360),             # 3.1: «Subir de nivel»
    "metas-legendarias": (20, 235, 1310, 812),       # 3.1: «Legendarias y colecciones»
    "hoy": (0, 90, 1360, 530),
    "hoy-fractales": (0, 135, 1360, 410),
    "hoy-temporada": (20, 120, 1320, 537),
    "hoy-incursiones": (672, 705, 1320, 812),
    "hoy-rutina": (20, 120, 1320, 490),
    "hoy-mcm": (20, 120, 1320, 356),
    "cuenta-pilas": (20, 120, 1320, 526),
    "cuenta-jcj": (20, 481, 1320, 806),
    "eventos": (0, 90, 1360, 710),
    "cuenta": (0, 320, 1360, 802),
    "personajes": (0, 90, 1360, 820),
    "logros": (0, 90, 960, 700),
    "oro-resumen": (0, 85, 1360, 820),   # 1.7: con la gráfica de tu valor
    "oro-vender": (0, 85, 1360, 560),
    "oro-fabricar": (0, 85, 1360, 800),
    "oro-reventa": (0, 85, 1360, 700),
    "oro-gemas": (0, 85, 1360, 720),
    "oro-sesion": (0, 85, 1360, 430),
    "ficha-legendaria": (440, 90, 1340, 820),
    "ficha-ecto": (440, 90, 1340, 600),
    "paleta": (340, 90, 1010, 560),
    "asistente": (400, 202, 960, 754),  # 3.5: solo el asistente (dos preguntas), legible
    "objetivos": (0, 90, 360, 820),
    "guias": (0, 98, 1360, 866),                     # 3.3: la lista, los tipos de ruta y el mapa dibujado
    "juego-menu": (250, 0, 950, 470),                # 3.3: el lobo y su menú, legibles
    "juego-cuadro": (500, 60, 1100, 440),            # 3.3: el cuadro pequeño al llegar
    "juego-camino": (300, 0, 1300, 630),             # 3.3: el lobo, el cuadro y las flechas
    "ajustes": (0, 96, 720, 410),                    # 3.5: «Lo básico» y «Más opciones» con su buscador
    "inicio-version": (20, 108, 1340, 166),          # 3.2: el aviso de versión nueva, arriba de Inicio
    "ajustes-juego": (15, 425, 720, 745),            # 3.5: buscando «calibrar»: «Dentro del juego» con «Calibrar con el juego…»
    "ajustes-salud": (15, 590, 710, 850),            # 3.5: «Salud de Alfa Wars y versión», con la memoria y lo que usas
    "inicio-partida": (30, 300, 2510, 945),          # 3.8: «Hola», «Tu última partida» y ¿Qué hago ahora?
    "ajustes-salud-juego": (30, 1312, 1420, 1900),   # 3.8: datos, prueba guiada, partidas grabadas y lo aprendido
    "inicio-semana": (30, 300, 2510, 870),           # 3.9: «Hola» y «Tu semana»
}
# Llamadas numeradas sobre una captura: (id, juego) -> [(x, y)] en pixeles de la captura
# ORIGINAL (antes del recorte). El JSON trae la leyenda en el mismo orden.
MARCAS = {
    # panel (3.3: el «Panel con todo»): botones, estado, oro y reinicio, Bóveda, guía, próximos jefes
    ("panel", "partes"): [(205, 17), (185, 80), (245, 97), (185, 131), (320, 149), (320, 183), (320, 259)],
    # ventana (3.3): ¿Qué quieres hacer?, buscador, pestañas, ¿Qué hago ahora?, los ocho botones, «Ver todos mis datos»
    ("inicio", "ventana"): [(752, 29), (918, 29), (24, 77), (24, 261), (24, 400), (24, 719)],
}

VERDE = "#8be04e"

# Cada capítulo en una hoja nueva (True) o seguidos, con la cabecera donde caiga (False: el
# manual sale más corto). Con True se usa el acomodo de abajo (apretar capítulos con la última
# hoja casi vacía); con False no hace falta.
HOJA_NUEVA = False


def leer_version(forzada=None) -> str:
    if forzada:
        return forzada
    m = re.search(r"<Version>([^<]+)</Version>", CSPROJ.read_text(encoding="utf-8")) if CSPROJ.exists() else None
    v = m.group(1).strip() if m else PUBLICACION
    return v if vnum(v) >= vnum(PUBLICACION) else PUBLICACION


def vnum(v: str):
    return tuple(int(x) for x in re.findall(r"\d+", v))


def corta(v: str) -> str:
    """1.0.0 -> 1.0 (la portada); 1.0.3 -> 1.0.3."""
    p = v.split(".")
    return ".".join(p[:2]) if len(p) == 3 and p[2] == "0" else v


# ---------------------------------------------------------------------------
# Capturas (--capturas)
# ---------------------------------------------------------------------------
def capturas(origen: pathlib.Path) -> None:
    from PIL import ImageDraw, ImageFont
    IMAGENES.mkdir(parents=True, exist_ok=True)
    for ident, rel in CAPTURAS.items():
        ruta = origen / rel
        if not ruta.exists():
            print("  falta la captura", rel, "(se queda la que había)")
            continue
        im = Image.open(ruta)
        if im.convert("L").getextrema()[0] == im.convert("L").getextrema()[1]:
            # 3.1: el panel ya no es un cuadro suelto y la captura salió vacía: no se pisa la buena
            print("  captura vacía", rel, "(se queda la que había)")
            continue
        im = im.convert("RGB")
        if ident == "instalador-2":
            # la carpeta de instalación lleva el nombre de usuario de Windows: se tapa
            d = ImageDraw.Draw(im)
            fondo = im.getpixel((330, 183))
            d.rectangle((36, 172, 330, 194), fill=fondo)
            try:
                letra = ImageFont.truetype(r"C:\Windows\Fonts\segoeui.ttf", 12)
            except OSError:
                letra = ImageFont.load_default()
            d.text((41, 176), r"C:\Users\…\AppData\Local\Programs\AlfaWars", fill=(226, 230, 226), font=letra)
        im.save(IMAGENES / f"{ident}.png", optimize=True)
        print("  captura", ident, im.size)


# ---------------------------------------------------------------------------
# Logo e íconos (SVG)
# ---------------------------------------------------------------------------
def logo_svg(marco=True, clase="logo") -> str:
    """El lobo de Logo.xaml como SVG (los Geometry de WPF usan la misma sintaxis de trazos)."""
    texto = LOGO_XAML.read_text(encoding="utf-8")
    grupo = re.search(r'<DrawingGroup x:Key="DibujoLobo">(.*?)</DrawingGroup>', texto, re.S)
    trazos = re.findall(r'<GeometryDrawing Brush="(#[0-9A-Fa-f]{6})" Geometry="([^"]+)"/>', grupo.group(1) if grupo else "")
    cuerpo = "".join('<path fill="%s" d="%s"/>' % (c, d) for c, d in trazos)
    fondo = ('<rect x="9" y="9" width="382" height="382" rx="70" fill="#121512" stroke="#5FAE3A" stroke-width="18"/>'
             if marco else "")
    return ('<svg class="%s" viewBox="0 0 400 400" xmlns="http://www.w3.org/2000/svg">%s%s</svg>' % (clase, fondo, cuerpo))


ICONOS = {
    "info": '<circle cx="12" cy="12" r="9"/><path d="M12 11v6M12 7.5v.01"/>',
    "consejo": '<path d="M9 18h6M10 21h4M12 3a6 6 0 0 0-4 10.5c.7.7 1 1.5 1 2.5h6c0-1 .3-1.8 1-2.5A6 6 0 0 0 12 3z"/>',
    "nota": '<path d="M6 3h9l4 4v14H6zM14 3v5h5M9 12h7M9 16h5"/>',
    "alerta": '<path d="M12 3l10 18H2zM12 10v5M12 18v.01"/>',
    "instalar": '<path d="M12 3v11M7 9l5 5 5-5M4 17v3h16v-3"/>',
    "panel": '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M3 9h18M7 13h10M7 16h6"/>',
    "inicio": '<path d="M3 11l9-7 9 7M5 10v10h14V10M10 20v-6h4v6"/>',
    "hoy": '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4"/>',
    "eventos": '<circle cx="12" cy="13" r="8"/><path d="M12 9v4l3 2M9 2h6"/>',
    "cuenta": '<path d="M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z"/>',
    "personajes": '<circle cx="12" cy="8" r="4"/><path d="M4 21c0-4.4 3.6-7 8-7s8 2.6 8 7"/>',
    "logros": '<path d="M8 4h8v5a4 4 0 0 1-8 0zM8 6H4v1a4 4 0 0 0 4 4M16 6h4v1a4 4 0 0 1-4 4M12 13v4M8 21h8M9 17h6"/>',
    "oro": '<ellipse cx="12" cy="6" rx="7" ry="3"/><path d="M5 6v5c0 1.7 3.1 3 7 3s7-1.3 7-3V6M5 11v6c0 1.7 3.1 3 7 3s7-1.3 7-3v-6"/>',
    "libro": '<path d="M4 5a2 2 0 0 1 2-2h14v16H6a2 2 0 0 0-2 2zM4 5v16M9 7h7"/>',
    "metas": '<path d="M5 21V4M5 4h12l-2.5 4 2.5 4H5"/>',
    "objetivo": '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5"/><circle cx="12" cy="12" r="1.2"/>',
    "mapa": '<circle cx="12" cy="12" r="9"/><path d="M15.5 8.5l-2 5-5 2 2-5z"/>',
    "ajustes": '<path d="M4 6h9M17 6h3M4 12h3M11 12h9M4 18h11M19 18h1"/><circle cx="15" cy="6" r="2"/><circle cx="9" cy="12" r="2"/><circle cx="17" cy="18" r="2"/>',
    "ayuda": '<circle cx="12" cy="12" r="9"/><path d="M9.5 9a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .9-1 1.6V14M12 17.5v.01"/>',
    "teclado": '<rect x="2" y="6" width="20" height="12" rx="2"/><path d="M6 10h.01M10 10h.01M14 10h.01M18 10h.01M7 14h10"/>',
    "llave": '<circle cx="8" cy="15" r="4"/><path d="M11 12l9-9M16 7l3 3M14 9l2 2"/>',
    "buscar": '<circle cx="11" cy="11" r="7"/><path d="M16 16l5 5"/>',
    "flecha": '<path d="M5 12h14M13 6l6 6-6 6"/>',
    "candado": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "juego": '<rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/>',
    "nube": '<path d="M7 18a4 4 0 0 1-.5-8A5.5 5.5 0 0 1 17 8.5a4 4 0 0 1 .5 9.5z"/>',
    "copia": '<path d="M4 7c0-1.7 3.6-3 8-3s8 1.3 8 3-3.6 3-8 3-8-1.3-8-3zM4 7v10c0 1.7 3.6 3 8 3s8-1.3 8-3V7M4 12c0 1.7 3.6 3 8 3s8-1.3 8-3"/>',
    "camara": '<rect x="2" y="7" width="14" height="10" rx="2"/><path d="M16 11l6-3v8l-6-3"/>',
    "bandeja": '<path d="M3 13h5l1 3h6l1-3h5M3 13l3-8h12l3 8v6H3z"/>',
    "raton": '<rect x="6" y="3" width="12" height="18" rx="6"/><path d="M12 7v4"/>',
    "check": '<path d="M5 12l5 5 9-10"/>',
    "estrella": '<path d="M12 3l2.8 5.8 6.2.9-4.5 4.4 1 6.2L12 17.4l-5.5 2.9 1-6.2L3 9.7l6.2-.9z"/>',
    "carrito": '<path d="M3 4h2l2.5 11h11L21 8H6.2M9 20h.01M18 20h.01"/>',
    "ruta": '<circle cx="6" cy="18" r="2"/><circle cx="18" cy="6" r="2"/><path d="M8 18h6a3 3 0 0 0 0-6h-4a3 3 0 0 1 0-6h6"/>',
    "ventana": '<rect x="3" y="4" width="18" height="16" rx="2"/><path d="M3 8h18M6 6h.01M8.5 6h.01"/>',
    "paleta": '<rect x="3" y="5" width="18" height="14" rx="2"/><path d="M7 10h10M7 14h6"/>',
    "campana": '<path d="M6 16V11a6 6 0 0 1 12 0v5l2 2H4zM10 21h4"/>',
    "ojo": '<path d="M2 12s3.5-7 10-7 10 7 10 7-3.5 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "carpeta": '<path d="M3 6a2 2 0 0 1 2-2h4l2 2h8a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z"/>',
    "martillo": '<path d="M14 3l7 7-3 3-7-7zM12.5 8.5L3 18l3 3 9.5-9.5"/>',
    "gema": '<path d="M7 3h10l4 6-9 12L3 9zM3 9h18M10 3l-1.5 6L12 21l3.5-12L14 3"/>',
    "lobo": None,   # el logo sin marco
}


def icono(nombre, clase="ico") -> str:
    if nombre == "lobo":
        return logo_svg(False, clase + " ico-lobo")
    trazo = ICONOS.get(nombre) or ICONOS["info"]
    return ('<svg class="%s" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" '
            'stroke-linecap="round" stroke-linejoin="round">%s</svg>' % (clase, trazo))


# ---------------------------------------------------------------------------
# Recursos que se arman en cada corrida (capturas recortadas)
# ---------------------------------------------------------------------------
def recursos(carpeta: pathlib.Path) -> dict:
    rec = {"img": {}}
    (carpeta / "r").mkdir(parents=True, exist_ok=True)
    for png in sorted(IMAGENES.glob("*.png")):
        im = Image.open(png).convert("RGB")
        caja = RECORTES.get(png.stem)
        if caja:
            im = im.crop(caja)
        destino = carpeta / "r" / f"cap-{png.name}"
        im.save(destino)
        rec["img"][png.stem] = (f"r/cap-{png.name}", im.width, im.height)
    return rec


def letras_css() -> str:
    caras = [("Inter", 400, "Inter-Regular.ttf"), ("Inter", 500, "Inter-Medium.ttf"),
             ("Inter", 600, "Inter-SemiBold.ttf"), ("Fira Sans", 500, "FiraSans-Medium.ttf"),
             ("Fira Sans", 600, "FiraSans-SemiBold.ttf")]
    css = []
    for familia, peso, archivo in caras:
        ruta = LETRAS / archivo
        if not ruta.exists():
            raise SystemExit(f"Falta la letra {archivo} (va en docs/manual/letras)")
        datos = base64.b64encode(ruta.read_bytes()).decode("ascii")
        css.append("@font-face{font-family:'%s';font-weight:%d;font-style:normal;"
                   "src:url(data:font/ttf;base64,%s) format('truetype')}" % (familia, peso, datos))
    return "\n".join(css)


# ---------------------------------------------------------------------------
# Texto con marcas sencillas: **negrita**, *cursiva*, `código`, [[Tecla]]
# ---------------------------------------------------------------------------
def md(texto: str) -> str:
    t = html.escape(texto or "", quote=False)
    t = re.sub(r"\[\[(.+?)\]\]", lambda m: '<kbd>%s</kbd>' % m.group(1), t)
    t = re.sub(r"`(.+?)`", lambda m: '<code>%s</code>' % m.group(1), t)
    t = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", t)
    t = re.sub(r"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", r"<i>\1</i>", t)
    t = re.sub(r"(https?://[^\s<]+[^\s<.,;:)»」。])", r'<a href="\1">\1</a>', t)
    return t.replace("\n", "<br>")


def esc(texto) -> str:
    return html.escape(str(texto or ""), quote=True)


def texto_plano(t: str) -> str:
    return re.sub(r"[*`\[\]]", "", t or "")


def css_cadena(t: str) -> str:
    return texto_plano(t).replace("\\", "\\\\").replace('"', '\\"')


# ---------------------------------------------------------------------------
# Bloques
# ---------------------------------------------------------------------------
class Armado:
    def __init__(self, datos: dict, rec: dict, version: str, paginas: dict, apretar=None):
        self.d = datos
        self.ui = datos["ui"]
        self.rec = rec
        self.version = version
        self.paginas = paginas      # id de capítulo -> página (pasada 2)
        self.avisos = []
        self.apretar = apretar or {}

    def pagina_de(self, clave):
        n = self.paginas.get(clave)
        return str(n) if n else "00"

    def bloque(self, b: dict) -> str:
        f = getattr(self, "b_" + str(b.get("t")), None)
        if not f:
            self.avisos.append("bloque desconocido: %r" % b.get("t"))
            return ""
        return f(b)

    def bloques(self, lista) -> str:
        return "\n".join(self.bloque(b) for b in lista or [])

    def _tit(self, b, etiqueta="h4"):
        return '<%s>%s</%s>' % (etiqueta, md(b["titulo"]), etiqueta) if b.get("titulo") else ""

    def b_intro(self, b):
        return '<p class="intro">%s</p>' % md(b["texto"])

    def b_p(self, b):
        return '<p>%s</p>' % md(b["texto"])

    def b_h(self, b):
        return '<h3>%s</h3>' % md(b["texto"])

    def b_lista(self, b):
        items = "".join("<li>%s</li>" % md(x) for x in b["items"])
        return '<div class="lista">%s<ul>%s</ul></div>' % (self._tit(b), items)

    def b_pasos(self, b):
        items = "".join('<li><span class="n">%d</span><div>%s</div></li>' % (i + 1, md(x))
                        for i, x in enumerate(b["items"]))
        return '<div class="pasos">%s<ol>%s</ol></div>' % (self._tit(b), items)

    def b_etapas(self, b):
        cols = b.get("cols", 4)
        celdas = "".join('<div class="etapa"><span class="n">%d</span><b>%s</b><span>%s</span></div>'
                         % (i + 1, md(x["titulo"]), md(x["texto"])) for i, x in enumerate(b["items"]))
        return '<div class="etapas-caja">%s<div class="etapas c%d">%s</div></div>' % (self._tit(b), cols, celdas)

    def b_tarjetas(self, b):
        cols = b.get("cols", 2)
        celdas = []
        for x in b["items"]:
            ic = '<div class="tico">%s</div>' % icono(x["icono"]) if x.get("icono") else ""
            celdas.append('<div class="tarjeta">%s<div><b>%s</b><span>%s</span></div></div>'
                          % (ic, md(x["titulo"]), md(x["texto"])))
        return '<div class="tarjetas-caja">%s<div class="tarjetas c%d">%s</div></div>' % (self._tit(b), cols, "".join(celdas))

    def _caja(self, clase, etiqueta, ic, texto):
        return ('<div class="caja %s"><div class="caja-ic">%s</div><div><div class="caja-et">%s</div>'
                '<div class="caja-tx">%s</div></div></div>' % (clase, icono(ic), esc(etiqueta), md(texto)))

    def b_consejo(self, b):
        return self._caja("consejo", self.ui["consejo"], "consejo", b["texto"])

    def b_nota(self, b):
        return self._caja("nota", self.ui["nota"], "nota", b["texto"])

    def b_importante(self, b):
        return self._caja("importante", self.ui["importante"], "alerta", b["texto"])

    def b_teclas(self, b):
        filas = []
        for x in b["items"]:
            teclas = '<span class="mas">+</span>'.join("<kbd>%s</kbd>" % esc(k) for k in x["teclas"])
            filas.append('<div class="tecla-fila"><div class="tecla-k">%s</div><div>%s</div></div>'
                         % (teclas, md(x["texto"])))
        return '<div class="teclas">%s%s</div>' % (self._tit(b), "".join(filas))

    def b_faq(self, b):
        return "".join('<div class="faq"><div class="faq-q"><span>?</span>%s</div><div class="faq-a">%s</div></div>'
                       % (md(x["q"]), md(x["a"])) for x in b["items"])

    def figura(self, b, clase=""):
        ident = b["img"]
        info = self.rec["img"].get(ident)
        if not info:
            self.avisos.append("falta la imagen %s" % ident)
            return ""
        ruta, w, h = info
        marcas = ley = ""
        if b.get("marcas"):
            puntos = MARCAS.get((ident, b["marcas"]), [])
            leyenda = b.get("leyenda", [])
            if len(puntos) != len(leyenda):
                self.avisos.append("marcas %s/%s: %d puntos y %d textos" % (ident, b["marcas"], len(puntos), len(leyenda)))
            origen = RECORTES.get(ident) or (0, 0, w, h)
            for i, (x, y) in enumerate(puntos):
                marcas += '<span class="marca" style="left:%.2f%%;top:%.2f%%">%d</span>' % (
                    (x - origen[0]) / w * 100, (y - origen[1]) / h * 100, i + 1)
            ley = '<ol class="leyenda%s">%s</ol>' % (" una" if clase == "en-dos" else "", "".join(
                '<li><span class="n">%d</span><span>%s</span></li>' % (i + 1, md(x)) for i, x in enumerate(leyenda)))
        ancho = {"media": "62%", "chica": "46%", "angosta": "34%"}.get(b.get("ancho"), "100%")
        pie = '<figcaption>%s</figcaption>' % md(b["pie"]) if b.get("pie") else ""
        return ('<figure class="fig %s"><div class="marco" style="width:%s"><img src="%s" style="aspect-ratio:%d/%d" alt="">%s</div>'
                '%s%s</figure>' % (clase, ancho, ruta, w, h, marcas, pie, ley))

    def b_img(self, b):
        return self.figura(b)

    def b_dos(self, b):
        lado = b.get("lado", "izq")
        fig = self.figura(dict(b, ancho=None), "en-dos")
        txt = '<div class="dos-tx">%s</div>' % self.bloques(b.get("bloques"))
        partes = (fig, txt) if lado == "izq" else (txt, fig)
        return '<div class="dos p%s %s">%s%s</div>' % (b.get("prop", "50"), lado, partes[0], partes[1])

    def b_galeria(self, b):
        """Varias capturas en rejilla, cada una con su número y su pie."""
        cols = b.get("cols", 2)
        celdas = ""
        for i, (ident, pie) in enumerate(zip(b["imgs"], b["pies"])):
            info = self.rec["img"].get(ident)
            if not info:
                self.avisos.append("falta la imagen %s" % ident)
                continue
            celdas += ('<figure class="gal"><div class="marco"><img src="%s" style="aspect-ratio:%d/%d" alt=""></div>'
                       '<figcaption><span class="n">%d</span><span>%s</span></figcaption></figure>'
                       % (info[0], info[1], info[2], i + 1, md(pie)))
        if len(b["imgs"]) != len(b["pies"]):
            self.avisos.append("galería: %d imágenes y %d pies" % (len(b["imgs"]), len(b["pies"])))
        return '<div class="galeria c%d">%s</div>' % (cols, celdas)

    def b_ilustracion(self, b):
        f = getattr(self, "il_" + b["id"], None)
        if not f:
            self.avisos.append("ilustración desconocida: %s" % b["id"])
            return ""
        pie = '<figcaption>%s</figcaption>' % md(b["pie"]) if b.get("pie") else ""
        return '<figure class="fig il il-%s">%s%s</figure>' % (b["id"], f(b.get("e", {})), pie)

    def il_flujo(self, e):
        """GW2 -> (MumbleLink) -> Alfa Wars <- (API oficial) <- ArenaNet."""
        def caja(ic, tit, tx, clase=""):
            return '<div class="fl-caja %s"><div class="fl-ic">%s</div><b>%s</b><span>%s</span></div>' % (
                clase, ic, md(tit), md(tx))

        def flecha(tx, dir_):
            return '<div class="fl-flecha %s"><span>%s</span><i></i></div>' % (dir_, md(tx))
        return ('<div class="flujo-il">%s%s%s%s%s</div><div class="fl-nunca">%s<span>%s</span></div>'
                % (caja(icono("juego"), e.get("juego", ""), e.get("juego_tx", "")),
                   flecha(e.get("mumble", ""), "der"),
                   caja(logo_svg(True, "fl-logo"), e.get("alfa", ""), e.get("alfa_tx", ""), "alfa"),
                   flecha(e.get("api", ""), "izq"),
                   caja(icono("nube"), e.get("anet", ""), e.get("anet_tx", "")),
                   icono("candado"), md(e.get("nunca", ""))))

    def il_pestanas(self, e):
        """La barra de pestañas de la ventana: el nombre como sale en pantalla y para qué es."""
        celdas = "".join('<div class="pst">%s<div><b>%s</b><span>%s</span></div></div>'
                         % (icono(x["icono"]), esc(x["es"]), md(x["texto"])) for x in e.get("items", []))
        return '<div class="pst-rejilla">%s</div>' % celdas

    # -- páginas ------------------------------------------------------------
    def portada(self):
        ui = self.ui
        img = self.rec["img"].get("inicio")
        fondo = '<img class="po-img" src="%s" alt="">' % img[0] if img else ""
        return (
            '<section class="hoja portada" data-id="portada">%s<div class="po-velo"></div>'
            '<div class="po-idioma">%s</div>'
            '<div class="po-centro">%s<div class="po-titulo">Alfa Wars <span>%s</span></div>'
            '<div class="po-lema">%s</div><div class="po-linea"></div><div class="po-tipo">%s</div>'
            '<div class="po-sub">%s</div></div>'
            '<div class="po-pie"><div><b>%s</b><span>%s</span></div><div class="po-ver">%s</div></div>'
            '</section>' % (fondo, esc(self.d["nombre"]), logo_svg(True, "po-logo"), esc(corta(self.version)),
                            esc(ui["lema"]), esc(ui["titulo_manual"]), esc(ui["portada_sub"]),
                            esc(ui["hecho_por"]), esc(ui["fan"]), esc(ui["portada_version"].format(v=self.version))))

    def indice(self):
        filas = []
        for n, cap in enumerate(self.d["capitulos"], 1):
            filas.append('<a class="ix-cap" href="#cap-%s"><span class="ix-ic">%s</span><span class="ix-n">%02d</span>'
                         '<span class="ix-ct">%s<small>%s</small></span><span class="ix-pun"></span><span class="ix-pg">%s</span></a>'
                         % (cap["id"], icono(cap.get("icono", "info")), n, md(cap["titulo"]), md(cap.get("lema", "")),
                            self.pagina_de("cap-" + cap["id"])))
        r = self.d["rapido"]
        rapido = ('<div class="rapido"><div class="rp-tit">%s</div><div class="rp-fila">%s</div></div>'
                  % (md(r["titulo"]), "".join('<div class="rp"><span class="rp-n">%d</span><b>%s</b><span>%s</span></div>'
                                               % (i + 1, md(x["titulo"]), md(x["texto"])) for i, x in enumerate(r["items"]))))
        nota = self._caja("importante", self.ui["importante"], "alerta", self.ui["nota_idioma"]) if self.ui.get("nota_idioma") else ""
        return ('<section class="flujo indice" style="page:indice"><div class="ix-cab"><h1 class="ix-tit">%s</h1></div>'
                '%s<div class="ix-lista">%s</div>%s</section>' % (esc(self.ui["indice"]), nota, "".join(filas), rapido))

    def capitulo(self, cap, n):
        cab = ('<header class="cap-cab"><div class="cc-ic">%s</div><div class="cc-tx">'
               '<div class="cc-eti">%s %d</div><h2 id="cap-%s">%s</h2><div class="cc-lema">%s</div></div>'
               '<div class="cc-num">%02d</div></header>'
               % (icono(cap.get("icono", "info")), esc(self.ui["capitulo"]), n, cap["id"], md(cap["titulo"]),
                  md(cap.get("lema", "")), n))
        nivel = self.apretar.get(cap["id"], 0)
        seguido = "" if HOJA_NUEVA or n == 1 else " seguido"
        # una página con nombre distinto obliga a empezar hoja: seguidos, todos comparten «cap»
        pagina = "cap-" + cap["id"] if HOJA_NUEVA else "cap"
        return ('<section class="flujo cap%s%s" style="page:%s">%s%s</section>'
                % (seguido, " apretar%d" % nivel if nivel else "", pagina, cab, self.bloques(cap["bloques"])))

    def contraportada(self):
        c = self.d["contraportada"]
        return ('<section class="hoja contra" data-id="contraportada"><div class="cp-centro">%s'
                '<div class="cp-tit">%s</div><div class="cp-tx">%s</div>'
                '<div class="cp-enl"><span>%s</span><a href="%s">%s</a></div></div>'
                '<div class="cp-pie">%s</div></section>'
                % (logo_svg(True, "cp-logo"), md(c["titulo"]), md(c["texto"]), esc(c["enlace"]), REPO,
                   esc(re.sub(r"^https?://", "", REPO)), md(c["pie"].format(v=self.version))))

    def documento(self, css: str) -> str:
        cuerpo = [self.portada(), self.indice()]
        for n, cap in enumerate(self.d["capitulos"], 1):
            cuerpo.append(self.capitulo(cap, n))
        cuerpo.append(self.contraportada())
        pies = ['@page cap-%s{@bottom-left{content:"%s"}}' % (cap["id"], css_cadena("%02d · %s" % (n, cap["titulo"])))
                for n, cap in enumerate(self.d["capitulos"], 1)]
        pies.append('@page cap{@bottom-left{content:"%s"}}' % css_cadena(self.ui["pie"]))
        pies.append('@page indice{@bottom-left{content:"%s"}}' % css_cadena(self.ui["pie"]))
        return ('<!doctype html><html lang="%s"><head><meta charset="utf-8"><title>%s</title>'
                '<style>%s\n%s</style></head><body class="%s">%s</body></html>'
                % (self.d["lang"], esc("Alfa Wars · " + self.ui["titulo_manual"]), css, "\n".join(pies),
                   self.d["clase"], "\n".join(cuerpo)))


# ---------------------------------------------------------------------------
# Hoja de estilos
# ---------------------------------------------------------------------------
CSS = r"""
:root{
  --verde:#8be04e; --verde-osc:#4f9a24; --tinta-verde:#2f6a12; --grafito:#121815; --grafito2:#1b221e;
  --tinta:#1b221e; --suave:#58655d; --tenue:#8a968e; --linea:#dde4dc; --crema:#f3f7f0; --crema2:#e9f0e4;
  --ambar:#e9a93a; --ambar-claro:#fdf3df; --noche:#0b0e0c; --carmesi:#d9363e;
  --cuerpo: 'Inter', VAR_CJK 'Segoe UI', sans-serif;
  --titulos: 'Fira Sans', 'Inter', VAR_CJK 'Segoe UI', sans-serif;
}
@page{ size:A4; margin:15mm 17mm 18mm 17mm;
  @top-left{ content:"ALFA WARS"; font:600 7pt/1 var(--cuerpo); letter-spacing:.32em; color:#9aa79f; vertical-align:bottom; padding-bottom:4mm }
  @top-right{ content:"GUILD WARS 2"; font:600 7pt/1 var(--cuerpo); letter-spacing:.22em; color:#c9a0a2; vertical-align:bottom; padding-bottom:4mm }
  @bottom-right{ content:counter(page); font:600 8.5pt/1 var(--cuerpo); color:#2f6a12; vertical-align:top; padding-top:5mm }
  @bottom-left{ font:500 7.5pt/1 var(--cuerpo); color:#8a968e; vertical-align:top; padding-top:5mm }
}
@page portada{ margin:0; @top-left{content:none} @top-right{content:none} @bottom-right{content:none} @bottom-left{content:none} }
@page contra{ margin:0; @top-left{content:none} @top-right{content:none} @bottom-right{content:none} @bottom-left{content:none} }
*{ box-sizing:border-box }
html,body{ margin:0; padding:0 }
body{ font-family:var(--cuerpo); font-size:9.6pt; line-height:1.55; color:var(--tinta);
  -webkit-print-color-adjust:exact; print-color-adjust:exact; overflow-wrap:break-word; }
body.cjk{ line-height:1.7; }
body.ko{ word-break:keep-all; }
b{ font-weight:600 }
a{ color:var(--tinta-verde); text-decoration:none }
p{ margin:0 0 2.6mm }
h3{ font-family:var(--titulos); font-weight:600; font-size:13pt; line-height:1.25; margin:6mm 0 2.6mm;
  padding-left:3.2mm; border-left:1.1mm solid var(--verde); break-after:avoid; }
h4{ font-family:var(--titulos); font-weight:600; font-size:10.5pt; margin:0 0 2mm; color:var(--tinta); break-after:avoid }
code{ font-family:var(--cuerpo); font-weight:600; font-size:.92em; color:var(--tinta-verde); background:var(--crema2);
  padding:.15mm 1.3mm; border-radius:1mm; white-space:nowrap }
kbd{ display:inline-block; font-family:var(--cuerpo); font-weight:600; font-size:.86em; line-height:1.35; color:var(--tinta);
  background:#fff; border:.3mm solid #c3ccc2; border-bottom-width:.75mm; border-radius:1.1mm; padding:0 1.6mm;
  min-width:5mm; text-align:center; white-space:nowrap; vertical-align:.1mm }
.intro{ font-size:11.4pt; line-height:1.52; color:#26302a; margin-bottom:4mm }
body.cjk .intro{ line-height:1.68 }
ul{ margin:0 0 3mm; padding:0; list-style:none }
ul li{ position:relative; padding-left:5mm; margin:0 0 1.5mm }
ul li::before{ content:""; position:absolute; left:.6mm; top:.62em; width:1.7mm; height:1.7mm; background:var(--verde);
  transform:rotate(45deg) translateY(-50%); }
svg.ico{ display:block }

/* ---------- hojas fijas (portada y contraportada) ---------- */
.hoja{ width:210mm; height:296.8mm; overflow:hidden; position:relative; break-after:page; background:var(--noche); color:#e8eee9 }
.portada{ page:portada } .contra{ page:contra; break-after:auto; break-before:page }
.po-img{ position:absolute; left:0; top:0; width:210mm; height:auto; opacity:.42 }
.po-velo{ position:absolute; left:0; top:0; width:210mm; height:100mm;
  background:linear-gradient(180deg, rgba(11,14,12,.15) 0%, rgba(11,14,12,.5) 50%, var(--noche) 100%) }
.portada::after{ content:""; position:absolute; inset:0; pointer-events:none;
  background:radial-gradient(110mm 80mm at 105mm 150mm, rgba(139,224,78,.14), transparent 70%),
             radial-gradient(90mm 60mm at 190mm 290mm, rgba(217,54,62,.10), transparent 70%) }
.po-idioma{ position:absolute; top:12mm; right:14mm; font-size:8pt; letter-spacing:.06em; color:#c3d0c7; z-index:2;
  border:.3mm solid #3b4c41; border-radius:10mm; padding:1.2mm 3.6mm; background:rgba(11,14,12,.6) }
.po-centro{ position:absolute; left:0; right:0; top:104mm; text-align:center; padding:0 18mm; z-index:2 }
.po-logo{ width:46mm; height:46mm; filter:drop-shadow(0 2mm 5mm rgba(0,0,0,.6)) }
.po-titulo{ font-family:var(--titulos); font-weight:600; font-size:40pt; line-height:1.05; color:#f2f6f2; margin-top:7mm; letter-spacing:.01em }
.po-titulo span{ color:var(--verde) }
.po-lema{ font-family:var(--titulos); font-weight:500; font-size:14.5pt; color:#cfdad2; margin-top:3mm }
.po-linea{ width:24mm; height:.8mm; background:var(--carmesi); margin:7mm auto 6mm }
.po-tipo{ font-size:9pt; font-weight:600; letter-spacing:.3em; text-transform:uppercase; color:var(--verde) }
body.cjk .po-tipo{ letter-spacing:.1em }
.po-sub{ font-size:10.5pt; color:#a9b8ae; margin:3mm auto 0; line-height:1.5; max-width:140mm }
.po-pie{ position:absolute; left:20mm; right:20mm; bottom:14mm; display:flex; align-items:flex-end; justify-content:space-between; gap:6mm;
  border-top:.3mm solid #223028; padding-top:5mm; z-index:2 }
.po-pie b{ display:block; font-size:9.5pt; color:#e8eee9; font-weight:600 }
.po-pie span{ display:block; font-size:8pt; color:#8fa196; max-width:120mm; line-height:1.45 }
.po-ver{ font-size:9pt; color:var(--verde); font-weight:600; white-space:nowrap }

.contra::before{ content:""; position:absolute; inset:0;
  background:radial-gradient(120mm 90mm at 105mm 110mm, rgba(139,224,78,.13), transparent 70%) }
.cp-centro{ position:absolute; left:22mm; right:22mm; top:70mm; text-align:center }
.cp-logo{ width:34mm; height:34mm }
.cp-tit{ font-family:var(--titulos); font-weight:600; font-size:24pt; color:#f3f7f3; margin-top:7mm }
.cp-tx{ font-size:10.5pt; color:#aab9af; margin:3mm auto 8mm; max-width:135mm; line-height:1.55 }
.cp-enl{ display:flex; justify-content:center; gap:3mm; font-size:10.5pt; align-items:baseline }
.cp-enl span{ color:#8fa196 } .cp-enl a{ color:var(--verde); font-weight:600 }
.cp-pie{ position:absolute; left:20mm; right:20mm; bottom:14mm; text-align:center; font-size:8pt; color:#7f9186; line-height:1.55 }

/* ---------- páginas que fluyen ---------- */
.flujo{ width:176mm; break-before:page }
.ix-cab{ margin:1mm 0 4mm }
.ix-tit{ font-family:var(--titulos); font-weight:600; font-size:27pt; line-height:1.15; margin:0 }
.ix-lista{ display:flex; flex-direction:column; margin:1mm 0 2mm }
.ix-cap{ display:flex; align-items:center; gap:3mm; padding:1.55mm 0; color:var(--tinta); border-bottom:.3mm solid #edf1ec }
.ix-ic{ flex:none; width:7.4mm; height:7.4mm; display:flex; align-items:center; justify-content:center; background:var(--grafito); color:var(--verde);
  clip-path:polygon(0 0,calc(100% - 1.4mm) 0,100% 1.4mm,100% 100%,1.4mm 100%,0 calc(100% - 1.4mm)) }
.ix-ic svg{ width:4.4mm; height:4.4mm }
.ix-n{ font-family:var(--titulos); font-weight:600; color:var(--verde-osc); font-size:10.5pt; width:7mm }
.ix-ct{ flex:0 1 auto; font-family:var(--titulos); font-weight:600; font-size:11pt; line-height:1.25; max-width:128mm }
.ix-ct small{ display:block; font-family:var(--cuerpo); font-weight:400; font-size:8.3pt; color:var(--suave); margin-top:.3mm; line-height:1.35 }
.ix-pun{ flex:1; min-width:4mm; border-bottom:.35mm dotted #b8c2b9; transform:translateY(-1mm) }
.ix-pg{ font-weight:600; color:var(--tinta-verde); min-width:7mm; text-align:right; font-variant-numeric:tabular-nums }

/* cabecera de cada capítulo */
.cap.seguido{ break-before:auto; margin-top:9mm }
.cap-cab,.cap-cab + *{ break-inside:avoid }
.cap-cab{ break-after:avoid; position:relative; display:flex; align-items:center; gap:5mm; background:var(--grafito); color:#eef3ee;
  padding:6mm 8mm; margin:0 0 5.5mm; min-height:33mm; overflow:hidden;
  clip-path:polygon(0 0,calc(100% - 6mm) 0,100% 6mm,100% 100%,6mm 100%,0 calc(100% - 6mm)) }
.cap-cab::before{ content:""; position:absolute; inset:0; background:radial-gradient(90mm 50mm at 100% 0, rgba(139,224,78,.18), transparent 70%) }
.cap-cab::after{ content:""; position:absolute; left:0; top:0; bottom:0; width:1.3mm; background:var(--verde) }
.cc-ic{ position:relative; flex:none; width:16mm; height:16mm; display:flex; align-items:center; justify-content:center; color:var(--verde);
  background:#1e2a22; border:.35mm solid #33473a; clip-path:polygon(0 0,calc(100% - 2.6mm) 0,100% 2.6mm,100% 100%,2.6mm 100%,0 calc(100% - 2.6mm)) }
.cc-ic svg{ width:8.6mm; height:8.6mm } .cc-ic svg.ico-lobo{ width:12.5mm; height:12.5mm }
.ix-ic svg.ico-lobo{ width:6.4mm; height:6.4mm }
.cc-tx{ position:relative; flex:1; min-width:0 }
.cc-eti{ font-size:7.6pt; font-weight:600; letter-spacing:.16em; text-transform:uppercase; color:var(--verde) }
.cap-cab h2{ font-family:var(--titulos); font-weight:600; font-size:21pt; line-height:1.12; margin:1.2mm 0 1.4mm; color:#f4f8f4 }
.cc-lema{ font-size:10.2pt; color:#b3c1b7; line-height:1.4 }
.cc-num{ position:relative; flex:none; font-family:var(--titulos); font-weight:600; font-size:42pt; line-height:1;
  color:transparent; -webkit-text-stroke:.4mm rgba(139,224,78,.6) }
body.cjk .cc-eti{ letter-spacing:.05em }

/* inicio rápido */
.rapido{ background:var(--grafito); color:#e9efe9; padding:5mm 6mm 5.5mm; margin:5mm 0 0; break-inside:avoid; position:relative;
  clip-path:polygon(0 0,calc(100% - 4mm) 0,100% 4mm,100% 100%,4mm 100%,0 calc(100% - 4mm)) }
.rapido::before{ content:""; position:absolute; inset:0; background:radial-gradient(90mm 40mm at 100% 0, rgba(139,224,78,.18), transparent 70%) }
.rp-tit{ position:relative; font-family:var(--titulos); font-weight:600; font-size:13pt; margin-bottom:3.2mm }
.rp-fila{ position:relative; display:grid; grid-template-columns:repeat(3,1fr); gap:5mm }
.rp{ display:flex; flex-direction:column; gap:1mm }
.rp-n{ font-family:var(--titulos); font-weight:600; font-size:22pt; line-height:1; color:transparent; -webkit-text-stroke:.35mm var(--verde); margin-bottom:1mm }
.rp b{ font-size:10pt; color:#f3f7f3 } .rp > span:last-child{ font-size:8.7pt; color:#aab9af; line-height:1.45 }
.rp span b{ display:inline; font-size:inherit; color:#f3f7f3 }
.rp kbd{ background:#24302a; color:#e9efe9; border-color:#3a4c40 }

/* un capítulo que se aprieta para no dejar una página casi vacía */
.apretar1 .fig .marco{ max-width:86% } .apretar1 .dos .fig .marco{ max-width:100% }
.apretar1 h3{ margin-top:4.6mm } .apretar1 .fig{ margin:2.6mm 0 3.6mm }
.apretar2 .fig .marco{ max-width:74% } .apretar2 .dos .fig .marco{ max-width:94% }
.apretar2 h3{ margin-top:4mm } .apretar2 .fig{ margin:2mm 0 3mm } .apretar2 p{ margin-bottom:2mm }
.apretar2 .tarjeta{ padding:2.4mm } .apretar2 .caja{ margin:2.6mm 0 3.4mm }
.apretar3 .fig .marco{ max-width:62% } .apretar3 .dos .fig .marco{ max-width:86% } .apretar3 .il{ padding:3.4mm }
.apretar3 h3{ margin-top:3.4mm } .apretar3 .fig{ margin:1.6mm 0 2.6mm } .apretar3 p{ margin-bottom:1.6mm }
.apretar3 .tarjeta{ padding:2mm } .apretar3 .caja{ margin:2.2mm 0 3mm; padding:2.6mm 3.4mm } .apretar3 .intro{ font-size:10.6pt }
.apretar3 .pasos li{ margin-bottom:1.6mm } .apretar3 .galeria .marco{ max-width:86%; margin:0 auto }
.apretar1 .faq{ margin-bottom:3.2mm; padding-bottom:2.8mm } .apretar2 .faq{ margin-bottom:2.6mm; padding-bottom:2.2mm }
.apretar3 .faq{ margin-bottom:2mm; padding-bottom:1.8mm } .apretar3 .faq-a{ font-size:9pt }
.apretar2 .tecla-fila,.apretar3 .tecla-fila{ padding:1.4mm 3.4mm }

/* figuras */
.fig{ margin:3.2mm 0 4.6mm; break-inside:avoid; page-break-inside:avoid; display:flow-root }
.fig .marco,.fig .marco img{ break-inside:avoid; page-break-inside:avoid }
.fig .marco,.gal .marco{ position:relative; margin:0 auto; border-radius:2.2mm; border:.35mm solid #0c110e; overflow:visible; box-shadow:0 .8mm 2.4mm rgba(0,0,0,.18) }
.fig .marco img,.gal .marco img{ display:block; width:100%; height:auto; border-radius:1.9mm }
.fig figcaption{ font-size:8.4pt; color:var(--suave); margin:2.4mm auto 0; text-align:center; line-height:1.45; max-width:150mm }
.fig figcaption::before{ content:""; display:inline-block; width:3.5mm; height:.7mm; background:var(--verde); vertical-align:middle; margin-right:2mm; transform:translateY(-.3mm) }
.marca{ position:absolute; width:6.2mm; height:6.2mm; margin:-3.1mm 0 0 -3.1mm; border-radius:50%; background:var(--verde);
  color:#11200c; font-weight:700; font-size:8.4pt; display:flex; align-items:center; justify-content:center;
  box-shadow:0 0 0 .7mm rgba(255,255,255,.95), 0 .8mm 2mm rgba(0,0,0,.45) }
.leyenda{ list-style:none; margin:3.2mm 0 0; padding:0; display:grid; grid-template-columns:1fr 1fr; gap:1.6mm 6mm }
.leyenda.una{ grid-template-columns:1fr }
.leyenda li{ display:flex; gap:2.4mm; font-size:8.8pt; line-height:1.42; align-items:flex-start; padding:0; margin:0 }
.leyenda li::before{ display:none }
.leyenda .n,.gal .n{ flex:none; width:5mm; height:5mm; border-radius:50%; background:var(--grafito); color:var(--verde); font-weight:700;
  font-size:7.6pt; display:flex; align-items:center; justify-content:center; margin-top:.2mm }
.dos{ display:grid; gap:6.5mm; align-items:start; margin:3mm 0 4.5mm; break-inside:avoid }
.dos.p50{ grid-template-columns:1fr 1fr } .dos.p40{ grid-template-columns:40fr 60fr } .dos.p60{ grid-template-columns:60fr 40fr }
.dos.p34{ grid-template-columns:34fr 66fr } .dos.p28{ grid-template-columns:28fr 72fr }
.dos.der.p40{ grid-template-columns:60fr 40fr } .dos.der.p34{ grid-template-columns:66fr 34fr } .dos.der.p60{ grid-template-columns:40fr 60fr }
.dos.der.p28{ grid-template-columns:72fr 28fr }
.dos .fig{ margin:0 }
.dos-tx > :first-child{ margin-top:0 }
.dos-tx .pasos,.dos-tx .lista{ margin:0 }
.galeria{ display:grid; gap:4mm 5mm; margin:3mm 0 4.5mm; break-inside:avoid }
.galeria.c2{ grid-template-columns:1fr 1fr } .galeria.c3{ grid-template-columns:1fr 1fr 1fr } .galeria.c4{ grid-template-columns:repeat(4,1fr) }
.gal{ margin:0; break-inside:avoid }
.gal figcaption{ display:flex; gap:2mm; font-size:8.5pt; line-height:1.4; color:var(--suave); margin-top:2mm; align-items:flex-start }

/* pasos */
.pasos{ margin:3mm 0 4.5mm; break-inside:avoid }
.pasos ol{ list-style:none; margin:0; padding:0 }
.pasos li{ display:flex; gap:3.2mm; margin:0 0 2.2mm; align-items:flex-start }
.pasos .n{ flex:none; width:6.4mm; height:6.4mm; border-radius:50%; background:var(--verde); color:#132010; font-weight:700;
  font-size:8.6pt; display:flex; align-items:center; justify-content:center; box-shadow:0 0 0 .8mm #e4f5d6 }
.pasos li > div{ padding-top:.4mm }
.etapas-caja{ margin:3mm 0 4.6mm; break-inside:avoid }
.etapas{ display:grid; gap:2.6mm } .etapas.c4{ grid-template-columns:repeat(4,1fr) } .etapas.c3{ grid-template-columns:repeat(3,1fr) }
.etapas.c2{ grid-template-columns:1fr 1fr }
.etapa{ position:relative; background:var(--crema); border:.3mm solid var(--linea); border-radius:2mm; padding:3mm 3mm 3mm 11mm; min-height:16mm }
.etapa .n{ position:absolute; left:3mm; top:3mm; width:6mm; height:6mm; border-radius:50%; background:var(--grafito); color:var(--verde);
  font-weight:700; font-size:8.4pt; display:flex; align-items:center; justify-content:center }
.etapa b{ display:block; font-size:9.3pt; line-height:1.3 } .etapa span{ display:block; font-size:8.2pt; color:var(--suave); line-height:1.38; margin-top:.6mm }

/* tarjetas */
.tarjetas-caja{ margin:3mm 0 4.6mm; break-inside:avoid }
.lista{ break-inside:avoid } .lista li{ break-inside:avoid }
.apretar3 .lista{ break-inside:auto }
.tarjetas{ display:grid; gap:2.6mm }
.tarjetas.c2{ grid-template-columns:1fr 1fr } .tarjetas.c3{ grid-template-columns:1fr 1fr 1fr } .tarjetas.c1{ grid-template-columns:1fr }
.tarjetas.c4{ grid-template-columns:repeat(4,1fr) }
.tarjeta{ display:flex; gap:3mm; align-items:flex-start; background:var(--crema); border:.3mm solid var(--linea);
  border-radius:2mm; padding:3mm; break-inside:avoid }
.tarjeta b{ display:block; font-size:9.5pt; line-height:1.3; margin-bottom:.6mm } .tarjeta span{ display:block; font-size:8.5pt; color:var(--suave); line-height:1.42 }
.tarjeta span b,.etapa span b{ display:inline; font-size:inherit; line-height:inherit; margin:0; color:var(--tinta) }
.tarjeta b code{ font-size:.95em }
.tico{ flex:none; width:8.4mm; height:8.4mm; display:flex; align-items:center; justify-content:center; background:var(--grafito); color:var(--verde);
  clip-path:polygon(0 0,calc(100% - 1.6mm) 0,100% 1.6mm,100% 100%,1.6mm 100%,0 calc(100% - 1.6mm)) }
.tico svg{ width:5mm; height:5mm }

/* cajas */
.caja{ display:flex; gap:3.4mm; padding:3.2mm 4mm; border-radius:2mm; margin:3.4mm 0 4.4mm; break-inside:avoid; align-items:flex-start }
.caja-ic{ flex:none; width:7.4mm; height:7.4mm; border-radius:50%; display:flex; align-items:center; justify-content:center; background:#fff }
.caja-ic svg{ width:4.4mm; height:4.4mm }
.caja-et{ font-size:7.4pt; font-weight:700; letter-spacing:.14em; text-transform:uppercase; margin-bottom:.6mm }
.caja-tx{ font-size:9.2pt; line-height:1.5 }
.consejo{ background:#eef8e6; border-left:1.1mm solid var(--verde) } .consejo .caja-et,.consejo .caja-ic{ color:var(--tinta-verde) }
.nota{ background:#f1f3f1; border-left:1.1mm solid #9aa79f } .nota .caja-et,.nota .caja-ic{ color:#56625a }
.importante{ background:var(--ambar-claro); border-left:1.1mm solid var(--ambar) } .importante .caja-et{ color:#9a6510 }
.importante .caja-ic{ background:#2a1f0c; color:var(--ambar) }
body.cjk .caja-et{ letter-spacing:.04em }

/* teclas */
.teclas{ margin:3mm 0 4.6mm; break-inside:avoid; border:.3mm solid var(--linea); border-radius:2mm; overflow:hidden }
.teclas h4{ margin:0; padding:2.3mm 3.6mm; background:var(--crema) }
.tecla-fila{ display:grid; grid-template-columns:40mm 1fr; gap:4mm; align-items:center; padding:1.9mm 3.6mm; border-top:.3mm solid var(--linea); font-size:9.1pt; line-height:1.4 }
.tecla-fila:nth-child(odd){ background:#fafcf9 }
.tecla-k{ display:flex; flex-wrap:wrap; gap:1mm; align-items:center } .tecla-k .mas{ color:var(--tenue); font-weight:600 }

/* preguntas */
.faq{ break-inside:avoid; margin:0 0 3.6mm; padding-bottom:3.2mm; border-bottom:.3mm solid var(--linea) }
.faq-q{ display:flex; gap:3mm; font-family:var(--titulos); font-weight:600; font-size:10.8pt; line-height:1.32; margin-bottom:1.4mm }
.faq-q span{ flex:none; width:6mm; height:6mm; border-radius:50%; background:var(--grafito); color:var(--verde); font-size:9pt;
  display:flex; align-items:center; justify-content:center; margin-top:.2mm }
.faq-a{ padding-left:9mm; font-size:9.3pt }

/* ilustraciones */
.il{ background:var(--crema); border:.3mm solid var(--linea); border-radius:2.4mm; padding:5mm }
.il figcaption{ margin-top:3.6mm }
.flujo-il{ display:grid; grid-template-columns:1fr 30mm 1.15fr 30mm 1fr; align-items:center; gap:0 }
.fl-caja{ background:#fff; border:.3mm solid var(--linea); border-radius:2mm; padding:3.4mm 3mm; text-align:center; display:flex; flex-direction:column; align-items:center; gap:1mm }
.fl-caja b{ font-family:var(--titulos); font-size:10.5pt; line-height:1.2 } .fl-caja span{ font-size:8.1pt; color:var(--suave); line-height:1.35 }
.fl-ic{ width:11mm; height:11mm; display:flex; align-items:center; justify-content:center; background:var(--grafito); color:var(--verde); border-radius:2mm }
.fl-ic svg.ico{ width:6.4mm; height:6.4mm }
.fl-caja.alfa{ background:var(--grafito); border-color:#2e4034; color:#eef3ee } .fl-caja.alfa span{ color:#aab9af }
.fl-caja.alfa .fl-ic{ background:transparent; width:15mm; height:15mm } .fl-logo{ width:15mm; height:15mm }
.fl-flecha{ position:relative; display:flex; flex-direction:column; align-items:center; padding:0 1.6mm }
.fl-flecha span{ font-size:7.6pt; line-height:1.3; text-align:center; color:var(--tinta-verde); font-weight:600; margin-bottom:1.4mm }
.fl-flecha i{ position:relative; display:block; width:100%; height:.6mm; background:var(--verde-osc) }
.fl-flecha.der i::after,.fl-flecha.izq i::after{ content:""; position:absolute; top:-1.3mm; width:0; height:0; border-top:1.6mm solid transparent; border-bottom:1.6mm solid transparent }
.fl-flecha.der i::after{ right:-.4mm; border-left:2.6mm solid var(--verde-osc) }
.fl-flecha.izq i::after{ left:-.4mm; border-right:2.6mm solid var(--verde-osc) }
.fl-nunca{ display:flex; gap:2.4mm; align-items:center; justify-content:center; margin-top:4mm; font-size:8.7pt; color:var(--suave) }
.fl-nunca svg{ width:4.4mm; height:4.4mm; color:var(--tinta-verde); flex:none }
.pst-rejilla{ display:grid; grid-template-columns:repeat(4,1fr); gap:2.2mm }
.pst{ display:flex; gap:2.2mm; align-items:flex-start; background:var(--grafito); color:#e9efe9; border-radius:1.6mm; padding:2.4mm 2.6mm }
.pst svg{ flex:none; width:4.6mm; height:4.6mm; color:var(--verde); margin-top:.3mm }
.pst b{ display:block; font-size:9pt; line-height:1.25 } .pst span{ display:block; font-size:7.7pt; color:#aab9af; line-height:1.32; margin-top:.4mm }
"""


# ---------------------------------------------------------------------------
# Revisión en el navegador (antes de imprimir)
# ---------------------------------------------------------------------------
JS_REVISAR = r"""
() => {
  const out = [];
  const corto = s => (s || '').replace(/\s+/g, ' ').trim().slice(0, 70);
  document.querySelectorAll('.hoja').forEach(h => {
    const caja = h.getBoundingClientRect();
    h.querySelectorAll('*').forEach(el => {
      if (!el.textContent.trim() || el.children.length) return;
      const r = el.getBoundingClientRect();
      if (r.width && (r.right > caja.right + 1 || r.bottom > caja.bottom + 1 || r.left < caja.left - 1))
        out.push('fuera de su hoja (' + h.dataset.id + '): ' + corto(el.textContent));
    });
  });
  document.querySelectorAll('.flujo').forEach(f => {
    const caja = f.getBoundingClientRect();
    f.querySelectorAll('*').forEach(el => {
      if (el instanceof SVGElement) return;
      const cs = getComputedStyle(el);
      if (cs.display === 'inline' || !el.clientWidth) return;
      const propio = [...el.childNodes].some(n => n.nodeType === 3 && n.textContent.trim());
      if (propio && el.scrollWidth > el.clientWidth + 1)
        out.push('texto más ancho que su caja: ' + corto(el.textContent));
      const r = el.getBoundingClientRect();
      if (r.right > caja.right + 1.5)
        out.push('se sale del margen: ' + corto(el.textContent || el.tagName));
    });
  });
  document.querySelectorAll('img').forEach(i => { if (!i.naturalWidth) out.push('imagen sin cargar: ' + i.getAttribute('src')); });
  return out;
}
"""


# ---------------------------------------------------------------------------
# PDF
# ---------------------------------------------------------------------------
class Impresora:
    def __init__(self):
        self.pw = None
        self.navegador = None
        try:
            from playwright.sync_api import sync_playwright
            self.pw = sync_playwright().start()
            self.navegador = self.pw.chromium.launch(channel="msedge", headless=True)
        except Exception as e:     # sin Playwright: Edge directo, sin revisión previa
            print("  (Playwright no disponible: %s; se usa msedge --print-to-pdf)" % str(e).splitlines()[0])
            self.navegador = None

    def imprimir(self, html_path: pathlib.Path, pdf_path: pathlib.Path) -> list:
        if self.navegador:
            pagina = self.navegador.new_page(viewport={"width": 900, "height": 1200})
            pagina.goto(html_path.as_uri(), wait_until="load")
            pagina.evaluate("document.fonts.ready")
            problemas = pagina.evaluate(JS_REVISAR)
            pagina.pdf(path=str(pdf_path), prefer_css_page_size=True, print_background=True, outline=True, tagged=True)
            pagina.close()
            return problemas
        edge = next((p for p in [pathlib.Path(r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"),
                                 pathlib.Path(r"C:\Program Files\Microsoft\Edge\Application\msedge.exe")] if p.exists()), None)
        if not edge:
            raise SystemExit("No encontré Microsoft Edge para imprimir el PDF.")
        perfil = tempfile.mkdtemp(prefix="alfawars-edge-")   # un Edge aparte, aunque tengas uno abierto
        try:
            subprocess.run([str(edge), "--headless=new", "--disable-gpu", "--no-first-run", "--user-data-dir=" + perfil,
                            "--no-pdf-header-footer", "--generate-pdf-document-outline", "--allow-file-access-from-files",
                            "--virtual-time-budget=8000", "--print-to-pdf=" + str(pdf_path), html_path.as_uri()],
                           check=True, capture_output=True, timeout=300)
        finally:
            shutil.rmtree(perfil, ignore_errors=True)
        if not pdf_path.exists():
            raise SystemExit("Edge no pudo imprimir el PDF (%s)." % pdf_path.name)
        return []

    def cerrar(self):
        if self.navegador:
            self.navegador.close()
        if self.pw:
            self.pw.stop()


def paginas_del_indice(pdf_path: pathlib.Path, datos: dict) -> dict:
    """Lee el índice del PDF (los títulos de los capítulos, en orden) y dice en qué página empieza cada uno."""
    import fitz
    doc = fitz.open(str(pdf_path))
    toc = doc.get_toc()
    doc.close()
    # sin espacios: si un título largo se parte en dos líneas, el índice del PDF puede perder el espacio
    junto = lambda t: re.sub(r"\s+", "", texto_plano(t))
    titulos = [(junto(t), pag) for _, t, pag in toc]
    res = {}
    i = 0
    for cap in datos["capitulos"]:
        titulo = junto(cap["titulo"])
        while i < len(titulos) and titulos[i][0] != titulo:
            i += 1
        if i < len(titulos):
            res["cap-" + cap["id"]] = titulos[i][1]
            i += 1
    return res


MM = 72 / 25.4
RALO = 0.34   # una última página llena a menos de esto se intenta acomodar


def llenado(pagina) -> float:
    """Qué tanto de la caja de texto de una página está ocupada (0 a 1)."""
    alto = pagina.rect.height
    arriba, abajo = 15 * MM, alto - 18 * MM
    fondo = arriba
    for b in pagina.get_text("blocks"):
        if b[1] > abajo - 1 or b[3] < arriba + 1:
            continue
        fondo = max(fondo, b[3])
    for info in pagina.get_image_info():
        fondo = max(fondo, min(info["bbox"][3], abajo))
    for d in pagina.get_drawings():
        r = d.get("rect")
        if r is not None and r.height < alto * 0.9 and r.y1 < abajo + 1:
            fondo = max(fondo, r.y1)
    return max(0.0, (fondo - arriba) / (abajo - arriba))


def medir_capitulos(pdf_path: pathlib.Path, paginas: dict) -> dict:
    """Por capítulo: (cuántas páginas ocupa, qué tanto se llena la última). La contraportada es la última hoja."""
    import fitz
    doc = fitz.open(str(pdf_path))
    inicios = sorted((n, clave) for clave, n in paginas.items())
    res = {}
    for i, (n, clave) in enumerate(inicios):
        fin = (inicios[i + 1][0] - 1) if i + 1 < len(inicios) else len(doc) - 1
        res[clave[4:]] = (fin - n + 1, llenado(doc[fin - 1]))
    doc.close()
    return res


def revisar_pdf(pdf_path: pathlib.Path, cjk) -> list:
    """Páginas vacías o casi vacías, y letras que ninguna fuente tiene."""
    import fitz
    from fontTools.ttLib import TTFont, TTCollection
    problemas = []
    doc = fitz.open(str(pdf_path))
    cmaps = []
    for archivo in ["Inter-Regular.ttf", "FiraSans-SemiBold.ttf"]:
        cmaps.append(set(TTFont(str(LETRAS / archivo)).getBestCmap()))
    if cjk:
        for archivo in cjk[1]:
            ruta = pathlib.Path(r"C:\Windows\Fonts") / archivo
            if ruta.suffix.lower() == ".ttc":
                cmaps.append(set(TTCollection(str(ruta)).fonts[0].getBestCmap()))
            else:
                cmaps.append(set(TTFont(str(ruta)).getBestCmap()))
    faltan = {}
    for n, pagina in enumerate(doc, 1):
        texto = pagina.get_text()
        imagenes = pagina.get_images()
        dibujos = len(pagina.get_drawings())
        if not texto.strip() and not imagenes and dibujos < 3:
            problemas.append("página %d vacía" % n)
        elif 1 < n < len(doc):
            f = llenado(pagina)
            if f < 0.18:
                problemas.append("página %d casi vacía (ocupa el %.0f%% de la hoja)" % (n, f * 100))
        for marca in ("**", "[[", "]]", "`"):
            if marca in texto:
                problemas.append("página %d tiene una marca de formato suelta: %s" % (n, marca))
        for ch in texto:
            if ch.isspace() or ord(ch) < 32:
                continue
            if ch == "\ufffd" or not any(ord(ch) in c for c in cmaps):
                faltan[ch] = faltan.get(ch, 0) + 1
        for f in pagina.get_fonts():
            nombre = f[3]
            if "LastResort" in nombre or "Emoji" in nombre:
                problemas.append("página %d usa la letra %s" % (n, nombre))
    if faltan:
        problemas.append("letras sin fuente propia (podrían salir en cuadritos): " +
                         " ".join("%s(U+%04X)x%d" % (c, ord(c), k) for c, k in sorted(faltan.items())))
    doc.close()
    return problemas


def pintar(pdf_path: pathlib.Path, carpeta: pathlib.Path, nombre: str) -> None:
    """Cada página a PNG y una hoja de muestra con todas, para revisarlas a ojo."""
    import fitz
    carpeta.mkdir(parents=True, exist_ok=True)
    doc = fitz.open(str(pdf_path))
    miniaturas = []
    for i, pagina in enumerate(doc, 1):
        pm = pagina.get_pixmap(dpi=110)
        ruta = carpeta / ("%s-%02d.png" % (nombre, i))
        pm.save(str(ruta))
        im = Image.open(ruta).convert("RGB")
        im.thumbnail((300, 425))
        miniaturas.append(im)
    doc.close()
    cols = 6
    filas = (len(miniaturas) + cols - 1) // cols
    hoja = Image.new("RGB", (cols * 310, filas * 435), (120, 120, 120))
    for i, im in enumerate(miniaturas):
        hoja.paste(im, ((i % cols) * 310 + 5, (i // cols) * 435 + 5))
    hoja.save(carpeta / ("%s-muestra.png" % nombre))


# Campos que no se traducen: deben quedar igual que en esMX.json
FIJAS = {"t", "id", "img", "imgs", "marcas", "icono", "cols", "lado", "prop", "ancho", "es"}


def comparar(base, otro, ruta="") -> list:
    """Diferencias de estructura entre el JSON del español de México y otro idioma: mismas claves,
    mismos bloques en el mismo orden, mismas imágenes e íconos, mismas teclas y huecos {v}."""
    dif = []
    if isinstance(base, dict):
        if not isinstance(otro, dict):
            return ["%s: debería ser un objeto" % ruta]
        for k in base:
            if k not in otro:
                dif.append("%s.%s: falta" % (ruta, k))
            elif k in FIJAS and base[k] != otro[k]:
                dif.append("%s.%s: debe quedar %r (dice %r)" % (ruta, k, base[k], otro[k]))
            elif k not in ("idioma", "nombre"):
                dif += comparar(base[k], otro[k], "%s.%s" % (ruta, k))
        for k in otro:
            if k not in base:
                dif.append("%s.%s: sobra" % (ruta, k))
    elif isinstance(base, list):
        if not isinstance(otro, list) or len(base) != len(otro):
            return ["%s: debería tener %d elementos" % (ruta, len(base))]
        for i, (a, b) in enumerate(zip(base, otro)):
            dif += comparar(a, b, "%s[%d]" % (ruta, i))
    elif isinstance(base, str):
        if not isinstance(otro, str):
            return ["%s: debería ser texto" % ruta]
        if ("{v}" in base) != ("{v}" in otro):
            dif.append("%s: falta o sobra {v}" % ruta)
        if base.startswith("http") and base != otro:
            dif.append("%s: el enlace debe quedar %r" % (ruta, base))
        if base == "" and otro != "" and not ruta.startswith(".ui."):
            dif.append("%s: debe quedar vacío (dice %r)" % (ruta, otro[:40]))
    return dif


def armar(idioma: str, rec: dict, carpeta: pathlib.Path, impresora: Impresora, version: str,
          html_dir=None, revisar_dir=None) -> int:
    archivo, etiqueta, cjk = IDIOMAS[idioma]
    datos = json.loads((TEXTOS / f"{idioma}.json").read_text(encoding="utf-8"))
    estructura = []
    if idioma != "esMX":
        estructura = ["estructura " + d for d in comparar(json.loads((TEXTOS / "esMX.json").read_text(encoding="utf-8")), datos)]
    datos["lang"] = etiqueta
    clases = []
    if cjk:
        clases.append("cjk")
        clases.append({"ko": "ko", "zh-Hans": "zh", "zh-Hant": "zh"}[etiqueta])
    datos["clase"] = " ".join(clases)
    css = letras_css() + CSS.replace("VAR_CJK", ("'%s'," % cjk[0]) if cjk else "")
    salida = MANUAL / archivo
    html_path = carpeta / f"manual-{idioma}.html"
    paginas = {}

    def pasada(apretar, nombre):
        a = Armado(datos, rec, version, paginas, apretar)
        html_path.write_text(a.documento(css), encoding="utf-8")
        tmp = carpeta / f"manual-{idioma}-{nombre}.pdf"
        return a, tmp, impresora.imprimir(html_path, tmp)

    # 1) acomodo: cada capítulo empieza en su página. Si la última de un capítulo queda casi
    #    vacía, se prueban tres niveles de apretado y se queda el que use menos páginas o llene mejor.
    a, tmp_pdf, problemas = pasada({}, "a0")
    paginas = paginas_del_indice(tmp_pdf, datos)
    base = medir_capitulos(tmp_pdf, paginas) if HOJA_NUEVA else {}
    ralos = [c for c, (n, f) in base.items() if n > 1 and f < RALO]
    mejor = {c: (0, base[c]) for c in ralos}
    for nivel in (1, 2, 3):
        if not ralos:
            break
        _, tmp_pdf, _ = pasada({c: nivel for c in ralos}, "a%d" % nivel)
        medida = medir_capitulos(tmp_pdf, paginas_del_indice(tmp_pdf, datos))
        for c in ralos:
            n, f = medida.get(c, (99, 0))
            bn, bf = mejor[c][1]
            if n < bn or (n == bn and f > bf + 0.02):
                mejor[c] = (nivel, (n, f))
    apretar = {c: v[0] for c, v in mejor.items() if v[0]}
    if apretar:
        a, tmp_pdf, problemas = pasada(apretar, "acomodo")
        paginas = paginas_del_indice(tmp_pdf, datos)
    # 2) la pasada final, con los números de página en el índice
    a, tmp_pdf, problemas = pasada(apretar, "final")
    nuevas = paginas_del_indice(tmp_pdf, datos)
    if nuevas != paginas:
        problemas.append("el índice cambió en la pasada final: %s" % {k: (paginas.get(k), v) for k, v in nuevas.items() if paginas.get(k) != v})
    if len(nuevas) != len(datos["capitulos"]):
        problemas.append("el índice del PDF no tiene todos los capítulos (%d de %d)" % (len(nuevas), len(datos["capitulos"])))
    shutil.copy(tmp_pdf, salida)
    if apretar:
        print("   (apretados: %s)" % ", ".join("%s x%d" % kv for kv in sorted(apretar.items())))
    problemas = estructura + a.avisos + problemas + revisar_pdf(salida, cjk)
    import fitz
    with fitz.open(str(salida)) as doc:
        total = len(doc)
        doc.set_metadata({"title": "Alfa Wars · " + datos["ui"]["titulo_manual"], "author": "toxic3000 · La Jauría",
                          "subject": datos["ui"]["portada_sub"], "keywords": "Alfa Wars, Guild Wars 2, La Jauría",
                          "creator": "tools/manual.py", "producer": "Alfa Wars"})
        doc.saveIncr()
    if html_dir:
        pathlib.Path(html_dir).mkdir(parents=True, exist_ok=True)
        destino = pathlib.Path(html_dir) / f"manual-{idioma}"
        if destino.exists():
            shutil.rmtree(destino)
        shutil.copytree(carpeta, destino, ignore=shutil.ignore_patterns("*.pdf", "manual-*.html"))
        shutil.copy(html_path, destino / "index.html")
    if revisar_dir:
        pintar(salida, pathlib.Path(revisar_dir), idioma)
    estado = "bien" if not problemas else "%d avisos" % len(problemas)
    print("%s: %s, %d páginas (%s)" % (idioma, salida.relative_to(RAIZ), total, estado))
    for p in problemas:
        print("   -", p)
    return len(problemas)


def main(argv) -> int:
    sys.stdout.reconfigure(encoding="utf-8", errors="backslashreplace")
    args = list(argv)

    def valor(op):
        if op in args:
            i = args.index(op)
            v = args[i + 1]
            del args[i:i + 2]
            return v
        return None

    html_dir = valor("--html")
    revisar_dir = valor("--revisar")
    forzada = valor("--version")
    origen = valor("--capturas")
    if origen:
        print("Capturas:")
        capturas(pathlib.Path(origen))
    idiomas = [a for a in args if a in IDIOMAS] or [i for i in IDIOMAS if (TEXTOS / f"{i}.json").exists()]
    faltan = [a for a in args if a not in IDIOMAS]
    if faltan:
        print("Idiomas que no conozco:", ", ".join(faltan), "| conozco:", ", ".join(IDIOMAS))
        return 2
    version = leer_version(forzada)
    print("Alfa Wars %s" % version)
    total = 0
    with tempfile.TemporaryDirectory(prefix="alfawars-manual-") as tmp:
        carpeta = pathlib.Path(tmp)
        rec = recursos(carpeta)
        impresora = Impresora()
        try:
            for idioma in idiomas:
                total += armar(idioma, rec, carpeta, impresora, version, html_dir, revisar_dir)
        finally:
            impresora.cerrar()
    print("RESULTADO:", "todo bien" if total == 0 else "%d avisos" % total)
    return 0 if total == 0 else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
