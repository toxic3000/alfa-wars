# Alfa Wars 0.8.5 · Más ligera y más fiable

Foco: terminar lo que dejaron pendiente las auditorías de la 0.8.4, empezando por lo que más se notaba. Antes de tocar nada se midió con tu cuenta real y 3 objetivos.
**Estado: 41 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar.

## Lo que se midió (antes → después)
| Qué | Antes | Después |
|---|---|---|
| Aviso con la ficha de un legendario abierta (varias veces por minuto) | 385–518 ms | 14–56 ms |
| Abrir Oro → Qué vender | 461 ms, 6.805 elementos | ~100 ms, 2.084 elementos |
| Aviso en Inicio / Mis objetivos | 10–108 ms | igual (ya iba bien) |

Con otros programas usando mucho el procesador, las cifras suben en las dos versiones por igual. Se comprobó que, cuando nada cambia, la ficha ya no se rehace.

## Mejoras

### Rendimiento (1–14)
1. **La ficha de un objeto solo se rehace si cambió algo de lo que enseña**: tu cuenta, la enciclopedia, sus vendedores o los precios. Antes se rehacía en cada aviso.
2. Al actualizarse la ficha ya no se borran los datos del mercado (órdenes, reventa).
3. **El árbol «Cómo se consigue» está virtualizado**: solo se dibuja lo que se ve, no los cientos o miles de pasos de un legendario.
4. **«Qué vender» enseña 40 filas y un botón «Ver más»**, en vez de 150 de golpe.
5. **Los avisos que llegan en segundo plano se juntan en uno**: precios, vendedores de la wiki y la cuenta. Antes, cada uno repintaba la ventana.
6. La pestaña Cuenta se rehace solo si llega otra lectura de la cuenta. Antes volvía a pedir tu colección en cada aviso.
7. Las sugerencias de legendarios (unas 100 rutas) se calculan una vez, hasta que cambie tu cuenta o tus objetivos. Antes, en cada visita a «Mis objetivos».
8. El mejor nivel de cada disciplina se calcula una vez por lectura. «Fabricar para ganar» lo pregunta unas 12.000 veces.
9. Los objetos que la API no tiene (retirados) se recuerdan: ya no se vuelven a pedir en cada visita.
10. La tabla de nombres e iconos solo se guarda en disco si llegó algo nuevo.
11. **Los iconos de las listas salen de la copia del PC y a tamaño reducido.** Antes cada fila los descargaba y decodificaba enteros. Sin conexión, ahora también hay iconos.
12. Explorar un mapa: el panel ya no crea miles de textos por segundo para saber qué falta.
13. Los nombres en inglés para la wiki se leen fuera del hilo de la ventana.
14. Cada archivo tiene su propio cerrojo al guardarse: tus ajustes ya no esperan a que se escriban los precios del Bazar (~1 MB).

### La API y tus datos (15–29)
15. **Reintentos automáticos**: si la API dice «demasiadas consultas» (429) o está un momento caída (502, 503, 504), se reintenta hasta 2 veces. Se espera lo que pida la API, como mucho 5 s.
16. **Tus órdenes e historial del Bazar ya no se cortan** cuando falla una página: solo se toma por final pasarse de la última.
17. «Órdenes activas: 200» dice «200 o más» cuando puede haber más.
18. **Lo diario de la lectura anterior no se da por hecho tras el reinicio**: los jefes de ayer ya no salen como hechos hoy.
19. Pasado el reinicio, lo de «hoy» se vacía aunque la API no responda.
20. **Si renovar los permisos de la clave falla un momento, se usan los de antes.** Antes ese fallo tiraba la lectura entera.
21. Una lectura completada con la anterior se guarda: sin conexión ya no salen datos de hace semanas.
22. Si renovar tus personajes viene fallando, se dice («se enseñan los de la última vez»). Antes salían como si fueran de ahora.
23. «N partes sin leer» ahora dice «N datos sin leer (se usan los de antes)», con una ayuda.
24. **Los avisos de ventas y órdenes llenadas ya no se pierden.** Se cuenta desde la última operación vista y con la misma hora que da la API; antes se usaba la hora del PC.
25. El precio de la ficha sin conexión dice «No se pudo consultar», no «No se vende en el Bazar».
26. «Sin conexión» en el Bazar se decide con todos los lotes de precios, no con el último que acaba.
27. **La lectura de la cuenta ya no se bloquea** esperando a la wiki o al Bazar: F5 y la lectura de cada minuto siguen.
28. Los nombres de los eventos sin conexión usan los guardados aunque sean viejos, y se reintenta.
29. **Vendedores y cajas nuevas se añaden con una copia nueva del diccionario.** Las rutas que se calculan en otros hilos ya no leen un diccionario a medio escribir.

### Estabilidad (30–32)
30. «Mis objetivos» ya no se queda en «Consultando el Bazar…» si falla la red: lo dice.
31. Si cambias de objetivo mientras se consultan los precios, ya no se escriben los costes del anterior.
32. **Seguir algo que ya tienes no da un falso «¡Conseguiste…!»** con sonido.

### Una interfaz que se entiende (33–41)
33. **Todo lo que se pulsa funciona también con el teclado** (Tab, luego Intro o Espacio): sugerencias, «¿dónde lo tengo?», tarjetas de personajes, equipo, «Premio de…», pasos y requisitos de logros, iconos de Oro y filas de eventos. Se ve el foco.
34. **Explorar al entrar en un mapa: tres opciones claras** («No hacer nada», «Preguntarme», «Empezar sin preguntar»). Antes eran dos casillas que se contradecían.
35. «Comparar con otro personaje» dice qué hacer y, con un solo personaje, que no hay con quién.
36. Plurales bien en Personajes y Oro («1 legendaria», «1 libre», «1 objeto ligado»).
37. «N pasos sin saber de dónde salen (mira la wiki)» en vez de «sin fuente conocida».
38. **«Cómo conseguirlo»** en lugar de «Ruta», «Modo» y «modo» para lo mismo.
39. «Quitar los hechos» pregunta cuántos va a quitar, y avisa si no hay ninguno.
40. «📍 Grabar» pasa a ser «📍 Copiar posición» y explica que es para crear guías.
41. «nivel 80» y «niveles 1–15» en todas partes (antes «Nv 80» y «nv. 1–15»).

## Lo que queda
- Guardar los ajustes en segundo plano y no al cambiar de pestaña.
- Cargar los iconos fuera del hilo de la ventana (ya salen de la caché, pero se leen en el mismo hilo).
- Que el panel diga el porcentaje de la actualización semanal de la enciclopedia.
- Un tema claro.

## Pruebas
- 513 pruebas, todas pasan. 12 son nuevas (`PruebasRapido085`):
  - qué errores se reintentan y cuánto se espera;
  - la copia de vendedores no toca el diccionario que alguien lee;
  - el mejor nivel de disciplina y su recálculo;
  - los avisos sin ventana;
  - lo de ayer no se da por hecho tras el reinicio.
- Arneses con tu cuenta real:
  - `mide085` mide los avisos, la ficha y «Qué vender»;
  - `tema084` recorre todas las pestañas y el registro queda sin errores.
