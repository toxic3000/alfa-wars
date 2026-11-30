# Alfa Wars 0.8.9 · Explorar y buscar sin tropiezos

Foco: lo pendiente de oro y Bazar de la 0.8.8, y dos auditorías nuevas de lo que quedaba sin revisar:
- exploración de mapas y buscador (17 hallazgos);
- las pestañas Hoy y Cuenta (12 hallazgos). Esta auditoría comprobó contra la API real los nombres de los 15 jefes, los 19 cofres de mapa y los 30 encuentros de incursión: todos estaban bien.

Cada hallazgo se comprobó en el código.
**Estado: 29 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar. Lo que no se hizo está al final.

## Lo más grave que se encontró
- **En algunos mapas, explorar no marcaba nada solo.** El mismo mapa sale varias veces en la API y el juego puede dar cualquiera de esos números. Si daba uno que la lista había descartado, el mapa «no existía»: no se ofrecía explorarlo, el panel decía «Viaja a X» estando en X y ningún punto se marcaba solo.
- **Los tipos de punto ocultos podían desaparecer para siempre:** tras pulsar ⟳ en el panel, aunque volvieras a mostrarlos, no volvían.
- **Las metas de Eventos nunca se daban por hechas al reclamar su cofre:** la cuenta guarda el nombre con espacios y se comparaba con guiones bajos. Hoy sí lo veía; Eventos no.
- **Un cambio de la 0.8.8 dejaba fuera de «Puedes desbloquear ya» las armas ligadas a la cuenta** que nunca equipaste, justo las que más interesan.

## Mejoras

### Oro y Bazar (1–6)
1. **El aviso de venta dice lo que te espera en la entrega del Bazar:** el 90 % de lo vendido, porque el 5 % de publicar ya lo pagaste al ponerlo. Antes decía el 85 %.
2. **El plan de reventa cuenta el 5 % de publicar** en lo que necesitas (antes un plan de 100 o necesitaba ~106 o).
3. **«Fabrica con lo que ya tienes» no gasta lo que apartan tus objetivos** ni lo que llevas puesto.
4. Lo que apartan tus objetivos cuenta solo lo que de verdad sale de tu inventario: no las sobras de otra receta ni lo marcado a mano.
5. Los objetivos ya conseguidos no apartan nada.
6. La caché de precios se lee con su cerrojo (otro hilo puede estar escribiendo).

### Exploración de mapas (7–13)
7. **Cualquier número de un mapa sirve:** se recuerda a qué mapa de la lista corresponde cada versión.
8. **Los tipos ocultos no se pierden al recalcular la ruta.**
9. **Al llegar al mapa, la ruta se ordena desde donde estás.** Antes, si la elegiste desde otro sitio o al retomar al abrir la app, empezaba por el primer punto de ruta de la lista, que podía estar en la otra punta.
10. **Las vistas ya no se marcan solas al pasar por debajo.** Las coordenadas del mapa no tienen altura, y hay que escalarlas: se marcan con «Hecho».
11. Los puntos de maestría no cuentan para el «completado» del mapa, igual que en el juego. Siguen en la lista.
12. Con dos puntos pendientes, se va primero al más cercano.
13. La ruta ya no acaba con un salto largo de vuelta: se prueba invertir el final.

### La pestaña Guías y la Enciclopedia (14–16)
14. **«Copiar puntos de ruta» copia en tandas que caben en el chat del juego** (unos 199 caracteres). Cada clic copia la siguiente tanda. Antes se perdía el final al pegar.
15. Un mapa a 199 de 200 dice «99 %», no «100 %» sin ✔.
16. «400 resultados o más» cuando son exactamente 400 (antes decía «Más de 400»).

### Buscador (17–19)
17. **El apóstrofo no parte las palabras:** «zojjas claymore» encuentra «Zojja's Claymore».
18. **Las palabras de enlace no son obligatorias:** «moneda de mistica» y «glob of ecto» encuentran lo que buscas.
19. Un párrafo pegado en el buscador ya no congela la ventana (se usan las 8 primeras palabras).

### Hoy y Cuenta (20–29)
20. **Las metas se dan por hechas al reclamar su cofre**, también en Eventos y en el tren de jefes.
21. **Las regiones de maestría salen con su nombre** (Heart of Thorns, Path of Fire, End of Dragons…). Antes salían los códigos de la API: «Maguuma», «Desert», «Jade».
22. **«Puedes desbloquear ya» vuelve a incluir las armas y armaduras ligadas a la cuenta** que tienes guardadas.
23. Lo que espera en la entrega del Bazar ya no se sugiere «equípalo un momento» (no se puede hasta recogerlo).
24. La primera lectura de la cuenta al abrir la app también se completa con lo guardado. Antes, un fallo en los jefes al abrir dejaba «0/15» aunque hubieras matado a Tequatl.
25. Pasado el reinicio con la API caída, Cuenta ya no se repinta cada minuto (perdiendo lo que buscabas en «¿Dónde lo tengo?»).
26. «Te quedan N ofertas de esta temporada» cuenta solo las que tienen límite. Antes nunca llegaba a 0.
27. «LEGENDARIAS» sin los permisos de la clave dice «—» y por qué (antes «0»).
28. **Tu colección: si la API no responde, se reintenta** al volver a la pestaña. Antes quedaba vacía 10 minutos.
29. **Con el permiso «unlocks», una colección vacía se explica como «la API no responde»**, no como que a tu clave le falta el permiso. Del mismo modo, Hoy sin el permiso «progression» dice «—» y por qué, en vez de «0 / 15».

## Lo que queda
- Exploración: que los desafíos de héroe se identifiquen por el id de la API y no por su orden. Cambiarlo ahora perdería el progreso que ya tienes marcado.
- Avisar «¡explorado!» también cuando el último punto se marca a mano.
- Que el botón de copiar el punto de ruta elija uno ya descubierto.
- Tienda de la Bóveda: «Con tu aclamación podrías comprar N × …» suma como si todas se vendieran al mismo precio; debería decir que es un máximo.
- Pendientes «del día» que se reinicien solos.
- Monedas que se cambian por el mismo objeto (la demanda se cuenta para cada una).
- Precio «realista» 1 c por encima del que se recomienda poner: no se tocó, porque cinco pruebas fijan ese comportamiento a propósito.

## Pruebas
- 558 pruebas, todas pasan. 13 son nuevas:
  - el capital de la reventa con la tasa de publicar;
  - el apóstrofo y las palabras de enlace del buscador;
  - un párrafo pegado;
  - ordenar 2 puntos y el final de la ruta;
  - las tandas de códigos;
  - el cofre tal como lo guarda la cuenta;
  - las regiones de maestría.
- El aviso de venta se actualizó al 90 %.
- Arnés `tema084` con tu cuenta real: todas las pestañas, y el registro queda sin errores.
