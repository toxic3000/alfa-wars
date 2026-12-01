# Alfa Wars 0.9.8 · Accesible de punta a punta

Foco: terminar lo que quedó de accesibilidad en la 0.9.7 y cerrar el pendiente más viejo (desde la 0.9.0): los desafíos de héroe guardados por su orden.

**Estado: 5 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Es una versión corta: lo que quedaba eran pocas cosas, pero cada una toca muchas pantallas.

## Mejoras

### Con lector de pantalla y teclado (1–4)
1. **Las filas y tarjetas que se pulsan se presentan como botones, con su nombre, y el lector las puede pulsar.** Antes se llegaba a ellas con Tab y no se oía nada: un panel no existe para el lector. Son las de:
   - Oro (cada objeto);
   - «¿Dónde lo tengo?» en Cuenta;
   - las tarjetas de tus personajes y su equipo;
   - los eventos («ver su horario de hoy»);
   - los logros previos y los pasos de un logro;
   - las sugerencias de objetivos;
   - el premio de un logro en la ficha de un objeto.

   Con tu cuenta se oye, por ejemplo, «Casco: Sombrero vetusto ligero de berserker. Abrir su ficha»: 23 filas en Oro, 16 en Cuenta, 20 en Personajes y 72 en Eventos.
2. **Cada botón se llama como su texto.** Antes se llamaba como su globo de ayuda: «⧉ Código de chat» se oía como «Copia el enlace…», y decir «pulsa Código de chat» con el control por voz no funcionaba. Ahora:
   - el globo queda como descripción;
   - los botones de solo icono (✕, ⧉, ▲) siguen usando su ayuda: «Cerrar», «Minimizar»…
3. **El horario de Eventos ya no depende del color:**
   - la hora en curso dice «· ahora» y la siguiente «· próxima»;
   - las pasadas salen tachadas y el lector dice «01:30, pasada».
4. **Las cajas de búsqueda se iluminan al tener el foco** (arriba, Enciclopedia, Logros, Guías y Ctrl+K). Antes solo se veía el cursor.

### Tu progreso de exploración (5)
5. **Los desafíos de héroe se guardan por su id de la API** («0-7»), no por su posición en la lista.
   - Antes, si la API cambiaba el orden, la marca pasaba a otro desafío sin avisar.
   - Lo que ya tenías marcado se pasa al id la primera vez que se actualiza cada mapa, en todos tus personajes. Se usa el orden de ese momento, que es el mismo que ves hoy, así que no cambia nada de lo que ves.
   - Tú no tienes progreso de exploración guardado, así que a ti no te afecta: es para quien sí lo tenga.

## Comprobado y sin cambios
- **El instalador y las versiones anteriores a la 0.8.7.** Pendiente desde la 0.9.0: que espere a que se cierren solas en vez de cerrarlas a la fuerza.
  - Esas versiones no atienden el aviso de cierre, y cerrar su ventana no las cierra (el panel del juego sigue abierto). La única forma es cerrarlas a la fuerza.
  - Desde la 0.8.6 tus ajustes se guardan 0,6 s después de cada cambio, así que como mucho se pierden esos 0,6 s.
  - Se deja como está.

## Lo que queda
- El selector de colores de Ajustes y el panel del juego siguen sin presentarse como botones al lector. Todo lo del panel se puede hacer también desde la ventana.
- No se probó con Narrador ni NVDA de verdad, sino leyendo lo que estos reciben (UI Automation).

## Pruebas
- **666 pruebas, todas pasan. 18 son nuevas:**
  - el nombre de un botón;
  - los ids de desafíos;
  - el paso del progreso por orden al id: en todos tus personajes, sin tocar otros mapas, sin confundir el mapa 15 con el 150, y sin repetirlo.
- **Arnés `a11y098` con tu cuenta** (tus archivos se restauran después), leyendo lo que ve UI Automation:
  - filas de Oro, Cuenta, Personajes y Eventos como botones que se pueden pulsar, con su nombre;
  - botones con su texto («Tyria central») y los de icono con su ayuda («Minimizar»);
  - horas pasadas tachadas y leídas «pasada».
- **Arnés `tema084`:** todas las pestañas se ven igual que antes con los botones nuevos.
- Se comprobó en la API que los desafíos tienen id (Valle de la Reina: 7 desafíos, con ids como «0-7», «0-8», «0-9»).
