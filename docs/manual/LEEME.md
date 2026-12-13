# Manual de usuario de Alfa Wars

El manual en PDF, uno por idioma, se arma con `tools/manual.py` (adaptado del generador del manual de Alfa Forever). Nada se hace a mano: textos, capturas, logo e índice salen del generador, así que en cada versión basta con volver a correrlo.

| Idioma | PDF |
|---|---|
| Español (México) | `AlfaWars-Manual-Espanol-Mexico.pdf` |
| Español (España) | `AlfaWars-Manual-Espanol-Espana.pdf` |
| English | `AlfaWars-Manual-English.pdf` |
| Deutsch | `AlfaWars-Manual-Deutsch.pdf` |
| Français | `AlfaWars-Manual-Francais.pdf` |
| Português (Brasil) | `AlfaWars-Manual-Portugues-Brasil.pdf` |
| Русский | `AlfaWars-Manual-Russian.pdf` |
| 한국어 | `AlfaWars-Manual-Korean.pdf` |
| 简体中文 | `AlfaWars-Manual-Chinese-Simplified.pdf` |
| 繁體中文 | `AlfaWars-Manual-Chinese-Traditional.pdf` |

Los nombres de los archivos están en `IDIOMAS`, al principio de `tools/manual.py`. La app solo está en español: los manuales de otros idiomas lo dicen al principio y nombran cada botón y pestaña en español, como sale en pantalla, con su traducción.

## Regenerarlo

```bash
python -I tools/manual.py                          # los 10 PDF (unos 2 minutos)
python -I tools/manual.py esMX                     # solo uno
python -I tools/manual.py --version 1.0.1          # otra versión en la portada
python -I tools/manual.py --capturas CARPETA       # antes, copia capturas nuevas (ver abajo)
python -I tools/manual.py esMX --revisar CARPETA   # además, cada página a PNG y una hoja de muestra
python -I tools/manual.py esMX --html CARPETA      # además, el HTML para abrirlo en el navegador
```

Al final dice `RESULTADO: todo bien` o la lista de avisos de cada idioma. Necesita Microsoft Edge (viene con Windows) y, en el Python del sistema, `playwright`, `pymupdf`, `fonttools` y `Pillow`.

**Versión de la portada:** sale de `<Version>` en `src/AlfaWars/AlfaWars.csproj`. Si ese número es menor que `PUBLICACION` (3.8.0, en `tools/manual.py`), manda `PUBLICACION`; `--version` lo fuerza. La portada dice la versión corta («1.0») y el pie la completa.

### Qué revisa solo

- **Estructura:** cada idioma tiene los mismos bloques, imágenes, íconos y etiquetas en español (`es`) que `esMX.json`.
- **Textos que se salen:** antes de imprimir busca textos más anchos que su caja o fuera de su hoja.
- **Páginas vacías o casi vacías.**
- **Cuadritos:** que cada letra del PDF exista en las fuentes del manual (por eso el texto evita símbolos como ✔ ✕ ☆ ⧉: las letras no los tienen).
- **Índice:** los números de página se miden en una primera pasada (con el índice del PDF) y se escriben en la segunda; avisa si falta algún capítulo.

## Dónde está cada cosa

| Qué | Dónde |
|---|---|
| Textos | `textos/<idioma>.json`. El español de México (`esMX.json`) manda: los demás tienen la misma forma |
| Capturas | `imagenes/*.png`, tal cual salen de la app; los recortes (`RECORTES`) y las llamadas numeradas (`MARCAS`) se aplican al armar |
| Letras | `letras/`: Inter y Fira Sans con su licencia (SIL OFL 1.1). Coreano y chino usan las de Windows (Malgun Gothic, Microsoft YaHei y Microsoft JhengHei), que Windows permite incrustar en documentos |
| Logo | Se lee de `src/AlfaWars/Interfaz/Logo.xaml` y se dibuja como SVG |
| Íconos | Trazos SVG sencillos en `ICONOS` (`tools/manual.py`) |
| Plantilla y estilo | `tools/manual.py` (`CSS` y la clase `Armado`) |

Los capítulos van seguidos (`HOJA_NUEVA = False`) para que el manual quede corto; con `True` cada capítulo empieza en hoja nueva, con su nombre en el pie y el acomodo que aprieta los capítulos cuya última hoja queda casi vacía.

## Cambiar un texto

Edita el JSON del idioma. Marcas que entiende el texto: `**negrita**`, `*cursiva*`, `` `código` `` y `[[Tecla]]`. Los enlaces `https://...` se vuelven clic solos.

Cada capítulo (`capitulos`) es una lista de bloques (`"t"` dice el tipo):

| Bloque | Para qué |
|---|---|
| `intro`, `p`, `h` | Párrafo de entrada, párrafo y subtítulo |
| `lista`, `pasos`, `etapas` | Viñetas, pasos numerados y pasos en tarjetas (con `titulo` opcional) |
| `tarjetas` | Tarjetas con ícono opcional (`cols`: 1 a 4) |
| `consejo`, `nota`, `importante` | Cajas de color |
| `teclas`, `faq` | Tabla de atajos y preguntas |
| `img` | Una captura (`img`: su nombre en `imagenes/`; `ancho`: `media`, `chica` o `angosta`; `marcas` + `leyenda`: llamadas numeradas) |
| `dos` | Captura y bloques lado a lado (`lado`: `izq` o `der`; `prop`: 28, 34, 40, 50 o 60) |
| `galeria` | Varias capturas en rejilla, cada una con su número y su pie (`imgs`, `pies`, `cols`) |
| `ilustracion` | Dibujos hechos en HTML que se traducen: `flujo` (juego, Alfa Wars y API) y `pestanas` (las pestañas: `es` es la etiqueta en pantalla y no se traduce) |

Fuera de los capítulos: `ui` (rótulos del manual; `nota_idioma` va vacía en español y en los demás dice que la app está en español), `rapido` (los tres pasos del índice) y `contraportada`. `{v}` es la versión.

Si cambias la forma del español (un bloque nuevo, una imagen, un elemento más en una lista), haz el mismo cambio en los otros nueve idiomas: el generador avisa con `estructura ...` lo que no coincida.

## Capturas

Son capturas reales de la app en español, con el modo para retransmitir (cuenta y personajes ocultos). Para renovarlas, deja en una carpeta `capt200/` (00-panel … 20-paleta, con 02b-hoy-fractales, 02c-hoy-temporada, 02d-hoy-incursiones, 02e-hoy-rutina, 02f-hoy-mcm, 02g-hoy-semana, 04b-cuenta-pilas, 04c-cuenta-jcj, 04d-cuenta-progreso, 05b-personajes-guia, 17-oro-sesion, 21-enciclopedia-filtros, 22-buscar-en-todo y asistente-1220x780.png, el asistente con sus cinco pasos), `capt180/` (02d-hoy-incursiones, con «Cofres de mapa» y «Mazmorras» plegadas: de ahí sale hoy-plegadas) e `inst200/` (instalador-1 … 4), y corre:

```bash
python -I tools/manual.py --capturas CARPETA
```

Las de la 3.8 van en `capt380/` (inicio-partida, salud, repetir, juego-atascado y juego-fijar) y llevan datos inventados, sin ninguna cuenta. Las de la 3.4 van en `capt340/` (inicio, eventos, ajustes-juego y juego-menu) y las de la 3.3, en `capt330/` (guias, guias-mision, juego-camino y juego-cuadro); las `juego-*` son dibujos de muestra, no capturas de GW2, y sus pies lo dicen. Qué archivo usa cada una está en `CAPTURAS`. Al copiar la segunda pantalla del instalador se tapa la carpeta de instalación, que lleva el nombre de usuario de Windows. Si cambian de tamaño, revisa `RECORTES` y `MARCAS` (en pixeles de la captura original).

## Agregar un idioma

1. Agrégalo a `IDIOMAS` en `tools/manual.py` (archivo, etiqueta de idioma y, si usa otra escritura, la letra de Windows).
2. Copia `textos/esMX.json` como `textos/<idioma>.json` y traduce solo el texto: deja igual `t`, `id`, `img`, `imgs`, `marcas`, `icono`, `cols`, `lado`, `prop`, `ancho`, `es` y el hueco `{v}`. Llena `ui.nota_idioma`.
3. Usa los nombres oficiales de Guild Wars 2 en ese idioma y nombra los botones en español, como en pantalla, con su traducción.
4. `python -I tools/manual.py <idioma>` hasta que diga `todo bien`.
