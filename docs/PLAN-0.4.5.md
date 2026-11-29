# Alfa Wars 0.4.5 · Reventa que de verdad se cobra

Foco: los dos sitios que aún usaban el precio de venta más barato del Bazar tal cual:
- la **ficha de cada objeto** (Enciclopedia): reventa y «a la venta, te llevas…»;
- **«Precios que vigilas»**: margen de reventa.

Desde la 0.3.8, Oro y Cuenta cuentan como mucho un 25 % sobre la mejor oferta de compra, porque más arriba casi nadie paga.
**Estado: 3 mejoras, todas hechas.**

## Medido sobre todo el Bazar (28.009 objetos con precio)
| | |
|---|---|
| Con compra y venta | 24.709 |
| Con la venta más barata a más de un 25 % de la mejor compra y reventa «positiva» | **21.897** |
| … cuya reventa salía inflada 10 veces o más | **15.395** |
| … que con el precio realista no dejan beneficio | 1.114 |
| Anuncios de troleo a 10.000 o de objetos que se compran por céntimos | varios |

Por ejemplo, el Saco de cuero:
- se compra a 15 o, pero hay quien lo pide a 1.473 o;
- la ficha decía «Reventa: +1.237 o por unidad»;
- ahora dice **+93 p 75 c** y avisa de que casi nadie paga lo que se pide.

## Mejoras
1. **Reventa realista** (comprar con orden y vender): con el mismo precio que el resto de Alfa Wars. En un mercado sano no cambia nada.
2. **Ficha**: «a la venta, te llevas ~X» con ese precio. Cuando lo que se pide está muy por encima de lo que se paga, lo dice con las dos cifras. Las órdenes de compra y venta siguen saliendo tal cual, para que lo veas tú.
3. **Precios que vigilas**: el margen de reventa es el realista, con la misma advertencia. Los avisos de precio (sube, baja, te pagan más de…) no cambian.

## Pruebas
- 2 pruebas nuevas (274 en total, todas pasan): reventa con precio de troleo y en un mercado sano.
- La ficha del Saco de cuero en la ventana de verdad, con los precios de ahora.
