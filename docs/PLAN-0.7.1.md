# Alfa Wars 0.7.1 · Qué vender, con precios

Foco: Oro → Qué vender, revisado con la cuenta real (231 objetos que sobran, ~498 o si se vende todo ya), y los nombres que quedaban en inglés en Hoy.
**Estado: 8 mejoras, todas hechas.**

## Lo que se encontró
1. Qué vender decía «ponerlo a la venta te da bastante más» o «véndelo ya a la mejor oferta», **pero no a cuánto**: había que ir al Bazar a averiguarlo objeto por objeto.
2. El total «poniéndolo a la venta» usaba un precio distinto del que conviene poner (no restaba 1 c a la venta más barata).
3. La lista solo se podía ver por lugar; lo que más oro da (p. ej. una Medialuna mística de ~59 o en el banco) quedaba entre cientos de filas.
4. Hoy → Incursiones salía en inglés («Forsaken Thicket», «Hall of Chains»…): la wiki oficial sí tiene sus nombres en español.
5. El oro se escribía «10 p 0 c» o «5 o 0 p» cuando la unidad de abajo era 0.
6. Una prueba de la 0.6.9 fallaba a veces por otras pruebas que corrían a la vez (no un fallo de la app).

## Mejoras
1. **Cada objeto dice a cuánto ponerlo a la venta** (1 c por debajo de la venta más barata, sin pasar de un 25 % sobre la mejor oferta): «ponlo a la venta a 57 p 99 c c/u: ~63 p 50 c más que venderlo ya».
2. **O cuánto te pagan ya por unidad**: «véndelo ya: te pagan 73 p 50 c c/u».
3. Con precios inflados: «ponlo a la venta a X c/u (piden Y, pero casi nadie lo paga)»; con poca demanda, también con el precio.
4. El total «poniéndolo a la venta» usa esos mismos precios.
5. **Ordenar por lugar o por valor.**
6. **Incursiones con su nombre oficial en español** (de la wiki oficial): Espesura Abandonada, Bastión del Penitente, Sala de las Cadenas, Táctica del Forjador de Mitos, La Llave de Ahdashim, Monte Balrior. «Wild Island» no tiene página en español y se queda así.
7. **El oro se escribe sin la unidad que vale 0** en toda la app: «10 p», «5 o».
8. Novedades de esta versión en Inicio.

## Pruebas
- 13 pruebas nuevas (411 en total, todas pasan, tres veces seguidas): a cuánto ponerlo (1 c por debajo, tope del 25 %, nunca por debajo de la oferta, sin vendedores), los textos de cada caso con sus precios, lo reservado para objetivos delante, los nombres de incursiones, y «10 p» / «5 o».
- La prueba de la caché de días ya no depende de que nada más corra a la vez.
- Arnés de Oro con la cuenta real: Qué vender por lugar y por valor, con capturas.
