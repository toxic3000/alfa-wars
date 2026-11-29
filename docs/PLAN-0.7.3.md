# Alfa Wars 0.7.3 · La ficha y los plurales

Foco: la ficha de la Enciclopedia, revisada con la cuenta real en cinco objetos (Pegote de ectoplasma, Lingote de oricalco, Crepúsculo, una infusión y Aurora), y los textos que dicen «1 pasos».
**Estado: 6 mejoras, todas hechas.**

## Lo que se encontró
1. **«· 1 pasos»** en los pasos de colección de la ruta de Aurora. Al buscar el patrón en el código salieron 37 sitios que escribían «N palabras» sin mirar si N es 1: pasos, órdenes, personajes, ventas, compras, veces, ofertas, piezas, mapas…
2. «1 paso pendientes» (el adjetivo tampoco cambiaba) y, en el panel, «quedan 1 pasos».
3. La ficha decía «Reventa (comprar con orden y vender): −1 p 62 c por unidad»: hay que pensar para entender que no compensa.
4. «A la venta, ~15 p 52 c» no decía a qué precio ponerlo.
5. Vendedores: «Candy Corn Vendor (Weekly) (1 × Calavera balbuciente por 5)»: no se entendía qué da qué.

## Mejoras
1. **Singular y plural en toda la app** (37 sitios): «1 paso», «1 orden de compra», «1 personaje», «1 vez»…
2. «1 paso pendiente», y en el panel «queda 1 paso».
3. **Ficha: «Reventa: no compensa (perderías 1 p 62 c por unidad tras el 15 %)»** cuando es negativa.
4. Ficha: «a la venta, ~15 p 51 c poniéndolo a 18 p 25 c» (el mismo precio que Qué vender).
5. **Vendedores: «Candy Corn Vendor (Weekly): 5 por 1 × Calavera balbuciente».**
6. Novedades de esta versión en Inicio.

## Pruebas
- 5 pruebas nuevas (421 en total, todas pasan): singular y plural (0, 1, 2 y miles; «vez/veces», «orden/órdenes»).
- Arnés `ficha073` con la cuenta real: cinco fichas con capturas; ya no sale «1 pasos».
- Arnés de todas las pestañas tras el cambio de plurales: sin textos raros (el único aviso es la propia novedad, que cita el fallo antiguo).
