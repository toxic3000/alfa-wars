# Alfa Wars 0.9.5 · Retransmitir tranquilo, y todo revisado

Foco: antes de la 1.0, revisar todo lo nuevo de la 0.9.1 a la 0.9.4, porque en cuatro versiones entró mucho código de golpe.
- Un agente aparte leyó los cambios sin el contexto de quien los escribió. Encontró 8 fallos, cada uno se comprobó en el código y todos se arreglaron.
- Además se terminó el modo para retransmitir y se aclaró la lista de tu valor día a día.

**Estado: 11 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Lo que no se hizo está al final.

## Mejoras

### Modo para retransmitir (1)
1. **Tus personajes salen como «Personaje 1», «Personaje 2»…** (por su orden en la cuenta) en toda la ventana:
   - la lista y la ficha de Personajes;
   - dónde está cada objeto (ficha, Cuenta, «¿Dónde lo tengo?»);
   - Oro (valor por lugar, qué vender, repartido entre personajes);
   - Guías, la paleta Ctrl+K, la barra de abajo y el panel del juego.

   Solo cambia lo que se enseña: por dentro se sigue usando el nombre de verdad. Con tu cuenta, en Inicio, Cuenta, Personajes, Oro y Qué vender no quedó ningún nombre visible.

### Tu valor día a día (2–3)
2. Cada día de la lista de Oro → Resumen dice cuánto cambió respecto al anterior.
3. **Una raya marca el día en que cambió la forma de contar.** Por ejemplo: «Desde aquí, lo ligado ya no cuenta como vendible: la diferencia con los días de abajo no es oro perdido». Es tu bajada del 28 al 29.

### Arreglos de la revisión (4–11)
4. **Modo para retransmitir:**
   - la pestaña Cuenta seguía enseñando el nombre de tu cuenta;
   - al activarlo, ahora se vuelve a pintar todo al momento, panel del juego incluido. Antes, hasta la siguiente lectura.
5. **Volver a abrir el asistente ya no pisa lo que elegiste en Ajustes.** Antes, cerrarlo devolvía las explicaciones aunque las hubieras quitado. Además, el asistente marca la experiencia que elegiste la otra vez.
6. **Un evento elegido con Ctrl+K se ve aunque tus filtros de Eventos lo escondieran:** solo favoritos, ventana de 1 h, hechos ocultos o categorías ocultas. Antes salía «Nada en curso». Se comprobó con tu cuenta: Tequatl sale con «1 h» y «solo favoritos».
7. **«Esta semana» en Oro → Resumen solo compara días contados igual**, como «desde ayer» en Inicio. Antes podía salir una bajada que no era real, y las dos cifras se contradecían.
8. «Buscar … en la Enciclopedia» desde Ctrl+K funciona aunque ya estuviera escrito lo mismo arriba. Antes no hacía nada.
9. «Tu plan de hoy» solo se rehace cada 20 s si algo cambió. Además, nunca te quita el foco del teclado si estás en uno de sus botones.
10. «Recientes» de Ctrl+K:
    - no enseña personajes en el modo para retransmitir;
    - quita lo que ya no existe (otra cuenta, un objetivo que dejaste de seguir).
11. Si los nombres de los puntos de ruta o la lista de mapas fallan (sin conexión), se vuelven a pedir a los 5 minutos. Antes, hasta reiniciar. Además, la paleta se actualiza sola cuando termina de prepararse el buscador.

## Lo que queda
- El nombre de tu gremio se sigue viendo en el modo para retransmitir (por ejemplo, «Gremio: Lajauria [DOG]» en Personajes).
- Lo que queda de la 0.9.0: desafíos de héroe por id, favoritos si la wiki renombra, y que el instalador espere a versiones muy viejas.

## Pruebas
- **632 pruebas, todas pasan. 6 son nuevas:**
  - cambiar nombres de personajes: número, el más largo primero, solo palabras enteras, tildes y signos, sin personajes;
  - «esta semana» con días contados de otra forma.
- **Arnés `plan095` con tu cuenta** (tus archivos se restauran después):
  - con el modo para retransmitir: Inicio, Cuenta, Personajes, Oro y Qué vender, sin ningún nombre de personaje visible;
  - la raya en tu lista de valor;
  - Tequatl desde Ctrl+K con filtros que lo escondían;
  - el asistente reabierto, que respeta tu elección.
