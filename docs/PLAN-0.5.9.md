# Alfa Wars 0.5.9 · Oro III: tus monedas en oro

Foco: la cartera. Muchas monedas se acumulan sin uso y se pueden convertir en oro comprando algo a un vendedor y vendiéndolo en el Bazar.
**Estado: 10 mejoras, todas hechas.**

## Lo que se midió (cartera real: 50 monedas)
1. **Solo 6 monedas tenían valor en oro.** La app conocía los vendedores de los objetos de tus rutas y nada más: no sabía qué se compra con la mayoría de monedas.
2. **El karma no se miraba** (los precios de la wiki no casaban con el juego cuando se ignoraba la cantidad por compra).
3. **Solo se contaban ofertas pagadas con una moneda**: las que piden moneda + algo de oro (muy habituales) no entraban.
4. **El total no tenía en cuenta el mercado**: con 1.000.000 de karma y un objeto del que se piden 500, no se pueden vender 150.
5. **Se proponía un objeto que no te alcanza** aunque hubiera otro que sí.

## Mejoras
1. **Las tiendas de cada moneda vienen con la app**: 4.915 ofertas de 49 monedas, sacadas de la wiki con `tools/extraer_monedas.py`. No hace falta la wiki para usarlas.
2. **De 6 a 13 monedas con valor** en la cartera real, karma incluido (con la cantidad por compra bien contada).
3. **Ofertas de moneda + oro**: el oro que cobra el vendedor se descuenta.
4. **Lo que da varios objetos por compra** se cuenta entero (p. ej. «da 5»).
5. **Hasta 3 formas de convertir cada moneda**, de más a menos oro.
6. **La mejor que puedes pagar**: si no te llega para la mejor, se propone la siguiente (la magnetita pasa de «te faltan 336» a ≈ 16 oro).
7. **Cuánto admite el Bazar**: como mucho 1 de cada 10 que se piden, para no hundir el precio. El total de la cartera se calcula así.
8. **Tres cifras**: tu cartera en oro, lo mismo sin tocar las monedas que piden tus objetivos, y cuántas monedas no tienen valor en oro (y por qué).
9. **Monedas de poco valor por cada 1.000** («56 p por cada 1.000 Reliquias fractales» en vez de «≈ 0 c»).
10. **Aviso honesto**: algunas tiendas solo abren en festivales o piden haber hecho algo antes.

## Pruebas
- 7 pruebas nuevas (338 en total, todas pasan): lee las tiendas incluidas, descuenta el oro del vendedor y el 15 %, cuenta lo que da varios, descarta mercados flojos y lo que hace perder oro, no vende más de 1 de cada 10 que se piden, propone la mejor que puedes pagar, y las tiendas vienen con la app.
- Con la cartera real: 13 monedas con valor (antes 6).
- La sección en la ventana de verdad: sin textos rotos.
