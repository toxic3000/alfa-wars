<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.4.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 3.3

### Sigue las flechas

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.4.0/docs/capturas/juego-camino.png" width="820" alt="Flechas en el suelo hacia el siguiente punto (dibujo de muestra)">

</div>

---

Menos datos y más guía: eliges un dibujo y sigues las flechas.

## ➤ El camino, dentro del juego

- **Flechas en el suelo** desde tus pies hasta el siguiente punto, y una columna de luz donde tienes que llegar.
- **Lo que ya andaste desaparece:** el camino empieza siempre en ti.
- **¿El destino no sale en pantalla?** Una flecha en el borde te dice hacia dónde girar.
- Cada cosa tiene su color: dorado los puntos de héroe, turquesa los de dominio, rosa las misiones…

## ⛰ Rutas de lo que tú quieras

Pulsa el lobo del juego (o **Ctrl+Alt+O**) y elige:

- **Explorar el mapa**, entero.
- **Solo puntos de héroe** o **solo puntos de dominio**. Al acabar un mapa, «Seguir» te lleva al siguiente donde te queden.
- **Una misión:** te propone las que siguen en tu historia, o busca cualquiera por su nombre.
- **Un evento**, o solo vistas, corazones o puntos de ruta.

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.4.0/docs/capturas/juego-menu.png" width="720" alt="El menú del lobo: ¿Qué quieres hacer?">

## 🧭 Un cuadro pequeño de verdad

Solo dice **a dónde vas y qué sigue**. Qué hacer allí y los botones («Hecho», «Luego», «Parar») salen al llegar o al pasar el ratón. Se arrastra a donde quieras.

## 🏠 Inicio y Guías, muy visuales

- **Inicio:** ocho botones grandes. Todos tus datos de antes siguen ahí, guardados en «Ver todos mis datos».
- **Guías:** el mapa del juego dibujado, con tu ruta encima, y una lista de misiones con buscador.

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.4.0/docs/capturas/inicio.png" width="720" alt="Inicio, con ocho botones grandes">

## 🐺 El lobo, más a la derecha

Ahora empieza a 400 px de la esquina (antes 334) y tiene en cuenta la escala de Windows, así que ya no tapa el icono del León Negro. Y se mueve arrastrándolo, sin Mayús.

## 🔍 Revisión

Una revisión independiente encontró 20 cosas. Las más importantes, ya arregladas:

- El camino se pintaba encima de la ventana de Alfa Wars.
- «Siguiente mapa» podía mandarte a copias de eventos o a la sala de PvP.
- Al acabar un mapa entero no había forma de seguir, y el cuadro se quedaba puesto.
- Una misión te mandaba de mapa en mapa: la wiki da sus sitios, no su orden. Ahora te lleva a donde empieza y, desde ahí, manda la estrella verde del juego.
- Una misión a la que ya habías llegado volvía a empezar al abrir Alfa Wars.

## Lo que queda

- **No se ha probado dentro del juego.** Se probó con un juego simulado. Lo primero que hay que mirar es el sitio del lobo y que las flechas apunten bien.
- **El camino va en línea recta.** Ni el juego ni la API dicen por dónde van los caminos ni a qué altura está cada punto: no rodea montañas ni sabe si hay que bajar a una cueva.
- **Puntos de héroe:** hoy la API responde «ninguno» para todos los personajes, así que Alfa Wars no sabe cuáles tienes. Los da por hechos cuando paras encima y te vas, o con «Hecho». Los de dominio sí los sabe.
- **Las misiones sin sitio conocido** en la wiki no salen, y en algunas solo se sabe el mapa.
- **Las imágenes de dentro del juego** son dibujos de muestra, no capturas de GW2.

## Pruebas

**855 pruebas automáticas**, todas correctas (eran 827 en la 3.2).
