# Alfa Wars 0.9.12 · Eventos a su hora, logros bien contados y nada de nombres en directo

Foco: dos partes que aún no tenían su propia revisión, más lo que quedó pendiente de la 0.9.11.
- **Todo lo que va con la hora:** eventos, favoritos y sus avisos, reinicios diario y semanal, Hoy y el plan del día.
- **Logros, personajes y los objetivos que salen de ellos.**

Dos agentes aparte leyeron el código buscando fallos que un jugador notaría. Cada hallazgo se comprobó en el código antes de arreglarlo.

La revisión de la hora confirmó que lo principal está bien:
- el cálculo de la próxima vez de cada evento;
- los reinicios: 00:00 UTC el diario y lunes 07:30 UTC el semanal;
- las zonas horarias raras, como India (UTC+5:30) o UTC−12.

**Estado: 24 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### Eventos y reinicios (1–10)
1. **Un aviso de evento que esperó con el panel oculto sale con los minutos de ahora, y no sale si el evento ya empezó.** Antes: «Tequatl en 5 min» veinte minutos después, al volver al juego.
2. **El tren de jefes y el plan del día no se saltan un jefe que sigue en marcha.** Antes, a las 00:05 UTC el tren ponía «Tequatl a las 03:00» mientras Tequatl estaba en marcha. La lista del panel decía «ahora».
3. **Lo «hecho hoy» se olvida justo en el reinicio, no en la siguiente lectura de la cuenta.**
   - Antes podían pasar hasta 5 minutos con el juego cerrado y la ventana oculta, o más al despertar el PC.
   - Mientras tanto no avisaba de un favorito justo después del reinicio, y ponía «✔ ya lo hiciste hoy».
4. **Una lectura que empieza a las 23:59:58 ya no cuenta como de después del reinicio.** Trae los jefes de ayer: antes se quedaban «hechos» todo el día siguiente.
5. **Al atrasar la hora en otoño, la cuenta sigue leyéndose sola.**
   - Antes se paraba una hora: oro, marcas ✔ y Bóveda congelados.
   - El tiempo de la sesión, la pausa del Bazar sin conexión y la renovación de precios tenían el mismo fallo.
6. **Tras el reinicio, la Bóveda dice «se actualiza tras el reinicio».** Antes decía que a tu clave le faltaba el permiso «progression».
7. **«Tus favoritos» va por orden de hora y dice el día si no es hoy** («mañana 08:00», «sábado 08:00»). Antes iba en cualquier orden y «08:00» sin más no decía cuál.
8. **«Horario de hoy» marca como «ahora» lo que empezó antes de tu medianoche y sigue en marcha.**
9. **Si cambias la zona horaria de Windows con Alfa Wars abierto, las horas cambian ya.** Antes hacía falta reiniciar Alfa Wars.
10. **El reinicio del panel se actualiza cada 30 s de verdad.** Con el juego cerrado eran 150 s.

### Logros, personajes y objetivos (11–20)
11. **Modo para retransmitir: la ruta de tus objetivos ya no enseña el nombre del personaje** que lo fabrica («lo fabrica …», «tu mejor nivel es 400 (…)»). Salía en el panel del juego, en la lista de pasos y al copiar la ruta.
12. **Modo para retransmitir: la pestaña Personajes oculta siempre los nombres.** Antes un personaje nuevo o renombrado, o la lista de la cuenta sin leer, enseñaba el nombre de verdad en la lista, la cabecera, la build copiada y la comparación.
13. **«¡Conseguiste…!» sale y suena en el juego aunque tengas la ventana abierta.** Antes la ventana lo veía primero, solo en su barra de abajo, y en el juego no pasaba nada.
14. **No más «¡Conseguiste…!» por logros de hace años.** Pasaba al seguirlos sin la cuenta leída o al cambiar a otra cuenta. La primera vez que se ven con tus datos, si ya estaban hechos se apuntan sin celebrarlo.
15. **Las colecciones que piden N de M pasos (por ejemplo, 8 de 10) piden solo los que faltan, los más baratos.** Antes la ruta pedía todos. «Termínalas comprando» sumaba el oro de todos, o la dejaba fuera si uno no se podía comprar.
16. **En Logros, una de esas colecciones terminada marca solo los pasos que hiciste** y dice «PASOS (8 de 8, entre 10)». Antes salían los 10 con ✔.
17. **Si quien tiene la disciplina la tiene inactiva, la ruta lo dice** («reactívala con su maestro artesano»), y prefiere a quien la tiene activa.
18. **«Casi lo tienes» en el plan del día sale de la misma lista que «Casi completados» en Logros.** Sin repetibles, diarios ni logros sin nombre, y al 75 % como allí.
19. **Los logros ocultos ya no salen en «Casi completados».** El juego no los enseña hasta hacerlos: era un destripe.
20. **«(N al 75 % o más)» cuenta todos,** no solo los 80 que se enseñan.

### Lo que quedó de la 0.9.11 (21–24)
21. **Sin conexión al abrir Alfa Wars, «API sin respuesta» sale ya.** Antes podías ver hasta un minuto de «actualizando…».
22. **Si falla la lectura de un personaje, solo se rellena ese con los datos de antes.** Antes los objetos de todos, ya leídos, se sumaban otra vez: cantidades dobles y algún «¡Conseguiste…!» falso.
23. **En mantenimiento, la descarga de la enciclopedia se rinde antes.** Eran hasta 21 consultas por página y unos 50 s; ahora 9. Termina bien al volver la API.
24. **F5 durante una lectura espera a la relectura antes de decir «✔ Cuenta actualizada».**

## Lo que queda (no se arregló, y por qué)
- **Puntos de logro de logros que no están en tu enciclopedia descargada.** Por ejemplo, logros nuevos tras un parche. No se pudo confirmar que pase. La enciclopedia se puede volver a descargar en Ajustes.
- **El reinicio en el panel puede decir «0 h 00 min» en el último minuto** y el plan del día redondea hacia arriba. Es cosmético.
- **La comisión mínima de 1 c en objetos de menos de ~20 c y los días del historial por la hora de tu PC,** como en la 0.9.11.
- **Si una colección pide N de M y un paso que se deja fuera ya lo tienes en el inventario,** la ruta puede no contar ese objeto para otro objetivo de la misma ruta. Es raro y no da cifras falsas de oro.
- **Nada de esto se probó jugando, cruzando un reinicio de verdad ni cambiando la hora del PC.** Se comprobó en el código y con pruebas.

## Pruebas
- **682 pruebas, todas pasan. 2 son nuevas:**
  - el tren de jefes incluye un jefe que empezó hace 10 minutos y sigue en marcha;
  - los logros ocultos no salen en «casi completados».
