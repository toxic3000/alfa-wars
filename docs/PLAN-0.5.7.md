# Alfa Wars 0.5.7 · Oro I: revender en el Bazar

Foco: la forma más directa de hacer oro con oro. Comprar con orden de compra y revender, con números que de verdad se cobran.
**Estado: 12 mejoras, todas hechas.**

## Lo que se midió
1. **El Bazar entero son 28.009 objetos.** Leerlos todos con la API oficial tarda unos 13 s (140 consultas de 200, 4 a la vez). Después se renuevan cada 5 minutos.
2. **24.708 tienen compra y venta.** Si se cuenta con vender al precio más barato que se pide, 22.590 parecen dejar beneficio. Pero en 21.924 la venta está a más de un 25 % de la compra: ese precio lo pide alguien, y casi nadie lo paga.
3. **Con precios que de verdad se pagan** (como mucho un 25 % sobre la mejor compra) y mercado de verdad (al menos 250 pedidos y 250 ofrecidos, y 1 p o más), quedan **5.150 reventas** de un 3 % o más.
4. **La API oficial no da cuánto se vende**, y sin eso una reventa puede tardar semanas. Las webs que lo dan son de terceros, y no queremos depender de ellas.
5. **Con dos lecturas a 12 minutos**, solo **156 de esas 5.153** bajaron su oferta (vendieron algo en neto); 4.997 no. Sin medirlo, un plan propondría sobre todo objetos parados.
6. **Guardar el Bazar entero en el formato de la 0.5.6 ocupaba 5,9 MB.** Al arrancar, el panel tardaba 949 ms en verse (antes ~550 ms).

## Mejoras
1. **Nueva sección Oro → Revender**: lee el Bazar entero y lista las reventas que más dejan. Para cada una: a cuánto poner la orden de compra (1 c por encima de la mejor), a cuánto venderlo (1 c por debajo, sin pasar del +25 %), lo que ganas por unidad ya sin el 15 %, el rendimiento y cuánto mercado hay.
2. **Plan con tu oro**: eliges qué parte de tu oro usar (50 % por defecto). Se reparte entre las mejores reventas, con como mucho un 20 % en un mismo objeto, y te dice cuánto inviertes y cuánto ganarías.
3. **Alfa Wars mide lo que se vende**: guarda cuántos se ofrecen de cada objeto y, en la siguiente lectura (10 minutos o más después), lo que bajó la oferta es lo que se vendió como mínimo. Solo con la API oficial.
4. **El plan deja fuera lo que no vendió ninguno** desde la lectura anterior, y nunca pide más de lo que se vio venderse.
5. **El orden tiene en cuenta el mercado**: con menos de 1.000 unidades pedidas y ofrecidas, una orden se llena más despacio, y eso pesa. Ya no salen arriba objetos caros con poco mercado.
6. **El plan salta lo que no cabe** en tu presupuesto y sigue con lo más barato, y no propone restos que casi no dejan nada.
7. **Tus reventas de los últimos 90 días**: qué compraste y vendiste, cuánto pagaste, cuánto cobraste ya sin el 15 % y cuánto ganaste o perdiste en total.
8. **Órdenes superadas**: si te superaron una orden de compra, Oro → Tus órdenes te dice si subirla aún deja beneficio al revender.
9. **👁 en cada reventa**: vigila su precio, con el aviso puesto en el precio al que venderlo.
10. **Precios guardados en formato compacto**: el Bazar entero ocupa 943 KB en vez de 5,9 MB. Se sigue leyendo el formato de la 0.5.6.
11. **Los precios guardados se leen en segundo plano** al arrancar, sin frenar la aparición del panel.
12. **Los precios de las rutas se pueden escribir desde varios hilos sin riesgo** (antes un diccionario normal se escribía desde el Bazar y desde la ventana a la vez).

## Pruebas
- 8 pruebas nuevas (325 en total, todas pasan): orden +1 c y venta −1 c sin el 15 %, tope del +25 %, sin horquilla no hay reventa, el plan no se pasa del presupuesto ni del 20 % por objeto, salta lo que no cabe, deja fuera lo flojo y lo que no se vendió, tus reventas cuentan solo las unidades que casan, y los precios compactos se leen igual.
- Con el Bazar real y el oro de la cuenta: plan de 6 órdenes (414 oro invertidos, +25 oro). Con la segunda lectura, 12 minutos después, el plan pasa a 7 objetos que sí se vendieron (p. ej. 180 vendidos de uno, 100 de otro).
- La sección en la ventana de verdad: sin textos rotos.
