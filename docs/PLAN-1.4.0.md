<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.4.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.4

### Tu build frente a la de una guía

La mejora 10 del estudio de qué usan y piden los mejores jugadores de Guild Wars 2, la última que quedaba.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 🧬 Comparar con la build de una guía (Personajes)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.4.0/docs/capturas/personajes-guia.png" width="720" alt="Comparar con la build de una guía">

**Lo que hacen hoy los jugadores de contenido difícil:** copian la build de Snow Crows, MetaBattle o Hardstuck y la montan a mano en el juego, comparando rasgo por rasgo. Para guardarlas y compartirlas usan módulos como Builds Manager.

**En Alfa Wars**, cada personaje tiene una tarjeta nueva:
- **pegas el código de build de la guía** (empieza por `[&D`) y te dice, en frases cortas, **qué cambiar en tu build activa**:
  - qué especialización poner y en lugar de cuál;
  - qué rasgo elegir en cada nivel;
  - qué curación, utilidades y élite llevar. Las utilidades se comparan sin importar el orden;
  - las leyendas del retornado y las mascotas del guardabosques;
- si la build ya es igual, te lo dice con un ✔;
- **se recuerda el código para cada personaje**: al volver, la comparación sale sola;
- te dice **las armas de la guía** cuando el código las trae;
- **copia el código de tu build** para pegarlo en el juego o pasárselo a alguien.

**El código del juego no lleva el equipo** (ni prefijos, ni runas, ni sigilos). Por eso la tarjeta te enseña **los atributos que llevas puestos**, por ejemplo «Berserker ×12», para que los compares con la guía.

**Cómo se comprobó:**
- las builds reales de 10 plantillas de una cuenta real (nigromante, guardabosques, hipnotizador, ingeniero, guerrero, retornado y guardián) se convierten en código y se vuelven a leer sin una sola diferencia;
- el código de ejemplo de la wiki se lee como dice la wiki.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **Podía decir «✔ igual» sin haber podido leer la guía:** sin conexión, o tras un parche con una especialización nueva, los rasgos y habilidades que no se podían traducir se saltaban. Ahora:
  - si falta algún dato del juego se vuelven a pedir;
  - si aun así no se puede, lo dice;
  - una habilidad que no se reconoce sale como aviso.
- **«Copiar el código de tu build» podía dar un código a medias:** ahora no copia nada si falta un dato.
- **El código copiado dejaba vacías las habilidades, leyendas y mascotas bajo el agua:** ahora las lleva.
- **Con dos especializaciones distintas** decía las dos veces «en vez de» la misma.
- **Lectura del código:** ahora vale pegado junto a otros enlaces (un objeto, un punto de ruta) y sin el relleno final.
- **Dos clics seguidos** en Comparar podían dejar el resultado de la comparación anterior.

## Lo que queda

- **El equipo de la guía:** el código de build no lo lleva, así que se compara a mano con los atributos que llevas.
- **El código que copias de tu build** no lleva las habilidades de la leyenda inactiva del retornado ni las armas.
- **No se probó pegando el código en el juego,** porque eso necesita el juego abierto. Se comprobó con la ida y vuelta de builds reales y con el ejemplo de la wiki.

## Pruebas

- **736 pruebas, todas pasan. 6 son nuevas:**
  - lee el código de ejemplo de la wiki;
  - escribir y leer da la misma build, sin ninguna habilidad en blanco;
  - con datos a medias no da nada por igual ni copia un código incompleto;
  - encuentra la build entre otros enlaces y sin relleno;
  - dice qué cambiar para llevar la de la guía;
  - lee las armas de los códigos nuevos.
- **Con builds reales:** las 10 plantillas de una cuenta real se convierten en código y se vuelven a leer sin diferencias, también bajo el agua.
- **Captura de una cuenta real en modo retransmitir:** un nigromante comparado con otra de sus builds, puesta como si fuera la de una guía.
