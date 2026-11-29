# Alfa Wars 0.5.1 · Lo que te falta, barato

Foco: completar la colección de la 0.5.0 con la pregunta de todo coleccionista: **¿qué me falta que pueda comprar barato?** Muchos aspectos, minis y tintes se compran en el Bazar por unos cobres. La API dice qué aspecto, mini o tinte da cada objeto, pero no al revés. Por eso se recorrieron los 74.000 objetos de la API una vez y se guardó cuáles dan cada uno y se pueden vender en el Bazar (`tools/extraer_desbloqueos.py`):
- 2.481 aspectos;
- 439 minis;
- 615 tintes.

**Estado: 2 mejoras, todas hechas.**

## Con tu cuenta y los precios de ahora
| | Te faltan y se venden | Por menos de 1 o | Los 10 más baratos | Los 50 más baratos |
|---|---|---|---|---|
| Aspectos | **1.648** | 699 | 8 p 6 c | 92 p 53 c |
| Minis | **414** | 45 | 3 p 57 c | 20 o 82 p |
| Tintes | **401** | 229 | 2 p 56 c | 16 p 47 c |

Por ejemplo:
- la Miniatura de Jo-Jo-Trón y la Minibola de nieve enfadada, por 2 c cada una;
- el Tinte chicle de uva, por 25 c.

## Mejoras
1. **«¿Qué me falta que pueda comprar barato?»** en «Tu colección» (pestaña Cuenta). Para cada aspecto, mini y tinte que te falta, el objeto más barato del Bazar que lo da, ordenado de más barato a más caro. Se ve:
   - cuántos hay en el Bazar;
   - los 10 más baratos y lo que cuestan juntos;
   - lo que cuestan los 50 más baratos.

   Son miles de precios, así que se consulta solo al pulsar el botón (unos segundos, con el avance a la vista).
2. **La tabla viene incluida** (147 KB) y solo se lee al usarla, para no ocupar memoria mientras juegas.

## Corregido antes de publicar
La primera versión de la tabla descartaba los objetos marcados «NoSell», y salían solo 14 minis y 0 tintes. «NoSell» significa que no se puede vender al mercader, no que no se pueda vender en el Bazar. Tras quitar ese filtro hay 439 minis y 615 tintes.

## Pruebas
- 2 pruebas nuevas (301 en total, todas pasan): elegir el objeto más barato de lo que te falta (sin lo que ya tienes ni lo que no tiene precio) y leer la tabla.
- Con tu cuenta y los precios de ahora:
  - las cifras de arriba;
  - el botón pulsado en la ventana de verdad.
