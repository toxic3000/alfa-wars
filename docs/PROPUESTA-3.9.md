# Alfa Wars 3.9: propuesta de mejoras

**De dónde sale:** de leer el código de la 3.8.0 el 12/12/2026. Nada se ha visto dentro del juego.

- **[Fallo]**: hoy da un resultado equivocado.
- **[Límite]**: funciona como se diseñó, pero se queda corto.
- **[Nuevo]**: no existe todavía.

## A. Que acierte con lo que te propone

1. **El plan de 1 hora casi no sale** [Fallo, comprobado ejecutándolo]. Cada ruta se estira hasta llenar toda la hora, así que nada más cabe. Con 12 puntos de héroe pendientes, la hora entera es «12 puntos de héroe»; con 9, la historia (25 min) deja fuera la ruta (45 min). El plan pide 2 cosas o más y no aparece. El cambio: recortar la ruta al rato que sobra.
   *Dónde:* `QueHago.Ideas` y `QueHago.Plan`.
2. **«¿Qué hago ahora?» no mira tu meta** [Fallo]. Dentro del juego no la tiene en cuenta; en la ventana, el paso de tu meta vale menos que cualquier jefe, y un metaevento que da justo lo que te falta vale igual que otro. El cambio: que suban el metaevento que te sirve y el farmeo del material que te falta, y que diga «para tu meta».
   *Dónde:* `QueHago.Ideas` (descarta las tareas con `Destino.Eventos`) y `Ahora.Ideas` (`soloFlechas` deja las tareas vacías).
3. **No respeta lo que dijiste que juegas** [Fallo]. «¿Qué juegas?» solo pliega tarjetas. Si no marcas mundo abierto, te sigue proponiendo jefes; si marcas fractales o McM, no los propone nunca.
   *Dónde:* `Progreso.Juegas` solo se usa en el asistente.
4. **El viaje no cuenta lo que andas** [Límite]. En el mismo mapa es siempre 1 minuto y en otro, 3 (o tu media), esté el sitio a 50 m del punto de ruta o a 1,5 km. «Mientras esperas» supone 4 m/s, aunque vayas en montura. El cambio: sumar los metros a pie y medir tu velocidad con cada montura.
   *Dónde:* `Ahora.Viaje` y `Espera.MetrosPorMinuto`.
5. **Arreglos pequeños juntos** [Fallo]:
   - el resumen de la partida no guarda de qué cuenta es: si cambias de clave entre medias, resta el oro de dos cuentas (`Partida`);
   - el tiempo de tus misiones incluye lo que tarda la API en enterarse, varios minutos de más (`Cronometro.MisionHecha`);
   - tras un parche del juego se miran los datos de Alfa Wars, pero no el horario de eventos, que puede tardar hasta 7 días (`Panel.TrasElParche`).

## B. Que llegue más lejos

6. **Rutas que aprovechan los puntos de ruta** [Límite]. El orden de los puntos va en línea recta y a pie. Contar los puntos de ruta que ya tienes ahorra vueltas en mapas grandes.
   *Dónde:* `Mapas.Ordenar`.
7. **Lo que de verdad vale una sesión** [Límite]. Las monedas de mapa y lo ligado a la cuenta suman 0 al oro por hora, así que un farmeo de monedas parece peor de lo que es. El cálculo de cuánto vale cada moneda ya existe en Oro. Saldría aparte, como «estimado».
   *Dónde:* `Sesiones.Calcular` y `Analisis.ValorMonedas`.
8. **Más sitios de farmeo** [Límite]. Hay 6 rutas para 16 materiales.
   *Dónde:* `farmeo.json` (se puede publicar sin versión nueva).
9. **Más metaeventos para tu meta** [Límite]. Solo se conocen 3 materiales y los cofres de 4 mapas, todos de Heart of Thorns. Faltan Path of Fire, End of Dragons y lo posterior.
   *Dónde:* `MetasDeMapa`.
10. **Tamaño del cuadro y del menú del juego** [Límite]. El panel grande crece con la interfaz del juego; el cuadro de la flecha y el menú del lobo son de tamaño fijo. En pantallas grandes se ven pequeños.
    *Dónde:* `GuiaJuego` y `MenuJuego`.

## C. Nuevo

11. **Tus propias rutas** [Nuevo]. Grabar partida ya guarda por dónde vas. Con un botón, esa grabación se vuelve una ruta con flechas: tu vuelta de farmeo, un puzle de salto, el camino a un jefe. Arregla también que el farmeo solo te lleve al principio de la vuelta.
12. **Tu semana** [Nuevo]. Hoy solo se guarda la última partida. Guardarlas todas y enseñar horas, oro, metas y lo que mejor te rindió.
13. **Revisión automática de los datos** [Nuevo]. La 3.8 ya puede corregir datos sin versión nueva, pero alguien tiene que generarlos a mano. Que GitHub los compare cada semana con la API y la wiki y avise de lo que cambió.

## Orden recomendado

- **3.9:** 1, 2, 3, 4, 5, 10, 11 y 12.
- **Después:** 6, 7, 8, 9 y 13.

## Lo que no metería

- **Compartir alturas y sitios entre jugadores:** el instalador lleva 1 descarga por versión (3.5 a 3.8). Sin más gente, no hay con quién compartir.
- **Más pestañas.**
