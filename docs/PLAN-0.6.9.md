# Alfa Wars 0.6.9 · Un panel que no gasta de más

Foco: lo que se vio en la 0.6.8. Con el panel abierto, la memoria de la app subía de unos 55 a 90–120 MB en dos o tres minutos, aunque la memoria reservada no crecía. Esta vez se midió qué la hacía subir en lugar de adivinar.
**Estado: 6 mejoras, todas hechas.**

## Cómo se midió
- Arnés `mem069`: abre el panel con la cuenta real (juego cerrado) y cuenta los bytes que asigna .NET cada 15 s. Además llama 50–300 veces a cada función del panel y mide lo que asigna y tarda cada llamada.
- Exe real: memoria cada 15 s durante 3 minutos, y cada 30 s durante 6 minutos.

## Lo que se encontró
1. **El panel asignaba unos 7 MB por minuto estando quieto**, y el 85 % salía de una sola función: la caja de próximos eventos, que se repinta cada 5 s. Cada vez rehacía el horario completo de tres días de todos los eventos del juego (~480 KB) para quedarse con tres.
2. También buscaba avisos de eventos favoritos aunque no tuvieras ninguno, recorriendo todos los eventos.
3. Las tres filas de eventos se rehacían cada 5 s aunque no hubiera cambiado nada.
4. Una búsqueda de 48 horas (la «próxima vez» de un evento) solo miraba ayer, hoy y mañana: lo de pasado mañana que cae dentro de esas 48 horas se perdía.

## Mejoras
1. **El horario de cada día se calcula una vez y se guarda** (los últimos 4 días). Filtrar por grupos ya no lo rehace. Esto sirve para el panel y para la pestaña Eventos.
2. Las búsquedas por horas solo recorren los días que tocan, y ahora llegan hasta el final de la ventana (arregla el punto 4).
3. Sin eventos favoritos, no se buscan avisos de favoritos.
4. Las filas de eventos del panel solo se rehacen cuando cambia lo que dicen (otro evento o otro minuto).
5. El texto del icono de la bandeja solo se escribe si cambia (se miraba cada 5 s).
6. README: la memoria medida en esta versión.

## Resultados
- Caja de eventos del panel: de 479 KB y 1,4 ms por repintado a 11 KB y 0,2 ms.
- **El panel quieto asigna un 82 % menos**: de 26 MB en 3 minutos a unos 4–5 MB. Lo que queda es sobre todo la lectura de la API de cada minuto (~1 MB).
- **Exe real: 70–75 MB a los 3 minutos y unos 80 MB a los 6** (antes, 90–120 MB en 2,5 minutos). La memoria reservada no cambia (~178 MB): lo que baja es la RAM que de verdad ocupa.
- Todavía sube despacio (de 71 a 81 MB entre los minutos 3 y 6). Lo que queda es la lectura de la API de cada minuto; no se tocó en esta versión.

## Pruebas
- 5 pruebas nuevas (386 en total, todas pasan): el horario de un día se reutiliza, filtrar por grupos da solo esos y en orden, «próximos» solo da lo de la ventana y en orden, 48 horas llega a pasado mañana, y grupos que no son del calendario (los de las pruebas) siguen funcionando.
