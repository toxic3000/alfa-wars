# Alfa Wars 0.5.3 · Termínalas con oro

Foco: aprovechar que, desde la 0.5.2, las colecciones de aspectos tienen ruta. ¿Cuáles puedes terminar **solo con oro**, comprando y fabricando sin ir a ningún sitio, y cuánto cuesta cada una? Cada colección terminada da puntos de logro y su premio.
**Estado: 3 mejoras, todas hechas.**

## Con tu cuenta y los precios de ahora
De las 698 colecciones que no has terminado (sin contar las históricas):
- **38 se terminan solo con oro**, y suman 362 puntos de logro;
- la más barata cuesta ~29 p («La punta de la lanza»);
- les siguen «Coleccionista de armas de ojo de águila» (~1 o 25 p), «Forjadas en el cielo» (~2 o 10 p), «Saryx» (~2 o 34 p), «Luna llena» (~2 o 70 p)…

## Mejoras
1. **«💰 Termínalas con oro»** en la pestaña Logros (en «Para ti»): las colecciones que se acaban solo comprando y fabricando, de la más barata a la más cara, con lo que cuesta cada una. Se calculan la primera vez que las abres: unos segundos, porque pide los precios que falten. Al elegir una se ve su ficha, y desde ahí se puede seguir como objetivo, con la ruta y la lista de compras.
2. **Qué cuenta como «solo con oro»**: todo lo que falta se compra en el Bazar a un precio de ahora, a un vendedor por oro, sale de abrir una caja que también se compra, o se fabrica o forja con eso, con el nivel de artesanía que tienes. No cuentan las monedas (karma, laurel…), los pasos que hay que hacer en el juego, lo que nadie vende ni lo que no tiene fuente.

   Al medirlo apareció un fallo: casi 300 pasos de colección (los «Rango» del prestigio de la heredad) se daban por comprables en el Bazar aunque nadie los vende. Salían colecciones «a 0 c». Ahora no cuentan como comprables.
3. **Novedades y carteros** en «¿Qué me falta que pueda comprar barato?» (pestaña Cuenta). La API dice qué objeto da cada uno; en tu cuenta se venden 34 novedades (desde 24 c) y 2 carteros. Las alas de planeador y los atuendos no se venden en el Bazar.

## Pruebas
- 3 pruebas nuevas (308 en total, todas pasan):
  - solo salen las que se terminan con oro (ni la que nadie vende, ni la de karma, ni la ya hecha);
  - un objeto sin precio no es comprable;
  - qué objeto da cada novedad o cartero.
- «Termínalas con oro» en la ventana de verdad, con tu cuenta y los precios de ahora.
