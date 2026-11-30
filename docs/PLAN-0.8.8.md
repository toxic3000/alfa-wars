# Alfa Wars 0.8.8 · Cuentas que cuadran

Foco: lo que quedaba pendiente de la 0.8.7, y dos auditorías nuevas de lo que no se había revisado: los cálculos de oro y del Bazar (16 hallazgos), y logros, personajes y eventos (16). Cada hallazgo se comprobó en el código. Los de oro también con tu cuenta real.
**Estado: 40 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar. Lo que no se hizo está al final.

## Lo más grave que se encontró
- **Lo ligado al usarlo se valoraba a precio de mercado y se sugería venderlo.** Con tu cuenta, esto inflaba «Si vendes ya» unos 150 o. Por ejemplo, decía que podías vender por casi 16 o tu Alba, que está ligada. Afectaba a unos 300 huecos.
- **Los eventos que cruzan la medianoche UTC salían dos veces**, y el aviso de favorito sonaba dos veces (por ejemplo, la Noche del Vergel, de 23:45 a 00:10).
- **«Hecho hoy» marcaba también los jefes de mañana**, y los ocultaba con «Ocultar lo ya hecho».
- **La comisión del Bazar se calculaba por unidad redondeando hacia abajo:** 250 objetos a 1 c valían 0, en vez de 212 c.

## Mejoras

### Panel del juego (1–9)
1. **El panel no roba el foco al juego** al aparecer, ni la primera vez ni al volver tras un combate, el mapa o una carga.
2. **Si el panel quedó fuera de la vista, se mira con tus monitores de verdad.** Antes podía quedar en un hueco entre dos monitores de distinto tamaño.
3. «Volver a la posición inicial» lo lleva al monitor principal, siempre visible.
4. «Llevar a una esquina» usa el monitor donde está el panel (antes, siempre el principal).
5. El Santuario de Obsidiana y el Filo de la Niebla se reconocen como McM (perfil competitivo automático incluido).
6. El Filo de la Niebla ya no cuenta como mundo abierto para explorar.
7. Con el juego cerrado, el panel trabaja 5 veces menos (2 vueltas por segundo en vez de 10).
8. Si Alfa Wars se cae por un error, no deja un icono fantasma en la bandeja.
9. **La guía que eliges con el juego cerrado o cargando ya no se pierde** al entrar con tu personaje, ni se guarda en «(sin personaje)».

### Rutas (10–11)
10. **Una hoja de receta se pide una vez por cuenta**, no una vez por objetivo.
11. **Las monedas (karma, laureles, reliquias…) se reservan entre ramas y entre objetivos**, como el inventario.

### Instalador (12–14)
12. Si actualizas a otra carpeta, la instalación vieja se borra. Antes se quedaba, y los iconos anclados seguían abriendo la vieja.
13. Elegir una carpeta que ya se llama AlfaWars no crea «AlfaWars\AlfaWars».
14. Al desinstalar también se borra la carpeta temporal que .NET deja al abrir la app.

### Oro y Bazar (15–24)
15. **Lo ligado al usarlo no cuenta como vendible**, ni en el valor de tu cuenta ni en «Qué vender». Sigue contando para tus rutas, y «¿Dónde lo tengo?» lo marca como «(ligado)».
16. El aviso «N objetos ligados o sin precio no cuentan» los cuenta todos (después del cambio anterior salía «1»).
17. **La comisión del 15 % se calcula sobre el total**, como ya hacían los avisos y la reventa.
18. **Sin nadie comprando no hay margen de reventa.** Antes salía «+4 o 25 p por unidad» con la compra a 0.
19. **Si faltan precios (sin conexión), el valor del día no se apunta en tu historial.** Antes bajaba y «ESTA SEMANA» salía en negativo.
20. Revender: si la oferta creció, «vendidos» queda como desconocido. Antes era «0» y un objeto que se vende mucho salía del plan.
21. «Qué vender» incluye lo que nadie pide ahora pero se puede poner a la venta (antes nunca salía).
22. El valor de cada moneda es la mediana de 5 objetos distintos (antes, uno podía contar dos veces).
23. **Pista de la tienda de la Bóveda:** si la mejor oferta no te alcanza, se prueba la siguiente del mismo objeto.
24. **Oro por aclamación con demanda real:** se cuentan como mucho 1 de cada 10 que se piden. Antes contaban 250 unidades de algo que piden 3.

### Eventos (25–33)
25. **Un evento que cruza la medianoche UTC sale una sola vez**, en las listas, el horario, el .ics y los avisos.
26. **«Hecho hoy» solo para lo que empieza antes del próximo reinicio.**
27. **«Death-Branded Shatterer» de Jahai ya no sale hecho** al matar al Destructor de Tyria central.
28. **El cofre de la meta de «The Desolation» se reconoce** (en la API se llama distinto).
29. Calendario .ics: las fechas siempre en calendario gregoriano, aunque Windows esté en otro (tailandés, árabe…).
30. .ics: los saltos de línea dentro de un texto van escapados.
31. .ics: las líneas largas se parten a 75 bytes, como pide el formato, sin cortar una letra con tilde.
32. .ics: el aviso usa los minutos que elegiste (antes siempre 5).
33. **El aviso de favoritos salta a los minutos que elegiste** y dice «en 5 min» (antes podía saltar 36 s antes y decir «en 6 min»).

### Personajes (34–35)
34. **Las joyas de los abalorios exóticos suman sus atributos.** Antes faltaban unos 200 puntos con 6 exóticos.
35. «Mejorar a ascendido» mira también la mano izquierda.

### Logros (36–39)
36. **«Termínalas comprando» se recalcula** si cambia tu cuenta o pasan 10 minutos, y si falló la conexión se reintenta. Antes valía toda la sesión.
37. «Casi completados» aplica los filtros antes de quedarse con los 80 primeros.
38. La cifra «CASI LOS TIENES» cuenta lo mismo que la lista.
39. Las cuentas «12/45» de cada categoría se actualizan al leer la cuenta.

### Eventos, horario (40)
40. El horario de un evento usa los datos nuevos tras la actualización semanal.

## Comprobado con tu cuenta
- 318 huecos ligados al usarse. Los de más valor son la Medialuna mística (~60 o), Alba (~16 o) y varias reliquias exóticas: todos ligados y sin poder venderse.
- «Si vendes ya» pasa de ~725 o a ~577 o.
- **Por eso tu historial tendrá un salto hoy:** los días anteriores contaban lo ligado. No es oro perdido. Lo dicen las novedades.

## Lo que queda
- Si la comisión del Bazar tiene un mínimo de 1 c por parte en cada venta: no se tocó sin confirmarlo.
- Mezclar runas legendarias y superiores del mismo conjunto: no se tocó sin confirmarlo en el juego.
- Logros que no están en ninguna categoría: no se sabe con seguridad si son retirados.
- Monedas que convierten por el mismo objeto (la demanda se cuenta para cada una).
- Coste de fabricar redondeado por unidad; la reventa no cuenta la tasa de publicar.
- «Recógelo en el Bazar» dice lo de después del 15 %, cuando ahí te espera lo de después del 10 %.
- Los pasos de guía sin mapa siguen valiendo en cualquier mapa: no se tocó para no romper las guías incluidas.

## Pruebas
- 545 pruebas, todas pasan. 10 son nuevas:
  - McM en los mapas que faltaban;
  - comisión sobre el total;
  - margen sin compradores;
  - vendidos desconocidos;
  - un solo evento al cruzar la medianoche;
  - el cofre de la Desolación;
  - el .ics (líneas, fechas y aviso);
  - partir líneas sin romper tildes.
- Arnés `tema084` con tu cuenta real: todas las pestañas, y el registro queda sin errores.
- Arnés `ligados088`: qué huecos ligados tiene tu cuenta y cuánto cambia el valor.
