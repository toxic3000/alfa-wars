# Alfa Wars 0.9.4 · La Bóveda entera, y tu oro día a día

Foco:
- terminar con la Bóveda del Brujo (faltaba la especial, la de temporada);
- que lo urgente se vea también dentro del juego;
- decir cuánto cambia tu oro de un día a otro, sin cifras que engañen.

**Estado: 6 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Es una versión más corta: ver «Lo que queda».

## Dos cosas que hay que saber
- **Ahora mismo no hay Bóveda especial.** Con tu clave, la API devuelve 0 tareas especiales: no hay temporada activa. Está hecha y probada, pero no la verás hasta que empiece una.
- **El cambio de valor «desde ayer» empieza a contar hoy.** Al probarlo con tu historial salía «−148 o desde ayer», pero no era oro perdido. El valor de ayer (1,557 o) se calculó antes de la 0.8.8, cuando lo ligado contaba como vendible. Por eso ahora cada día guarda con qué forma de contar se calculó y solo se compara con días contados igual. Hoy no sale nada y a partir de mañana sale bien.

## Mejoras

### Bóveda del Brujo (1–3)
1. **Se leen las tareas especiales de la temporada** (`account/wizardsvault/special`). Si la API falla, se usan las de la última lectura, como con la diaria y la semanal.
2. **Tarjeta «Bóveda del Brujo · Especial de la temporada» en Hoy:**
   - las tareas que te faltan, las más avanzadas primero (hasta 12);
   - cuánta aclamación te queda por ganar;
   - cuántas tienes hechas sin reclamar.
3. **«Tu plan de hoy» la incluye al final**, porque no caduca cada semana: «Bóveda especial: te quedan N tareas · X de aclamación».

### Dentro del juego (4–5)
4. **El panel del juego avisa cuando a la Bóveda semanal le queda menos de un día.** Con tu cuenta: «semanal 3/6 (acaba en 3 h 2 min)».
5. **Modo para retransmitir:** el panel del juego y la barra de abajo de la ventana ya no enseñan el nombre del personaje con el que juegas. El panel es lo que sale en directo.

### Tu oro (6)
6. **Inicio dice cuánto cambió el valor de tu cuenta**: «+12 o desde ayer», o «en 3 días» si no abriste Alfa Wars. Solo compara días contados de la misma forma (ver arriba).

## Lo que queda
- La gráfica «Tu valor día a día» de Oro sigue mezclando los días de antes y de después de la 0.8.8. La bajada del 28 al 29 sale ahí también.
- En el modo para retransmitir se siguen viendo los nombres de los personajes dentro de la ventana (Personajes, Cuenta), aunque ya no en el panel.
- La paleta no encuentra recetas por disciplina.
- Lo que queda de la 0.9.0: desafíos de héroe por id, favoritos si la wiki renombra, y que el instalador espere a versiones muy viejas.

## Pruebas
- **626 pruebas, todas pasan. 6 son nuevas:**
  - la especial en el plan, y que no sale sin temporada;
  - el cambio de valor desde ayer o desde el último día;
  - que no compara días contados de otra forma (tu caso de −148 o);
  - el texto del cambio;
  - la semanal en el panel.
- **Arnés `plan094` con tu cuenta** (tus archivos se restauran después): el plan, las cifras de Inicio, el panel del juego y Hoy.
- Lectura de la API con tu clave para comprobar la especial: 0 tareas, sin errores.
- No se pudo ver el panel con el juego abierto: el nombre del personaje oculto se comprobó en el código, no en pantalla.
