# Alfa Wars 4.1.1: llegar a otro mapa, por el mapa

Arreglos de la prueba en el juego de la 4.1.

## Qué cambia

- **Con el destino en otro mapa, el cuadro te dice el camino más directo:** «Mapa (M): doble clic en el aro dorado», a qué punto de ruta viajar («✈ Viaja a: …») y cuánto se camina después («Allí: Gran sierpe de la selva · 130 m a pie»).
- **En el mapa grande (M), el camino por pasos:** la línea va de ti al aro dorado (donde viajas) y de ahí, en dorado, hasta el evento (lo que caminas). Antes iba en línea recta de ti al evento. La etiqueta dice ① doble clic en el aro dorado y ② cuántos metros a pie, y el aro lleva su propia etiqueta «① Doble clic aquí para viajar».
- **Avisos con sonido:** al llegar al mapa del destino («Ya estás en … Sigue la flecha: 130 m hasta …») y cuando empieza el evento al que vas.
- **El código del punto de ruta para el chat** se sigue copiando al pulsar «✈ Viaja a…», y el aviso explica que el juego lo convierte en enlace al enviarlo.
- **El lobo de arriba a la izquierda, más claro**, a la par de los iconos del juego (antes era más oscuro y dejaba pasar el fondo).

## Estado honesto

- Probado en el juego: el aro dorado y la línea en el mapa grande.
- El código para el chat es correcto (comprobado con los datos del juego), pero pegarlo no enseña el nombre: eso lo hace el juego solo al enviar el mensaje. Por eso el camino principal es el mapa.
- 1008 pruebas automáticas.
- El manual en PDF, en 10 idiomas, ya cuenta lo de esta versión (se actualizó después de publicarla). Las traducciones no las ha revisado nadie nativo.
