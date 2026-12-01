# Alfa Wars 0.9.16 · Revisión de lo último: 22 arreglos de la 0.9.11 a la 0.9.15

Foco: revisar lo que yo mismo cambié en las últimas cinco versiones, antes de añadir nada más.
- Fueron 722 líneas en 36 archivos.
- En ese tramo ya había metido dos fallos que hubo que arreglar después, así que tocaba buscar más.

Dos agentes aparte revisaron todos esos cambios: uno la ventana y el panel; otro los datos, la API y las rutas. Cada hallazgo se comprobó en el código antes de arreglarlo.

**Estado: 22 arreglos reales, todos hechos.** Casi todos son fallos o efectos secundarios que metí yo de la 0.9.11 a la 0.9.15. Lo digo tal cual.

**Una corrección a notas anteriores:**
- La 0.9.14 decía que, si te faltaban varios materiales de «1 al día», la ruta te proponía comprarlos «si se vende».
- La 0.9.15 decía que los objetivos lo avisaban.
- Los cinco están ligados a la cuenta (comprobado con la API), así que esa parte nunca se aplicaba, y la pista «o cómpralo en el Bazar» era falsa. Ya no sale.

## Arreglos

### Ventana y panel (1–10)
1. **Abrir Alfa Wars otra vez (o Ctrl+Alt+A) mientras arranca ya no esconde la ventana.** Desde la 0.9.15 el arranque la alternaba en vez de mostrarla, y justo quien pensaba «no se abrió» la veía desaparecer.
2. **Cerrar la ventana ya no la deja en memoria.** El aviso de «no se pueden guardar tus ajustes» (0.9.14) la retenía: cada abrir y cerrar ocupaba más.
3. **La ficha de un objeto no pierde «Lo que te falta…» ni la búsqueda de vendedores** si llega una lectura de la cuenta mientras se abre (0.9.13).
4. **Ctrl+Alt+O (0.9.15):**
   - sin el icono junto al reloj, el aviso sale en el panel; antes no salía nada;
   - «Panel oculto» sale solo la primera vez, no en cada pulsación;
   - la explicación incluye el combate.
5. **Una guía nueva ya no se queda parada en su primer paso** si antes pulsaste «Anterior» en otra (0.9.13).
6. **F5 no espera un minuto para luego decir «✔ actualizada»** si la relectura no llega a hacerse. Si sigue en marcha, lo dice.
7. **Una guía tuya llamada como un archivo de datos (p. ej. eventos.json) vuelve a cargarse** (0.9.13).
8. **Exploración:**
   - elegir otro mapa mientras se descarga uno ya no dice «¿sin conexión?»;
   - parar la exploración durante una descarga ya no la vuelve a empezar.
9. **Sin el permiso «wallet», tus objetivos no dicen «tienes 0 c (faltan…)».**
10. **Al salir de Alfa Wars ya no puede saltar el aviso «sigue abierto».**

### Datos, rutas y oro (11–22)
11. **Colecciones de N de M: lo que ya tienes y solo falta registrar va primero.** Desde la 0.9.15 iba al final y la ruta pedía comprar otros pasos. Además «Termínalas comprando» volvía a incluir esas colecciones.
12. **Los pasos de colección que marcaste a mano siguen marcados.** La 0.9.15 los volvía a poner pendientes con «úsalo o equípalo».
13. **No más «¡Conseguiste…!» falso tras cambiar de clave** si la primera lectura de la cuenta llegaba a medias. La comprobación se hace solo con una lectura completa (0.9.12).
14. **«Ponlo a la venta» compara las mismas unidades.** Desde la 0.9.11, con 1.000 objetos y 120 pedidos, siempre decía «~82.800 c más que venderlo ya».
15. **El descuento por los ingredientes que ya tienes funciona también en lo hondo de un legendario** y ya no estropea los costes guardados de esa ruta (0.9.14).
16. **Historial de oro con dos cuentas.** Cada día recuerda de qué cuenta es: pasar de A a B y volver a A ya no borra «desde ayer» y «esta semana» de las dos. La 0.9.15 los marcaba para siempre.
17. **Lo de «1 al día» ya no dice «o cómpralo en el Bazar»:** está ligado a la cuenta.
18. **Las runas e infusiones engarzadas ya no cumplen el paso «consigue N» de una guía,** ni salen en «qué desbloquear» como guardadas (0.9.13).
19. **Si ya completaste una colección, la ruta tampoco te la pide a través de su cofre de premio.** El arreglo de la 0.9.14 se quedaba a medias.
20. **La búsqueda de vendedores en la wiki ya no puede ir dos veces a la vez** (0.9.13).
21. **Quitar los mapas vacíos al guardar se hace de forma segura.** Antes, a la vez que el panel, podía fallar el guardado (0.9.14).
22. **Los avisos de precio vuelven a saltar tras un corte de conexión.** Antes se quedaban callados hasta que se leía otro precio (0.9.11).

## Lo que queda
- **El reparto por lugar del valor de tu cuenta** («Banco», «Almacén»…) puede sumar algo más que el total cuando tienes muchos de algo que casi nadie pide. El total está bien.
- **Los días del historial de antes de la 0.9.16 no dicen de qué cuenta son,** así que se toman como de la cuenta que tengas al actualizar.
- **Lo que la 0.9.15 ya marcó** (si cambiaste de cuenta con ella) **no se puede recuperar.**
- Nada de esto se probó jugando.

## Pruebas
- **703 pruebas, todas pasan. 4 son nuevas:**
  - «Anterior» no para la guía siguiente;
  - «ponlo a la venta» con las mismas unidades;
  - una guía tuya con nombre de archivo de datos se carga;
  - lo engarzado no cumple una guía.
