# Alfa Wars 0.9.7 · Para todos: teclado, lector de pantalla y descargas que no se pierden

Foco: que la 1.0 la pueda usar todo el mundo, y que una conexión mala no te haga perder la descarga.
- Un agente aparte revisó en el código cómo se usa Alfa Wars **solo con teclado** y **con lector de pantalla** (Narrador, NVDA). Encontró 11 problemas.
- Se arreglaron 7 enteros y uno en parte (las tarjetas de Inicio sí, otras filas todavía no). Lo que falta está al final.
- Además, la descarga de la enciclopedia ahora se retoma donde se cortó (pendiente de la 0.9.6).

**Estado: 9 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### La descarga no se pierde (1)
1. **Si la descarga de la enciclopedia se corta, el siguiente intento sigue donde se quedó.**
   - Cada página se guarda al llegar, y funciona también si cierras Alfa Wars.
   - Las páginas guardadas valen 24 horas y se borran al terminar bien.

   **Probado de verdad** (en una carpeta aparte, sin tocar tus datos):
   - el primer intento se cortó a los 25 s con 66 páginas;
   - el segundo dijo «Objetos (retomando: 66 ya estaban)» y terminó con 74,527 objetos, 15,437 recetas y 8,361 logros, igual que tu enciclopedia, sin repetidos;
   - la carpeta temporal se borró al acabar.

### Solo con teclado (2–5)
2. **Ctrl+K:**
   - Esc la cierra e Intro hace lo elegido también con el foco en la lista; antes, solo mientras escribías;
   - el Tab ya no se va a lo que hay detrás;
   - Ctrl+1…0 ya no cambian la pestaña de detrás.
3. **El asistente de bienvenida:**
   - el foco entra en él al abrirse;
   - el Tab no se escapa a la página de detrás;
   - Esc lo cierra e Intro pulsa «Empezar».
4. **Intro hace lo que antes solo hacía el doble clic:**
   - usar una guía tuya (antes era la única forma de cargarla);
   - abrir un objeto del árbol de la ruta o un paso;
   - copiar el punto de ruta de una lista de exploración.
5. **El foco se ve donde no se veía:** desplegables, filas de listas, opciones, deslizadores, secciones plegables y el árbol. Antes salía el rectángulo negro de Windows, invisible sobre el fondo oscuro.

### Con lector de pantalla (6–9)
6. **Las filas de las listas dicen su nombre.** Por ejemplo, «Mithril mejorado por la Niebla, Trofeo». Antes leían el tipo interno con todos sus campos («FilaVM { Id = 19721, … }»). Es así en:
   - la Enciclopedia;
   - tus objetivos, sus pasos y compras;
   - los logros y sus categorías;
   - los mapas y puntos;
   - los personajes;
   - Ctrl+K;
   - el árbol de la ruta.
7. **Las tarjetas de Inicio se leen como botones**, con su nombre, y se pueden pulsar desde el lector. Antes eran invisibles para él.
8. **Se anuncia lo que pasa:**
   - la barra de abajo («Cuenta actualizada», «Copiado…»);
   - el resultado de probar la clave.
9. **La caja de la clave de API dice qué es**, también la de puntos del modo para retransmitir, y la ventana de la clave se cierra con Esc.

## Lo que queda
- Otras filas y tarjetas que se pulsan (sugerencias, «¿dónde lo tengo?», equipo, pasos de logros) se usan con teclado, pero el lector de pantalla aún no las presenta como botones. Hace falta cambiar cómo se construyen; ya funciona con las tarjetas de Inicio.
- En los botones con texto y globo de ayuda, el lector dice el globo en vez del texto del botón.
- En el horario de Eventos, «ahora», «próximo» y «pasado» se distinguen solo por el color.
- El panel del juego solo se usa con ratón. Todo lo que hace se puede hacer también desde la ventana.
- Lo que queda de la 0.9.0: desafíos de héroe por id, y que el instalador espere a versiones muy viejas.

## Pruebas
- **648 pruebas, todas pasan. 6 son nuevas:**
  - páginas guardadas: leer, caducar, borrar solo lo suyo, archivo roto;
  - qué se lee en las listas.
- **Arnés `desc097`:** descarga real cortada y retomada (arriba).
- **Arnés `a11y097` con tu cuenta**, leyendo lo que ve UI Automation, que es lo que usan Narrador y NVDA (tus archivos se restauran después):
  - tarjeta de Inicio = botón «Personajes» que se puede pulsar;
  - fila de Ctrl+K «Oro: qué vender, Ir a»;
  - Esc con el foco en la lista cierra la paleta;
  - el asistente pone el foco en «Empezar» y bloquea lo de detrás, y Esc lo cierra;
  - fila de la Enciclopedia «Mithril mejorado por la Niebla, Trofeo».
- No se probó con Narrador ni NVDA de verdad, sino leyendo lo que estos reciben.
- **Memoria:** la prueba de humo marcó una vez 261 MB. Era el pico normal del arranque, que el registro apunta en todas las versiones (249–266 MB «antes de soltar lo del arranque»): la prueba midió justo antes de que se suelte. Medido en 3 arranques de 30 s: 67–84 MB de RAM, panel visible en 0,57 s. Igual que la 0.9.6.
