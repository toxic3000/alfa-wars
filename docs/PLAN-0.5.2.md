# Alfa Wars 0.5.2 · Colecciones de aspectos

Foco: las colecciones que piden **desbloquear aspectos o minis**, como «Coleccionista de armas tengu» o «Armas de llamas regias». En la API hay 3.907 pasos de colección que piden un aspecto y 325 que piden una mini, en 336 colecciones. Alfa Wars solo entendía los pasos que piden un objeto, así que estos salían todos como «Mira este paso en la colección», sin decir qué aspecto ni cómo conseguirlo.
**Estado: 3 mejoras, todas hechas.**

## Medido en las 336 colecciones, con tu cuenta
De 4.206 pasos de aspecto o mini (146 ya hechos):

| | 0.5.1 | 0.5.2 |
|---|---|---|
| Dicen qué objeto conseguir | 0 | **2.376** |
| … con su fuente (Bazar 645, receta 507, vendedor 268, Forja 153, colección 92, nota 1) | 0 | **1.666** |
| Solo dicen qué aspecto o mini desbloquear | 0 | 1.668 |
| No dicen nada («Mira este paso») | 4.060 | **16** |

Por ejemplo, «Coleccionista de armas tengu» eran 16 pasos de «Mira este paso». Ahora es una ruta de 78 pasos (las piezas en el Bazar, fabricar cada arma…) por unos 135 o.

## Mejoras
1. **Qué paso de cada colección pide un aspecto o una mini**, y **qué objetos dan cada aspecto o mini, también los ligados a la cuenta**: se añadieron a la tabla de la 0.5.1 (`tools/extraer_desbloqueos.py`): 5.237 aspectos y 524 minis con objetos ligados, y los nombres en español de 4.169 aspectos y minis.
2. **La ruta de la colección consigue el objeto que da cada aspecto o mini**:
   - el que ya tienes, si tienes alguno; ese paso queda pendiente con «equípalo un momento» o «úsalo», porque tenerlo no basta;
   - si no, el más barato del Bazar;
   - si no se vende, uno ligado, con su propia fuente (receta, vendedor, Forja…).
3. **Si no se sabe qué objeto lo da**, el paso dice al menos qué desbloquear: «Desbloquea el aspecto «Espada de la tormenta»».

La tabla pasa de 147 a 516 KB y sigue leyéndose solo al usarla.

## Pruebas
- 4 pruebas nuevas (305 en total, todas pasan):
  - pasos de aspecto y de mini con objeto y fuente (el más barato, el ligado);
  - si ya tienes el objeto falta equiparlo;
  - un paso hecho sigue hecho;
  - sin objeto conocido, el nombre del aspecto.
- Las 336 colecciones con tu cuenta, y «Coleccionista de armas tengu» como objetivo en la ventana de verdad.
