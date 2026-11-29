# Alfa Wars 0.7.0 · Más ligera cuando no juegas

Foco: lo que Alfa Wars hace mientras no juegas, y contarle a quien actualiza qué ha cambiado.
**Estado: 6 mejoras, todas hechas, y una corrección de lo que dije en la 0.6.9.**

## Lo que se encontró
1. Tras la 0.6.9, lo que el panel aún asigna cada minuto es casi todo la lectura de tu cuenta: 21 consultas a la API (unos 0,9–1,3 MB de memoria y 1–2 s), **también con el juego cerrado**, cuando tu cuenta casi no puede cambiar.
2. Quien actualiza no tiene forma de saber qué ha cambiado sin ir a GitHub.
3. **Corrección de la 0.6.9.** Dije que la app se quedaba en 70–80 MB. Eso era a los 3–6 minutos. En una medición limpia de 10 minutos sigue subiendo despacio hasta unos 95 MB. La memoria reservada no crece (unos 180 MB), así que no es una fuga: es memoria que la app ya tenía y vuelve a usar. Una medición de la 0.6.9 llegó a 165–180 MB mientras en el mismo PC se compilaba y se ejecutaban otras pruebas; en la medición limpia no se repitió.

## Mejoras
1. **Con el juego cerrado y la ventana oculta, la cuenta se lee cada 5 minutos** en vez de cada minuto: de unas 1.260 consultas por hora a unas 250. Si juegas o tienes la ventana abierta, sigue siendo cada minuto.
2. **Al abrir el juego (o volver de una pantalla de carga) se lee al momento** si la última lectura tiene más de un minuto.
3. **Novedades en Inicio tras actualizar**: lo nuevo de las versiones que no viste (como mucho 3), una sola vez, con «Entendido».
4. Quien instala por primera vez no ve novedades: empieza ya en esta versión.
5. Ajustes → «✨ Ver las novedades» las vuelve a enseñar.
6. README: la memoria real (unos 50 MB al arrancar, unos 95 MB a los 10 minutos) y por qué no es una fuga.

## Pruebas
- 12 pruebas nuevas (398 en total, todas pasan): qué novedades salen (las no vistas, de la más nueva a la más vieja, como mucho 3, ninguna si ya las viste, solo la actual si vienes de una versión sin novedades, nunca una futura), **la versión de la app tiene que tener sus novedades escritas** (si se publica una sin ellas, la prueba falla) y cuándo toca leer la API (6 casos).
- Arnés `lect070`: el panel 7 minutos con el juego cerrado leyó la cuenta 2 veces (al arrancar y a los 5 min); antes habrían sido 7 u 8.
- Arnés `nov070`: Inicio con la tarjeta de novedades (0.7.0, 0.6.9 y 0.6.8) y sin ella tras «Entendido».
- Exe real, 10 minutos sin nada más en marcha: 49 MB al principio, 70 a los 3 min, 96 a los 10; memoria reservada estable en 176–182 MB; sin errores en el registro.

## Lo que no se pudo comprobar
- Que la lectura «al abrir el juego» se dispare con Guild Wars 2 de verdad: aquí no se abrió el juego. Lo que sí está comprobado es la regla (pruebas) y el reloj de 5 minutos (arnés).
