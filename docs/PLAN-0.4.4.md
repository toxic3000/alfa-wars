# Alfa Wars 0.4.4 · La pestaña Cuenta, al día

Foco: la pestaña Cuenta. Tenía dos piezas que se quedaron atrás cuando mejoraron otras partes de Alfa Wars:
- el botón **«Calcular el valor de tus objetos»**, con su propio cálculo;
- el buscador **«¿Dónde lo tengo?»**, que no usaba el buscador de la Enciclopedia (0.3.5).

**Estado: 3 mejoras, todas hechas.**

## Lo que se encontró
- **El botón decía que tus objetos valían 35.156 o.** La pestaña Oro dice 728 o si vendes ya y 848 o a la venta. La diferencia era casi toda el **Saco de cuero**: alguien lo pide en el Bazar a 1.473 o (la mejor compra es de 15 o), y llevas 23 puestos como bolsas. El botón contaba cada saco a 1.473 o: 33.887 o de aire. Fallaban dos cosas:
  - usaba el precio de venta más barato tal cual, sin el tope realista de la 0.3.8 ni la comisión;
  - desde la 0.4.3 cuenta como tuyo lo que llevas puesto, y el botón lo sumaba.
- **«¿Dónde lo tengo?»** solo buscaba un trozo del nombre en español.

Con 100 objetos tuyos al azar:

| Búsqueda | 0.4.3 | 0.4.4 |
|---|---|---|
| Nombre exacto o sin tildes | 100 | 100 |
| Con una errata | 0 | **74** |
| Palabras en otro orden | 2 | **100** |
| En inglés («Glob of Ectoplasm») | 0 | **100** |
| Por número de objeto | 0 | **100** |

## Mejoras
1. **El valor de tus objetos se calcula igual que en la pestaña Oro**: precio que de verdad se paga, con la comisión del Bazar y sin lo que llevas puesto. Ahora dice ~728 o si lo vendes ya y ~848 o a la venta.
2. **«¿Dónde lo tengo?» usa el buscador de la Enciclopedia**, solo entre lo que tienes: erratas, palabras en cualquier orden, nombres en inglés, códigos de chat pegados del juego y números de objeto. Mientras el buscador se prepara (unos segundos al abrir), busca como antes.
3. **Revisado**: los objetos que nadie compra (sin oferta de compra) se cuentan a su precio de venta. En tu inventario son baratos (ópalo, crisocola, coral…), así que no inflan nada.

## Pruebas
- 6 pruebas nuevas (272 en total, todas pasan):
  - un precio de troleo no infla el valor;
  - «¿dónde lo tengo?» en inglés, en otro orden, con errata y por número;
  - solo busca entre lo tuyo.
- La pestaña Cuenta en la ventana de verdad con tu cuenta:
  - «glob of ectoplasm» encuentra tu Pegote de ectoplasma (215 en el almacén);
  - el botón da 728 o / 848 o, como Oro.
