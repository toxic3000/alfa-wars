# Alfa Wars 0.9.3 · Que no se te pase nada

Foco: que no se te escape lo que caduca (la Bóveda diaria y la semanal), tener a mano lo tuyo (personajes y monedas) y explicar Oro, la pestaña más difícil para quien empieza.

**Estado: 9 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Lo que no se hizo está al final.

## Lo que se vio con tu cuenta
Al probarla, «Tu plan de hoy» avisó de algo real: «Bóveda semanal: te faltan 3 tareas · la semana acaba en 3 h 10 min». Antes no se decía en ningún sitio, salvo entrando en Hoy.

## Mejoras

### Tu plan de hoy (1–3)
1. **La Bóveda semanal sale en el plan cuando a la semana le queda menos de un día**, con las tareas que faltan. El resto de la semana no ocupa sitio.
2. **El premio semanal sin reclamar se recuerda siempre**, igual que el diario.
3. **La Bóveda diaria sube al principio cuando el día se acaba** (quedan menos de 3 horas) y dice cuánto queda: «el día acaba en 2 h 10 min».

### Ctrl+K (4–7)
4. **Tus personajes**, por su nombre o por su profesión en inglés («necromancer»). Al elegir uno se abre su ficha en Personajes.
5. **Tus monedas con lo que tienes**, en la propia lista: «karma» dice «Karma: tienes 1,073,569». Al elegirla se abre Cuenta. No se guardan en «Recientes», porque la cantidad cambia.
6. Lo tuyo sale antes que lo del juego: primero personajes y monedas, después objetos, logros, mapas y eventos.
7. Los objetos que se llaman igual salen una sola vez (antes salían dos «Laureles de campeón»).

### Para quien empieza y para quien juega mucho (8–9)
8. **Cada sección de Oro tiene su explicación**: Resumen, Qué vender, Fabricar, Revender, Órdenes, Precios que vigilas y Gemas. Sale después de entender la general de Oro, y cada una se quita con «Entendido».
9. Al pasar el ratón por una pestaña se ve su atajo (Ctrl+1 … Ctrl+0, Ctrl+, para Ajustes).

## Lo que queda
- En el modo para retransmitir se siguen viendo los nombres de tus personajes.
- La Bóveda especial (de temporada) no sale en el plan.
- La paleta no encuentra recetas por su disciplina («sastre 500»).
- Lo que queda de la 0.9.0: desafíos de héroe por id, favoritos si la wiki renombra, y que el instalador espere a versiones muy viejas.

## Pruebas
- **620 pruebas, todas pasan. 12 son nuevas:**
  - la explicación de Oro y de sus secciones;
  - las monedas no se guardan en recientes;
  - personajes por profesión;
  - la Bóveda diaria con prisa;
  - la semanal (solo con menos de un día, y reclamar siempre);
  - cómo se dice el tiempo («2 h 10 min»).
- **Arnés `plan093` con tu cuenta** (tus archivos se restauran después):
  - el plan con la Bóveda semanal;
  - la paleta con «karma», «laurel», tu personaje y su profesión;
  - elegir el personaje abre Personajes;
  - las explicaciones de Oro: la general, «Entendido» y luego la de Fabricar.

  El registro quedó sin errores. Al compararla con la página, la explicación de Fabricar se corrigió: los ingredientes se cuentan comprados o fabricados, lo que salga más barato.
