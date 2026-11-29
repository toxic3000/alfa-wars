# Alfa Wars 0.3.8 · Oro que de verdad se paga

Foco: la pestaña Oro, donde un error cuesta oro de verdad. Se calcularon con tu cuenta y los precios del Bazar de ahora:
- el valor de tu inventario;
- qué vender;
- las recetas que dejan beneficio;
- el valor de tus monedas.

**Estado: 4 mejoras, todas hechas.**

## Lo que se encontró
De las **204** recetas que la pestaña enseñaba como rentables, **187 perdían oro si vendías ya**. El beneficio salía de poner el objeto a la venta al precio más barato del Bazar, en mercados donde ese precio casi dobla la mejor oferta de compra. En 125 de ellas era más de 1,5 veces. Por ejemplo, el Cetro de destructor de violento:
- se compra a 20 o;
- el más barato se pide a 40 o;
- se mostraba con +16 o 61 p de beneficio.

Alguien pide ese precio, pero casi nadie lo paga.

## Mejoras
1. **Precio de venta realista.** En un mercado sano, la venta más barata está entre un 5 y un 15 % por encima de la mejor compra, y se cuenta tal cual. Si está mucho más arriba, se cuenta como mucho un 25 % por encima de la mejor compra. Si nadie vende, se cuenta la mejor compra (antes valía 0).
2. **Fabricar para ganar.** El beneficio usa ese precio. Cada receta dice además:
   - cuánto ganas vendiendo ya, si ganas algo;
   - cuándo se pide mucho más de lo que se paga («se pide 38 o 23 p, pero casi nadie lo paga»).
3. **Qué vender.** Cuando hay mucha distancia entre compra y venta, el consejo dice «ponlo a la venta, pero sin pasarte». La suma «poniéndolo a la venta» usa el precio realista.
4. **Valor de la cuenta.** «A la venta» usa el precio realista.

## Medido con tu cuenta
| | 0.3.7 | 0.3.8 |
|---|---|---|
| Recetas «con beneficio» | 1.884 | **355** |
| Las que se enseñan (sin mercados flojos, ≥ 5 p) | 204 | **83** |
| Mejor beneficio de la lista | 16 o 61 p (de papel) | 4 o 66 p |
| Tu inventario «a la venta» | 923 o | **848 o** |
| Tu inventario «si vendes ya» | 728 o | 728 o (igual) |

En la tabla, las recetas solo las que tus personajes pueden fabricar (lo que la pestaña enseña por defecto).

El valor de las monedas también se revisó contra la wiki: la Mención de clan (rollo de seda bordada), la magnetita (Leivas vende la piedra de invocación por 1 o) y el Reconocimiento astral (monedas místicas en la Cámara del Brujo). Cuadran.

## Pruebas
- 6 pruebas nuevas (216 en total, todas pasan):
  - mercado sano;
  - mucha distancia entre compra y venta;
  - sin vendedores;
  - sin compradores;
  - valor del inventario;
  - beneficio de papel.
- La pestaña Oro (resumen, qué vender y fabricar), en la ventana de verdad con tu cuenta, guardando y restaurando tu progreso y tu historial de oro.
