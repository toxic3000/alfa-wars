# Alfa Wars 0.9.10 · El panel del juego, revisado a fondo

Foco: el panel que flota sobre el juego. Es lo que más se mira mientras se juega y lo único que aún no se había revisado a fondo.
- Un agente aparte lo leyó entero buscando fallos que un jugador notaría de verdad. Encontró 11; cada uno se comprobó en el código y todos se arreglaron.
- El modo para retransmitir salió limpio: ningún nombre de cuenta ni de personaje en el panel, la bandeja o los avisos.
- Además se midió una sesión de 10 minutos.

**Estado: 11 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

Va como 0.9.10 (después de la 0.9.9). Se comprobó que el instalador y las novedades la ven más nueva que la 0.9.9: comparan números, no texto.

## Mejoras

### Información que estaba mal (1–5)
1. **Tu perfil normal ya no se pierde por cerrar en PvP o McM.**
   - El perfil de antes de entrar se guardaba solo en memoria. Si cerrabas el juego o Alfa Wars en McM, el perfil competitivo se quedaba como el normal para siempre.
   - Ahora se guarda en disco y se devuelve al volver al mundo abierto, aunque mientras tanto quitaras el perfil automático.
2. **El panel ya no se queda escondido «cargando» con el juego cerrado.**
   - Pasaba si otra herramienta (por ejemplo, otro overlay) mantenía abierto el enlace con el juego y Windows daba su número de proceso a otro programa.
   - Con «ocultar en las pantallas de carga» (que viene activado), el panel no volvía, ni con Ctrl+Alt+O.
   - Ahora solo cuenta como juego un proceso de GW2.
3. **Al cambiar a un personaje sin guía guardada, empieza sin guía.** Antes heredaba la guía y el paso del anterior, y los guardaba como suyos.
4. **Los avisos que llegan con el panel oculto esperan a que se vea:** mapa abierto, combate, pantalla de carga o Ctrl+Alt+O. Antes se gastaban sus 4 segundos sin que nadie los viera. Son los del Bazar, «¡Conseguiste…!» o «¡Mapa explorado!». Se guardan como mucho los 10 últimos.
5. **No suena el aviso de un favorito que ya hiciste hoy.** La lista ya lo ocultaba, pero el aviso sonaba igual.

### Cosas que molestaban (6–9)
6. **Ctrl+Alt+J y Ctrl+Alt+R ya no dicen «✔ Paso completado» ni «Ruta reordenada»** (con su sonido) sin una exploración en marcha.
7. **El panel no se sale de la pantalla:**
   - si crece (un aviso, la oferta de explorar, más eventos) estando abajo, sube lo justo;
   - si cambian las pantallas (resolución, otro monitor, el juego a pantalla completa), vuelve a la vista. Antes solo se comprobaba al abrirlo.
8. **Si abres Alfa Wars con el juego ya abierto, te ofrece explorar el mapa en el que estás.** Antes lo daba por visto antes de tener la lista de mapas y no lo ofrecía nunca.
9. **Con el panel atravesable, el borde de aviso (turquesa) vuelve tras el destello de «paso completado».** Antes se quedaba normal hasta un minuto y no se notaba que los clics pasaban al juego.

### Rótulos y trabajo de más (10–11)
10. **El oro dice «esta sesión», no «hoy»:** cuenta desde que abriste Alfa Wars, no desde el reinicio diario.
11. **Menos trabajo cada 100 ms:**
    - oculto, el panel sigue detectando todo (puntos, pasos, eventos) pero no se pinta;
    - la lista de pendientes solo se rehace si cambia (antes, cada 5 s, y un clic justo en ese momento se perdía);
    - la escala solo se recalcula si cambia.

## Sesión de 10 minutos (con tu cuenta, sin el juego abierto)
Medida con la 0.9.9, antes de estos cambios. Tus archivos se restauran después.

| minuto | RAM | memoria privada | CPU en ese minuto | manejadores |
|---|---|---|---|---|
| 1 | 67 MB | 185 MB | 2,7 s (arranque) | 960 |
| 5 | 86 MB | 191 MB | 0,2 s | 860 |
| 10 | 98 MB | 191 MB | 0 s | 914 |

La RAM sube despacio y la memoria privada y los manejadores no crecen: no es una fuga, es lo que el README ya contaba. La CPU, en reposo, casi nada.

## Lo que queda
- El panel sigue siendo solo de ratón. Todo lo que hace está también en la ventana.
- Algunos casos solo se pueden comprobar con el juego abierto (cambio de personaje, PvP/McM, pantallas de carga, avisos con el panel oculto). Se comprobaron en el código y con pruebas, no jugando.

## Pruebas
- **675 pruebas, todas pasan. 5 son nuevas:**
  - la 0.9.10 es más nueva que la 0.9.9, para el instalador y para las novedades;
  - el perfil de antes del PvP se guarda y se recupera;
  - parar el motor de guías;
  - un número de proceso que ya es de otro programa: «juego cerrado», no «cargando».
- Se ajustó una prueba que daba por hecho que cualquier proceso vivo era el juego. Ahora dice expresamente que, en esa prueba, el proceso de las pruebas hace de juego.
- **Arnés `tema084`:** el panel y todas las pestañas se ven igual que antes.
