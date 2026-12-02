<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.1.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 3.1

### Dentro del juego, con el lobo

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.1.0/docs/capturas/inicio-parati.png" width="820" alt="Para ti: recomendaciones en Inicio">

</div>

---

Esta versión sale de lo que probaste dentro del juego y no te gustó.

## 🐺 Dentro del juego, como Blish HUD o TacO

- **El lobo.** Junto a los iconos de arriba a la izquierda de Guild Wars 2 aparece el lobo de Alfa Wars.
  - Un clic abre su menú; otro lo cierra.
  - **Mayús + arrastrar** lo mueve, y se recuerda dónde lo dejas.
  - Un **punto** en el lobo avisa de que hay avisos sin leer.
- **La ruta en el mapa del juego.** Con una guía de exploración en marcha, su ruta se pinta sobre el **mapa grande** (con los puntos numerados) y sobre el **minimapa**.
- **Cómo funciona.** Son ventanas transparentes encima del juego, como las de Blish HUD y TacO: solo se lee lo que el juego publica y se dibuja encima. No se inyecta nada en el juego ni se automatiza nada. Hace falta GW2 en **«Ventana a pantalla completa»**.
- **Ajustes → «Dentro del juego»:**
  - enseñar el lobo y volver a ponerlo en su sitio;
  - la ruta en el mapa y en el minimapa;
  - un **ajuste de escala**, por si en tu equipo los puntos no caen en su sitio.

## 🪟 Una sola ventana

El cuadro pequeño suelto ya no existe: ahora es el menú del lobo, dentro del juego. Hay una sola ventana, la grande, que se abre al empezar y que puedes llevar a otro monitor.

## ⬇ Primero los datos

Al empezar, **«Preparando Alfa Wars»** ocupa toda la ventana mientras descarga lo necesario: la enciclopedia, las maestrías y las legendarias. No deja usar nada más hasta terminar. Lo mismo pasa mientras se actualiza la enciclopedia. Ya no hay que pulsar «Descargar». Antes se podían lanzar comandos a mitad de la descarga, y la app se quedaba a medias.

## 🚩 Metas y «Para ti»

- **Pestaña nueva «Metas»**, con tres apartados grandes:
  - **Hacer oro.** Te pones una meta y pulsas «Calcular mi plan». Te dice:
    - qué vender;
    - la receta más rentable que puedes fabricar;
    - el resto, farmeando a tu ritmo, con un **tiempo estimado** sacado de tus sesiones de farmeo. Sin sesiones no inventa un tiempo: te propone medir tu ritmo.
  - **Subir de nivel:** tus personajes por debajo de 80 y los tomos de conocimiento o escritos de experiencia que ya tienes.
  - **Legendarias y colecciones:**
    - legendarias de las que ya tienes una parte (con tu cuenta: «¿Quieres completar Amanecer? Ya tienes Alba»);
    - la legendaria que tienes más cerca;
    - colecciones a punto de acabar;
    - objetos de tu inventario que son un paso de una colección que no has terminado.
- **«Para ti» en Inicio:** hasta 4 recomendaciones con icono, avance y un botón.
- **Lo que ya completaste no sale**, ni los pasos de colección que ya registraste.

## 🗺 «¿Te guío para explorarlo?» en mapas que ya tienes

Al entrar en un mapa, el menú ofrecía explorarlo aunque ya lo tuvieras completo, por ejemplo en la capital. El juego no le dice a la API qué mapas tiene completos cada personaje. Por eso hay un botón nuevo, **«✔ Ya lo tengo completo»**: ese mapa no se vuelve a ofrecer con ese personaje. Tampoco se ofrece un mapa si ya marcaste todos sus puntos con la guía.

## 🎨 Lavado de cara

- Tarjetas con esquinas redondeadas.
- Pestañas con la elegida resaltada.
- Botones redondeados.
- Recomendaciones con icono y barra de avance.

## 🔍 Revisión

Dos revisiones aparte, una para lo de dentro del juego y otra para lo demás. Encontraron un fallo crítico y varios menores, todos arreglados:
- **Crítico:** el punto de avisos del lobo, al aparecer, lanzaba un error que paraba todo lo del juego (la flecha, los eventos y la ruta) hasta reiniciar.
- **La escala de la ruta** ya tiene en cuenta el tamaño de la interfaz del juego.
- **La capa de la ruta** solo ocupa el minimapa cuando el mapa está cerrado, y desaparece si no hay nada que pintar. Antes ocupaba toda la pantalla y se redibujaba 10 veces por segundo.
- **Ocultar el menú con el mapa abierto o en combate** vuelve a funcionar, y el menú no se queda en el escritorio con el juego minimizado.
- **La ventana del juego** se busca por la que está delante, si es del juego, y no por el lanzador.
- **«Preparando»:**
  - espera a que se cargue tu enciclopedia guardada (antes, 20 segundos a ciegas);
  - dice «reintentando» si no hay conexión y, si falla una actualización, lo dice abajo;
  - los nombres en inglés van ya en segundo plano;
  - Alt+F4 cierra;
  - la barra de Inicio no se queda puesta.
- **El plan de oro** contaba dos veces los materiales que sirven para fabricar. Ahora cuenta la ganancia de la mejor receta.
- **Recomendaciones:** fuera las colecciones ocultas o que aún no puedes empezar.
- **Sin sombras en las tarjetas:** en WPF emborronaban el texto.

## Lo que queda

- **Lo de dentro del juego no se ha probado con el juego abierto** (yo no tengo el juego). Valídalo tú:
  - el sitio del lobo (muévelo con Mayús + arrastrar si no cae bien);
  - si la ruta cae en su sitio en el mapa grande y en el minimapa (usa el ajuste de escala);
  - en el minimapa, si gira hacia el lado bueno con la rotación activada, y su sitio arriba o abajo.
- **La ruta solo se pinta sobre el mapa y el minimapa**, no en el suelo en 3D como los rastros de TacO. Eso sería un proyecto aparte.
- **«Qué matar y dónde» para hacer oro:** Alfa Wars no tiene datos fiables de cuánto da cada sitio de farmeo. El tiempo sale de tus propias sesiones de farmeo.
- **La medida de 10 minutos no se pudo repetir:** tenías Alfa Wars 3.0 abierta y solo puede haber una a la vez, así que no la cerré. La de la 3.0 dio memoria estable.
- **Con dos monitores de distinta escala (DPI)**, la capa del juego puede no cuadrar en el monitor secundario.
- **Lo del León Negro:** lo interpreté como la oferta de explorar el mapa en la capital. Si era otro mensaje, dime cuál y lo miro.

## Pruebas

- **816 pruebas, todas pasan. 6 son nuevas:**
  - lo que se lee del juego para pintar;
  - la ruta en el mapa grande;
  - el minimapa (y fuera de él);
  - el sitio del lobo;
  - el plan de oro;
  - las recomendaciones (sin lo completado).
- **Con una cuenta real:** las recomendaciones salen en 16 ms. Con tu cuenta, «¿Quieres completar Amanecer? Ya tienes Alba».
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
