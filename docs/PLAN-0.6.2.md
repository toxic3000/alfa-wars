# Alfa Wars 0.6.2 · Rendimiento y memoria

Foco: medir lo que tarda cada pestaña y lo que ocupa la app, y quitar lo que sobra. Sobre todo en Oro, que en las últimas versiones creció mucho.
**Estado: 12 mejoras, todas hechas.**

## Lo que se midió
1. **Guardar los precios del Bazar entero (0.5.7) subió el montón de .NET de 58 a 69 MB.** Leer 29.000 precios retenía 10,5 MB: unos 364 bytes por precio, cuando cada uno ocupa ~50. JsonDocument alquila búferes grandes que se quedan retenidos tras devolverlos.
2. **Tiempo de cada pestaña** (hasta que la ventana queda libre): todas por debajo de 250 ms, salvo en Oro:
   - **Resumen, 3 s.** Calculaba «Cómo ganar oro hoy» antes de enseñar nada.
   - **Tus órdenes, ~1 s cada vez.** Volvía a pedir órdenes e historial aunque acabaras de verlos.
   - **Gemas y monedas, ~0,6 s cada vez.** Tres consultas del cambio de gemas.
   - **Fabricar y Resumen calculaban las recetas dos veces** si se abrían seguidas.
3. **El README prometía 45–60 MB de RAM**, y hace varias versiones que son más.

## Mejoras
1. **Los precios guardados se leen sin JsonDocument** (Utf8JsonReader sobre los bytes): de 10,5 MB a 2,2 MB, y de 97 a 37 ms. Al arrancar, el montón de .NET pasa de 69 a 62 MB y la memoria reservada baja unos 12 MB.
2. **Lectura segura por bytes** (con su copia .bak, como el resto de archivos) para los archivos grandes.
3. **Un archivo de precios con BOM ya no se pierde**: el lector nuevo fallaba con él. Lo encontró una prueba antes de publicar.
4. **Tus órdenes se guardan 1 minuto**: volver a la sección pasa de 985 a 7 ms.
5. **Tu historial del Bazar se guarda 5 minutos**, y lo comparten Tus órdenes y Revender.
6. **Compras y ventas se piden a la vez**: la primera vez, de ~1 s a ~0,5 s.
7. **El cambio de gemas se guarda 1 minuto**: volver a Gemas y monedas pasa de 603 a 18 ms.
8. **El valor de tu cartera se calcula una vez cada 5 minutos** y lo comparten Resumen y Gemas y monedas.
9. **El Resumen de Oro se ve al momento** (45 ms en vez de 3 s), y «Cómo ganar oro hoy» aparece cuando está listo.
10. **Las recetas rentables se calculan una sola vez** aunque las pidan a la vez Fabricar y el Resumen.
11. **Al cambiar de clave o pulsar «Actualizar ahora»** se olvidan las órdenes e historial guardados (otra clave puede ser otra cuenta).
12. **El README dice la RAM medida**: 60–70 MB con una cuenta grande y los precios del Bazar entero guardados.

## Pruebas
- 3 pruebas nuevas (349 en total, todas pasan): lee los bytes con BOM y espacios, una fila incompleta no rompe la lectura, y 30.000 precios se leen en menos de medio segundo.
- Tiempos de las 10 pestañas y las 6 secciones de Oro en la ventana de verdad, dos vueltas, antes y después.
- Arranque del instalador final, dos veces: 60–66 MB de RAM en uso, montón de .NET 62 MB.
