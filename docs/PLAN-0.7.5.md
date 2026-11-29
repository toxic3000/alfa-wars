# Alfa Wars 0.7.5 · Bóveda y colecciones

Foco: arreglar lo que quedó pendiente en la 0.7.4 (la aclamación de la Bóveda contada dos veces) y revisar la ficha de logros con la cuenta real, que no se había mirado.
**Estado: 5 mejoras, todas hechas.**

## Lo que se encontró
1. **Pendiente de la 0.7.4:** con varios objetivos, la pista de la tienda de la Bóveda contaba con toda tu aclamación en cada uno. Con Crepúsculo y Aurora, proponía gastar 189 y 450 de los 450 que tienes.
2. **«Miniaturas de Acero» listaba «Paso 1 … Paso 5»** sin decir qué miniatura es cada uno, aunque la app ya tenía sus nombres (contenido/desbloqueos.json) y los usaba en «Termínalas comprando».
3. En «Coleccionista de basura» (50 de 51), el único paso que falta quedaba debajo de los 50 hechos.

## Mejoras
1. **La aclamación y lo que queda de cada oferta se reparten entre tus objetivos por prioridad** (el orden de «Lo que sigues»): Crepúsculo, 21 monedas por 189; Aurora, 29 por los 261 restantes.
2. **Los pasos de colección que piden una mini o un aspecto dicen su nombre** («Miniatura de Ryland Atrapacero»), con su icono y el objeto que lo da (clic: su ficha).
3. **Los pasos que te faltan salen primero**, en el orden del juego; los hechos, después.
4. Si hay objetos que dan la mini o el aspecto, se ve cuál («lo da «…»»).
5. Novedades de esta versión en Inicio.

## Pruebas
- 2 pruebas nuevas (430 en total, todas pasan): el segundo objetivo solo cuenta con la aclamación que deja el primero (189 + 261 = 450) y lo que queda de cada oferta también se reparte.
- Arnés `obj074` con la cuenta real: las pistas de la Bóveda de Crepúsculo (189) y Aurora (261).
- Arnés `logro075`: Casi completados, Colecciones en curso y Termínalas comprando, con capturas; «Cristal cargado» sale primero y las miniaturas con nombre.
