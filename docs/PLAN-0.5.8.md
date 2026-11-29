# Alfa Wars 0.5.8 · Oro II: fabricar con beneficio

Foco: «Fabricar para ganar» calculaba como si todo se comprara hecho y al instante. Así se pierde la mitad de las recetas que dejan beneficio.
**Estado: 10 mejoras, todas hechas.**

## Lo que se midió (precios reales, recetas que tus personajes pueden hacer)
1. **Antes: 135 recetas con beneficio** y mercado sano (301 contando las que aún no puedes hacer).
2. **Muchas solo salen a cuenta fabricando los intermedios**: lingotes, tablones, inscripciones, forros… El cálculo los compraba hechos.
3. **Nunca se miraba comprar los ingredientes con órdenes de compra**, que es como se fabrica para vender.
4. **No se avisaba si tu cuenta no conoce la receta**: la lista proponía recetas que antes hay que aprender con una hoja (a veces cara) o descubrir.
5. **Los detalles se cortaban con «…»** en todas las listas de Oro, y se perdían avisos.
6. **La lista no se recalculaba** con los precios nuevos mientras la app seguía abierta.

## Mejoras
1. **Coste con intermedios**: cada ingrediente se compra o se fabrica, lo que salga más barato, hasta 3 niveles (mineral → lingote → pieza → objeto). Las recetas que dan varios reparten el coste. **Ahora: 204 recetas con beneficio** y mercado sano (438 contando las que aún no puedes hacer).
2. **Qué fabricar tú**: cada receta dice qué intermedios conviene hacer («fabrica tú: Lingote de oricalco, Taco blindado…»). En 104 de las 204.
3. **Beneficio comprando con órdenes**: se dice cuando comprar los ingredientes con órdenes de compra (1 c sobre la mejor) deja al menos un 10 % más. Pasa en 200 de las 204.
4. **🔒 Hoja de receta**: si tu cuenta no conoce la receta, se dice con qué hoja se aprende y lo que cuesta en el Bazar (60 recetas).
5. **🔍 Por descubrir**: o que se descubre poniendo sus ingredientes en la estación (67 recetas).
6. **«Solo recetas que ya conoces»**: casilla para ocultar las que antes hay que aprender.
7. **Un intermedio solo cuenta como fabricable si ya conoces su receta** o no hace falta hoja: no se cuenta con fabricar algo que no puedes.
8. **Cuántas hacer de una vez**: como mucho 1 de cada 20 que se piden en el Bazar, para no hundir el precio.
9. **Los detalles de todas las listas de Oro saltan de línea** en vez de cortarse con «…».
10. **La lista se recalcula** cuando los precios tienen más de 5 minutos.

## Pruebas
- 6 pruebas nuevas (331 en total, todas pasan): el lingote se fabrica si sale más barato y se compra si no, con órdenes cuesta 1 c sobre la mejor compra, una receta que no puedes hacer no cuenta, las recetas que dan varios reparten el coste, un ciclo de recetas no se queda colgado.
- Con los precios reales y la cuenta: de 135 a 204 recetas (cálculo en 0,1–0,3 s).
- Las secciones de Oro en la ventana de verdad: sin textos rotos y los avisos se leen enteros.
