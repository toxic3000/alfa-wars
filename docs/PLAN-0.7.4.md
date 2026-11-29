# Alfa Wars 0.7.4 · Tu ruta, más clara

Foco: Mis objetivos con rutas de verdad (Crepúsculo, Aurora y una infusión ya conseguida) sobre la cuenta real.
**Estado: 5 mejoras, todas hechas.**

## Lo que se encontró
1. Los pasos de compra daban solo el total («Compra Mineral de mithril ×5,614 · Bazar: 37 o 5 p»), sin el precio por unidad, que es lo que ves en el Bazar.
2. La pista de la tienda de la Bóveda (21 Monedas místicas por 189 de aclamación, ~46 o menos) solo salía al final de la lista de compras, no en el paso de comprarlas.
3. Con un objetivo ya conseguido, Pasos y Lista de compras quedaban en blanco.
4. Con un filtro sin pasos (p. ej. «Fabricar» en una ruta sin nada que fabricar), también en blanco.

## Mejoras
1. **Precio por unidad en cada paso de compra**: «Bazar: 37 o 5 p (66 c c/u)», también en la nota del panel del juego.
2. **El paso de comprar en el Bazar avisa de la tienda de la Bóveda**: «💡 21 en la tienda de la Bóveda por 189 de aclamación (ahorras ~46 o 41 p)».
3. **Objetivo conseguido: «🏆 ¡Ya lo tienes! No queda nada por hacer. Sube la cantidad si quieres más, o deja de seguirlo.»**
4. Filtro sin pasos: «Nada que comprar en el Bazar para este objetivo», «Nada que fabricar…», etc.
5. Novedades de esta versión en Inicio.

## Lo que queda
- La pista de la Bóveda se calcula para cada objetivo por separado: si sigues dos que piden Monedas místicas, cada uno cuenta con toda tu aclamación (en la prueba, 189 + 450 de los 450 que tienes).

## Pruebas
- 7 pruebas nuevas (428 en total, todas pasan): precio por unidad (con oro y plata, y uno solo sin repetir), objetivo conseguido y filtros vacíos.
- Arnés `obj074` con la cuenta real: tres objetivos con capturas y la pista de la Bóveda en el paso de las Monedas místicas.
