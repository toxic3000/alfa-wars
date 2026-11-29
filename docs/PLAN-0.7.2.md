# Alfa Wars 0.7.2 · Oro, más fácil de leer

Foco: las listas de Oro con la cuenta real. Fabricar para ganar, Revender y Qué vender metían todo en una sola línea larguísima (coste, beneficio, consejos y avisos mezclados), y los avisos importantes (aprende antes la receta, poco movimiento, nadie paga ese precio) se perdían en medio.
**Estado: 7 mejoras, todas hechas.**

## Lo que se encontró
1. Una fila de Fabricar podía tener 8–9 datos seguidos separados por «·», que ocupaban dos o tres renglones sin orden.
2. En Revender, «✔ ya tienes una orden de compra» y «⚠ no se vendió ninguno» iban en medio de los números.
3. En Qué vender, el consejo y dónde está el objeto iban pegados.
4. «📦 1 vendidos».
5. La Motivación selecta de fisura enumeraba las nueve disciplinas («Peletero / Forjador de armaduras / Cocinero / … 400»).

## Mejoras
1. **Las filas de Oro van por partes**: lo esencial, los consejos debajo y los avisos aparte, en ámbar.
2. **Fabricar**: «Armero 400 · cuesta 1 o → te llevas 1 o 50 p (+50 %) · haz como mucho 20 de una vez»; debajo, vender ya, órdenes de compra e intermedios que fabricar; en ámbar, hoja que aprender, receta por descubrir, precio inflado y poco movimiento.
3. **Revender**: qué orden poner y a cuánto venderlo (con lo que inviertes); debajo, el mercado y lo vendido; en ámbar, tu orden ya puesta, «no se vendió ninguno» y el precio que casi nadie paga.
4. **Qué vender**: el consejo con su precio, y debajo «📍 dónde lo tienes».
5. «📦 1 vendido» en singular.
6. Recetas de más de tres disciplinas: «cualquier disciplina (9) 400».
7. Novedades de esta versión en Inicio.

## Pruebas
- 5 pruebas nuevas (416 en total, todas pasan): primera línea de Fabricar, avisos de Fabricar aparte, Revender en dos líneas con tu orden como aviso, «1 vendido» y «ninguno», y disciplinas largas.
- La prueba de novedades cumplió su función: falló hasta que se escribieron las de la 0.7.2.
- Arnés de Oro con la cuenta real: Qué vender, Fabricar y Revender con capturas.
