# Alfa Wars 0.7.9 · Tus datos, a salvo

Foco: qué pasa si un archivo de datos se daña (un corte de luz, un disco lleno, un antivirus que lo bloquea a medias). Se probó con una carpeta de datos aparte y archivos rotos a propósito: ajustes cortados, enciclopedia truncada, precios, eventos, historial y monedas con basura.
**Estado: 6 mejoras, todas hechas.**

## Lo que se encontró
1. **Ajustes y objetivos dañados sin copia .bak: la app empezaba de cero sin decir nada y, al guardar, escribía encima del archivo dañado.** Lo que hubiera dentro se perdía para siempre, aunque la propia app guarda cada día una copia automática (`copias/auto-AAAA-MM-DD.zip`) que nunca usaba para recuperar.
2. **Enciclopedia dañada: no quedaba nada en el registro** y el aviso del panel decía «Esta versión trae datos nuevos».
3. Los eventos dañados ya se recuperaban bien (se usa el horario incluido en la app).

## Mejoras
1. **Si un archivo y su .bak no valen, se recupera de la copia diaria más reciente** que lo tenga (ajustes y objetivos, historial de oro y vendedores), y queda puesto en su sitio. El panel lo dice: «… se recuperó la copia automática del 28/11 00:04».
2. **El archivo dañado se guarda aparte** (`progreso.json.dañado-AAAAMMDD-HHMMSS`) antes de que nada lo sobrescriba; si sigue igual de dañado en el siguiente arranque, no se guarda otra copia.
3. Si no hay ninguna copia buena, se avisa en el panel (antes, en silencio).
4. Un archivo bueno que simplemente no sirve (por ejemplo, `cuenta.json` de otra clave) no se toma por dañado: ni se aparta ni se avisa.
5. **Enciclopedia dañada: queda en el registro y el panel dice «La enciclopedia guardada estaba dañada: descargándola de nuevo…».**
6. README y novedades de esta versión.

## Además, revisando tus datos
Al mirar tu carpeta de datos vi que `progreso.json` tenía 41 opciones y su `.bak`, 73. Lo comprobé contra tu copia automática de hoy a las 00:04: las 32 que faltan tenían exactamente su valor por defecto, así que **no se perdió nada** (el archivo lo escribió una versión antigua de la app y no se reescribe hasta que cambias algo). La `.bak` sí lleva restos de mis pruebas (el personaje simulado «Toxica Alfa» y perfiles del panel por defecto); no la he tocado.

## Pruebas
- 4 pruebas nuevas (450 en total, todas pasan): recuperar de la copia diaria más nueva y dejarla en su sitio, guardar aparte el dañado una sola vez, no confundir «no sirve» con «dañado» y leer archivos con BOM.
- Arnés `panel068` con datos dañados: `progreso.json` cortado → apartado y recuperado de la copia diaria; enciclopedia truncada → en el registro y descargándose de nuevo.
