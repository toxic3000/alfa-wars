# Alfa Wars 0.8.7 · Instalar, jugar y calcular sin sorpresas

Foco: las tres partes que aún no se habían revisado a fondo antes de la 1.0. Se hicieron tres auditorías del código:
- instalar, actualizar, desinstalar y primer arranque (20 hallazgos);
- el cálculo de las rutas (14);
- el panel del juego, los atajos y las guías (15).

Cada hallazgo se comprobó en el código antes de tocarlo.
**Estado: 40 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar. Lo que no se hizo está al final.

## Lo más grave que se encontró
- **Desinstalar dejaba el programa en el disco.** El borrado esperaba 2 s fijos, pero el desinstalador seguía abierto hasta pulsar «Cerrar». El .exe y su carpeta se quedaban, ya sin entrada en «Aplicaciones».
- **Cada actualización apagaba «Iniciar con Windows»**, y volvía a poner el acceso del escritorio aunque lo hubieras quitado.
- **Si algo fallaba al arrancar, quedaba un Alfa Wars invisible** que impedía abrir otro hasta cerrarlo desde el Administrador de tareas.
- **Una receta en bucle que da más de lo que gasta cerraba la app de golpe** (desbordamiento de pila) en «Fabricar para ganar».
- **Las rutas pagaban de más:** lo que sobra de una receta que da 5, o de una oferta «10 por 1», se tiraba, y cada rama pagaba su propia tanda.
- **Una guía hecha a mano con un paso vacío** (una coma de más) hacía fallar el panel 10 veces por segundo al llegar a ese paso.

## Mejoras

### Panel del juego y guías (1–12)
1. **Las guías hechas a mano se arreglan al cargar:** pasos vacíos, textos en null, y título o id que faltan (se toman del nombre del archivo).
2. «Llegar» con mayúscula y un radio de 0 ya funcionan (antes el paso no avanzaba nunca).
3. Un paso de «llegar» con un destino mal escrito se anota en el registro, en vez de quedarse sin flecha sin decir por qué.
4. **«Anterior» funciona estando en el sitio:** el paso no se vuelve a dar por hecho hasta que sales de su radio. Antes, a los 100 ms volvía a avanzar, con sonido.
5. **Dos pasos en el mismo sitio dejan leer el segundo:** espera 1,5 s antes de darlo por hecho.
6. Con el juego cerrado, ya no se pregunta por su proceso 10 veces por segundo para siempre: como mucho cada 2 s, y luego se olvida.
7. Si Windows da el número del juego cerrado a otro programa, ya no se confunden: se comprueba la hora de arranque del proceso. Antes el panel podía quedarse en «Cargando el mapa…».
8. **Los atajos vuelven a funcionar al cerrar el juego con el chat abierto.** Antes se quedaban apagados, y Ctrl+Alt+O no recuperaba el panel.
9. **Los atajos que ya usa otro programa** (por ejemplo, los de girar la pantalla de Intel o AMD) se avisan, en vez de no hacer nada.
10. **El panel atravesable se desactiva si no hay forma de quitarlo** (sin Ctrl+Alt+T ni icono en la bandeja). Antes podías quedarte sin poder hacer clic en él.
11. Explorar un mapa: los puntos que dejaste para el final vuelven cuando no queda nada más. Antes salía «¡explorado!» con puntos sin hacer.
12. **La actualización semanal de la enciclopedia se ve en la ventana**, con barra y porcentaje, también en el asistente del primer arranque.

### Rutas y cálculos (13–21)
13. **Ya no se cierra la app con una receta en bucle** en «Fabricar para ganar».
14. «Fabricar para ganar» ya no guarda como definitivo un cálculo cortado por profundidad o por un bucle. Antes se saltaba recetas según el orden en que las miraba. Medido con tu cuenta: las mismas 551 recetas, en el mismo tiempo (35–158 ms).
15. **Lo que sobra de una tanda cubre otras ramas:** dos lingotes donde bastaba uno ya no. El paso dice «N más salen de lo que sobra de otro paso», y no cuenta como avance.
16. **«Barato» compara lo que de verdad pagas por lo que te falta:** una receta que da 10, o una oferta «10 por 1», cuesta la tanda entera aunque necesites 1.
17. **«Comprar» elige el vendedor en oro si cobra menos que el Bazar.** Antes, el Bazar siempre.
18. Al terminar un objetivo, el activo pasa al siguiente aunque sea un logro.
19. Los pasos que juntan varias ramas dicen el pago y las veces del total. Antes salía «×20» con el karma de 10.
20. La comparación de modos (oro con cada modo) cuenta con el inventario que ya usan los objetivos de más prioridad, como la ruta que se enseña.
21. Un objetivo ya conseguido no se queda con materiales de los demás.

### Instalar, actualizar y desinstalar (22–37)
22. **Desinstalar borra el programa de verdad:** se espera a que el desinstalador se cierre. También se borra la copia «.anterior» que quedara.
23. **Actualizar respeta «Iniciar con Windows»**, también en la instalación silenciosa.
24. **Actualizar respeta los accesos directos que quitaste.**
25. **No se puede cerrar el instalador a mitad de copia.** Antes quedaba una instalación a medias.
26. **Una instalación que se quedó a medias** (se cerró o se fue la luz) se recupera: vuelve la versión anterior y se puede volver a instalar en esa carpeta.
27. La carpeta de la instalación se reconoce aunque un antivirus haya quitado el .exe. Antes se tomaba por «ajena» y no dejaba reparar.
28. **Antes de cerrar Alfa Wars para actualizar, se le pide que se cierre ella misma**, y así guarda tus ajustes. Solo si no lo hace en 5 s se cierra a la fuerza.
29. Se comprueban la carpeta y el sitio en disco antes de cerrar Alfa Wars. Antes se cerraba aunque luego no se pudiera instalar.
30. Si Windows o un antivirus no deja crear un acceso directo, se instala igual. Antes se deshacía toda la instalación.
31. Quitar la copia de la versión anterior es lo último y, si falla, no deshace una instalación que salió bien.
32. Si no se puede devolver la versión anterior a su sitio, se dice dónde quedó. Antes decía «quedó tal como estaba».
33. **Desinstalar en orden:** primero el programa, luego la entrada de Windows y tus datos lo último. Si un archivo de tus datos está en uso, lo demás ya está hecho y se dice qué quedó.
34. **«Borrar también mis datos» dice todo lo que borra:** también tus guías hechas a mano, el historial del oro y las copias de seguridad.
35. El Alfa Wars instalado ya no lleva la marca «descargado de internet» del instalador, que podía hacer que Windows avisara al abrirlo.
36. **Si algo falla al arrancar, Alfa Wars lo dice y se cierra**, en vez de quedarse invisible bloqueando abrir otro.
37. «Iniciar con Windows» apuntando a otra carpeta (moviste o reinstalaste) se corrige al abrir Alfa Wars. Solo lo hace la copia instalada.

### Primer arranque (38–40)
38. **Si la descarga de la enciclopedia falla en el asistente, lo dice ahí**, con qué hacer. Antes la barra desaparecía sin más.
39. **Un corte de Wi-Fi ya no hace empezar la descarga de la enciclopedia desde cero:** cada página se reintenta hasta 5 veces.
40. Si la descarga ya estaba en marcha en segundo plano, la barra del asistente avanza. Antes se quedaba en 0 %.

## Comprobado y que ya estaba bien
- **«Puedes desbloquear ya»** con una categoría sin leer: ya no proponía nada de ella.
- **Iconos:** medido con 200 iconos de tu caché, 1,8 ms cada uno la primera vez y 0,2 ms después (unos 7 ms para una lista de 40). No hace falta cargarlos aparte.
- **Unidades del panel** (metros y coordenadas de mapa, ángulo de la flecha): correctas.
- **Rutas:** nada ligado a la cuenta se manda al Bazar, y el avance nunca pasa del 100 %.

## Lo que queda
- Rutas: las monedas (karma, laureles) no se reservan entre ramas ni entre objetivos, igual que el inventario.
- Rutas: una misma hoja de receta se pide una vez por objetivo, en vez de una vez por cuenta.
- La pista de la tienda de la Bóveda no prueba la segunda oferta de un mismo objeto.
- Panel:
  - «Volver a la posición inicial» y «Llevar a una esquina» con varios monitores;
  - que el panel no robe el foco al mostrarse;
  - el reloj del panel más lento cuando está oculto.
- Guías: un progreso elegido con el juego cerrado se guarda con «(sin personaje)».
- Instalador:
  - cambiar de carpeta al actualizar deja la copia vieja;
  - la carpeta temporal de .NET no se borra al desinstalar.

## Pruebas
- 535 pruebas, todas pasan. 8 son nuevas:
  - lo que sobra de una tanda y no cuenta como avance;
  - el bucle de recetas que ya no cuelga;
  - «Anterior» y dos pasos en el mismo sitio;
  - la guía con fallos;
  - «Barato» por cantidades;
  - «Comprar» frente a un vendedor más barato.
- Arnés `tema084` con tu cuenta real: todas las pestañas, y el registro queda sin errores.
- Arnés `fab087`: «Fabricar para ganar» antes y después del cambio, con los mismos precios.
- El instalador no se ejecutó de verdad en este PC (cambiaría tu instalación). Se comprobó que compila, y su lógica se revisó a mano.
