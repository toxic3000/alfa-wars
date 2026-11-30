# Alfa Wars 0.9.1 · Fácil para quien empieza, rápida para quien ya juega

Foco: que la 1.0 se entienda sola.
- **Quien empieza** debe saber qué hacer y qué significa cada cosa sin preguntar.
- **Quien ya juega mucho** debe llegar a cualquier sitio sin buscar entre pestañas.

**Estado: 20 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Lo que no se hizo está al final.

## Lo más visible
- **«Tu plan de hoy» en Inicio:** hasta 5 cosas útiles para hacer ahora, cada una con su botón «Ir». Con tu cuenta, por ejemplo:
  - el próximo jefe que no has hecho, si empieza en menos de una hora;
  - lo que te falta de la Bóveda del Brujo diaria;
  - la colección que tienes casi hecha (993 de 1000);
  - la artesanía diaria pendiente.
- **Ctrl+K, «¿Qué quieres hacer?»:** también hay un botón arriba, junto al buscador. Escribes «vender», «jefes», «copia», «backup» o «world boss» y te lleva al sitio. Con «qué es karma» te explica la palabra.
- **Modo para quien empieza:** el asistente pregunta «¿Cuánto juegas?». Si estás empezando, cada pestaña te explica en dos frases para qué sirve, hasta que pulsas «Entendido».

## Mejoras

### Tu plan de hoy (1–7)
1. **Tarjeta «Tu plan de hoy» en Inicio**, con un botón «Ir» que te lleva a donde se hace cada cosa.
2. Avisa del próximo jefe del mundo que aún no hiciste hoy:
   - con su mapa cuando se conoce;
   - va el primero si empieza en 15 minutos o menos;
   - no sale si falta más de una hora.
3. Bóveda del Brujo diaria: cuántas tareas te faltan y cuáles, o que ya puedes reclamar el premio.
4. La colección o el logro que tienes más cerca de terminar (al menos un 80 %).
5. Cuántos materiales de la artesanía diaria te quedan por fabricar.
6. Cuánto oro tienes en cosas que no necesitas (desde 1 de oro), con acceso directo a «Qué vender».
7. Sin cuenta o sin enciclopedia, el plan empieza por ahí. Si no hay nada más, te propone elegir un objetivo. Se actualiza solo cada 20 segundos.

### Ctrl+K: «¿Qué quieres hacer?» (8–14)
8. **Paleta con Ctrl+K o con el botón de arriba.** Se maneja con ↑ ↓, Enter y Esc, o con el ratón.
9. Lleva a cualquier pestaña y a cada sección de Oro.
10. Hace cosas directamente:
    - actualizar la cuenta;
    - cambiar la clave;
    - descargar la enciclopedia;
    - hacer o restaurar una copia;
    - ver las novedades;
    - ver el registro.
11. Tus objetivos aparecen en la paleta: al elegir uno se abre su ruta.
12. Siempre ofrece «Buscar … en la Enciclopedia» con lo que escribiste (salvo con «qué es»).
13. **Glosario de 25 palabras del juego**, escritas para Alfa Wars. Por ejemplo:
    - Bazar, orden de compra y ligado;
    - Forja Mística, ascendido y legendario;
    - Bóveda del Brujo, aclamación astral, karma y laureles;
    - vista, punto de ruta, desafío de héroe y maestría;
    - reinicio diario y semanal, ecto, trébol místico, reciclar…

    Escribe «qué es» y la palabra.
14. Entiende lo que escribes sin tildes ni mayúsculas, y también en inglés: «backup», «world boss», «sell», «flip».

### Para quien empieza (y sin molestar a quien ya juega) (15–19)
15. **El asistente pregunta «¿Cuánto juegas?»**: «Estoy empezando» o «Ya juego bastante».
16. **Una explicación en cada pestaña** (11 textos) para quien empieza. Se quita con «✕ Entendido» y lleva un botón al glosario.
17. Ajustes → Ayuda:
    - activar o quitar las explicaciones;
    - «Volver a enseñar todas las explicaciones»;
    - acceso al glosario.
18. Ajustes → Ayuda enseña todos los atajos de teclado (antes no estaban escritos en ningún sitio).
19. El asistente de bienvenida se puede volver a abrir desde Ctrl+K y cambiar lo que elegiste.

Si ya usabas Alfa Wars antes, no cambia nada. No eliges en el asistente, así que no ves explicaciones. Se comprobó con un `progreso.json` de la 0.9.0.

### Arreglo (20)
20. **Ajustes → Exploración salía con las tres opciones sin marcar** si no habías abierto Guías antes. Ahora se marca la tuya al abrir la ventana.

## Lo que queda
- Algunos jefes salen en el plan sin su mapa, cuando no se conoce su punto de ruta. Pasa con «Problema x3» con tus datos.
- La paleta todavía no busca logros, mapas ni eventos por su nombre. Para eso siguen sus pestañas.
- Las explicaciones son por pestaña, no por sección (por ejemplo, cada parte de Oro). El glosario tiene 25 palabras y se puede ampliar.
- No se midió el arranque en esta versión. El plan solo hace cuentas con lo que ya está cargado: no pide nada a la API.
- Lo que quedaba de la 0.9.0 sigue pendiente: ocultar el nombre de tu cuenta para retransmitir, desafíos de héroe por id, favoritos si la wiki renombra…

## Pruebas
- **599 pruebas, todas pasan. 27 son nuevas:**
  - el plan: orden, máximo 5, jefe cerca o lejos, la Bóveda, el oro, cuándo propone elegir objetivo;
  - la paleta: 10 búsquedas reales, sin tildes, en inglés, todas las palabras, ids únicos;
  - el modo para quien empieza: quien venía de la 0.9.0 no ve nada, «Entendido», Ajustes manda, se guarda.
- Arnés `plan091` con tu cuenta (tus archivos restaurados después):
  - Inicio con el plan;
  - la paleta («vender», «qué es karma», «qué es forja»), y Enter lleva a Oro → Qué vender;
  - el asistente con el paso 3;
  - las explicaciones en Oro y Hoy, y «Entendido»;
  - Ajustes y el tema claro.

  El registro quedó sin errores.
