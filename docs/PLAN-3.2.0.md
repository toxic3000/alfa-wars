<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.2.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 3.2

### Fiable en tu PC

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.2.0/docs/capturas/inicio-version.png" width="820" alt="Aviso de versión nueva en Inicio">

</div>

---

Esta versión sale de la retro que hicimos tras la 3.1.1. Hay fallos que solo pasan en tu PC, como el desinstalador roto de la 3.0 y la 3.1 o el lobo pegado al icono del Bazar, y ninguna prueba los veía. Para encontrarlos y arreglarlos sin pasos a mano, esta versión trae:

## ⬇ Se actualiza sola

- Al abrir, Alfa Wars mira si hay una versión nueva en GitHub (como mucho cada 6 horas). Si la hay, sale un aviso arriba con tres botones:
  - **«Actualizar ahora»:** descarga el instalador, comprueba que ha llegado entero y lo instala encima. Tus datos, tu clave y tus opciones se quedan. Alfa Wars se cierra y se vuelve a abrir sola.
  - **«Novedades»:** abre la página de la versión.
  - **«Ahora no»:** no vuelve a avisar de esa versión.
- Solo se acepta un instalador de las descargas de este repositorio, por HTTPS.
- En **Ajustes → Salud de Alfa Wars y versión** puedes buscar una versión cuando quieras o apagar el aviso.
- Ya no hace falta desinstalar ni ir a GitHub para cambiar de versión. Ojo: el aviso empieza a funcionar a partir de esta versión, así que **a la 3.2 hay que llegar como siempre**, con el instalador de aquí abajo encima de la que tengas.

## 🎯 Calibrar con el juego

- **Ajustes → Dentro del juego → «Calibrar con el juego»:**
  1. Abre el mapa grande del juego (M).
  2. Arrastra el mapa para que tu personaje quede lejos del centro.
  3. Pon el ratón encima de su flecha y pulsa **Ctrl+Alt+C**.
  - El ajuste de la escala de la ruta sale solo y la barra de Ajustes se pone en su sitio.
- **Mientras calibras**, una franja encima del mapa te dice qué hacer. Deja pasar el ratón, así que puedes arrastrar el mapa. Solo se lee dónde está el cursor: no se pulsa ni se mueve nada en el juego.
- **Si el clic no tiene sentido,** lo dice y no cambia nada. Eso pasa si tu personaje está en el centro, si el ratón no cae hacia el lado de tu personaje o si sale un ajuste fuera de lo normal.
- **El lobo ya no se pega al icono del Bazar del León Negro.** Ahora empieza a 334 px de la esquina (antes 292), con sitio para un icono más. Lo viste en tu captura: con la interfaz normal, los iconos del juego llegan a unos 285 px. Si lo moviste tú, se queda donde lo dejaste.

## 🩺 Informe de salud

En **Ajustes → Salud de Alfa Wars y versión**, Alfa Wars se revisa a sí misma con lo que ya guarda en tu PC:
- si la copia rápida de tu cuenta se guarda y está al día (es la que hace que tus datos salgan al instante al abrir);
- los errores de los últimos 7 días, con el último;
- los avisos que se repiten 5 veces o más;
- cuánto tardaron tus datos en estar listos al arrancar.

Lo que no va bien sale en ámbar, con qué hacer. **«Copiar informe»** lo junta todo para pedir ayuda, sin tu clave.

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.2.0/docs/capturas/ajustes-salud.png" width="720" alt="Salud de Alfa Wars en Ajustes">

## 🔒 Privacidad

- **La ruta de tus datos en Diagnóstico** salía con tu nombre de usuario de Windows, también en modo retransmitir. Ahora sale como `%USERPROFILE%`, igual que en el informe y en la salud.

## 🧰 Por dentro

- **Pruebas a la vez que tu Alfa Wars:** una copia de prueba con otra carpeta de datos ya no choca con la tuya abierta. Antes la prueba de humo fallaba si tenías Alfa Wars abierto.
- **Los scripts de publicar están en el repositorio** (`tools/publicar.ps1` y `tools/humo.ps1`). Antes vivían en una carpeta temporal. Lo que nunca se puede subir va en un archivo que no se sube.
- **La prueba de humo usa una carpeta de datos aparte:** ya no toca tus datos ni hay que restaurarlos.
- **Si la copia de tu cuenta no se puede guardar,** el registro dice por qué (antes callaba).

## 🔍 Revisión

Una revisión independiente de todo lo nuevo encontró **9 cosas**, ninguna grave. Se arreglaron las 9:

- **Si la instalación fallaba a medias, te quedabas sin Alfa Wars.** El instalador la cierra para poder instalar; si algo fallaba después, ya no la volvía a abrir. Ahora vuelve a abrir la que haya y apunta el fallo en el registro, así que el informe de salud lo enseña.
- **Si el instalador no llegaba ni a empezar** (por poco espacio, por ejemplo), el aviso se quedaba en «Instalando…» para siempre. Ahora Alfa Wars espera al instalador y, si falla, te dice qué pasó y puedes volver a probar.
- **La descarga se comprueba con la huella de GitHub** (sha256). Antes solo se miraba el tamaño.
- **El instalador ya no lleva rutas del PC donde se compila.** .NET deja la ruta de compilación dentro del programa; ahora sale como `C:\AlfaWars`. Además, antes de publicar se revisa el instalador entero.
- **El script de publicar ahora se para ante la duda:**
  - si la lista de lo privado está vacía;
  - si la búsqueda falla;
  - si el mensaje del commit o la nota llevan algo privado;
  - si falla el push. En ese caso ya no puede salir una versión en GitHub sin su código.
- **La prueba de humo fallaba sin conexión.** Confundía el aviso «no se pudo mirar si hay versión nueva» con un error.
- **La calibración se quedaba a medias.** Si pasaban los 3 minutos sin abrir el mapa, el botón seguía en «Cancelar». Ahora se cancela sola.
- **Si Ctrl+Alt+C lo tiene otro programa**, el botón de calibrar te lo dice. Antes no pasaba nada.
- **El registro y el informe de salud** ya no dependen de la región de Windows (el separador de las horas).
- **Una carpeta de datos con un nombre raro** ya no impide arrancar.

## Lo que queda

- **Lo de la retro que creí un fallo no lo era.** El registro y el `cuenta.json` que veía, con la copia de tu cuenta sin guardar desde el 29 de noviembre, eran los de mis pruebas. Lo que lanzo desde Claude escribe en una copia aparte de `AppData` (Claude es una app empaquetada de Windows). Con tus datos de verdad la app sí guarda: se comprobó con la misma app arrancando en una carpeta aparte. El informe de salud te dirá lo que pasa en tu PC.
- **«Actualizar ahora» no se ha probado de punta a punta,** porque hace falta una versión publicada más nueva que la instalada. La primera prueba real será de la 3.2 a la siguiente. Están probados el aviso, la comprobación de la descarga y el modo silencioso del instalador.
- **La calibración no se ha probado con el juego abierto** (yo no tengo el juego). Calibra solo la escala del mapa grande, no el minimapa ni un desplazamiento.
- Siguen los pendientes de la retro:
  - separar `VentanaAlfa.xaml.cs` (casi 3.000 líneas);
  - la ruta rara de la «Placa de metal reclamada»;
  - una legendaria sin ruta;
  - la capa del juego con dos monitores de distinta escala.

## Pruebas

- **Pruebas nuevas:**
  - el aviso de versión: solo con su instalador, de nuestro repositorio, sin versiones de prueba, y 3.10 > 3.9;
  - cada cuánto se busca versión;
  - el informe de salud;
  - la calibración (y que con su ajuste la ruta pone a tu personaje donde hiciste clic);
  - la instancia aparte para otra carpeta de datos;
  - el sitio del lobo;
  - y lo de la revisión: la huella sha256, el registro con otra región, una ruta de datos rara y que publicar se pare ante la duda.
- **827 pruebas automáticas**, todas correctas (eran 817 en la 3.1.1).
- **El instalador revisado byte a byte:** nada privado dentro.
- **La prueba de humo pasa con tu Alfa Wars abierto,** con una carpeta de datos aparte.
- **Con una cuenta real:** la copia de la cuenta se guarda en formato 2 y se vuelve a cargar, con la app arrancando normal y como al iniciar Windows.
- **Capturas de una cuenta real en modo retransmitir.**
