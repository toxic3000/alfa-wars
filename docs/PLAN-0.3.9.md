# Alfa Wars 0.3.9 · Logros que cuadran

Foco: la pestaña Logros. Se comparó con tu cuenta lo que enseñaba con lo que da la API de GW2, logro a logro: niveles, repeticiones, topes de puntos y los puntos de los antiguos diarios y mensuales.
**Estado: 4 mejoras, todas hechas.**

## Medido con tu cuenta
| | 0.3.8 | 0.3.9 |
|---|---|---|
| Puntos de logro | ≈ 3.957 | **4.592** |
| «Casi los tienes» (75 % o más) | 62 | **53** |
| En la lista «Casi completados» (80) | 11 que no se pueden hacer o el juego no cuenta | **0** |
| Logros completados | 681 / 6.795 | 681 / **6.063** |
| Colecciones en curso | 156 | 155 |

## Mejoras
1. **Puntos de logro como los cuenta el juego.** Faltaban dos partes:
   - **Repetibles**: lo que dan las veces que se repitieron, hasta su tope. Son 285 puntos en tu cuenta.
   - **Diarios y mensuales antiguos**: puntos que la API da aparte. Son 350 en tu cuenta.

   La cifra ya no es aproximada («≈») y dice de dónde sale cada parte. Los topes de los repetibles se piden una sola vez, porque no cambian, así que no hace falta volver a descargar la enciclopedia. Si un tope no se conoce, esas repeticiones no se suman: mejor quedarse corto que inventar puntos.
2. **«Casi completados» sin imposibles.** Fuera los «Logros históricos» (retirados y de eventos que ya no vuelven, como el explorador novato de las Colinas del Caminante) y los que el propio juego deja fuera de su lista de casi completados (como el Coleccionista de basura). Sobraban 11 de 80.
3. **«Casi los tienes»** cuenta lo mismo: 53 en vez de 62.
4. **Totales honestos.** Los históricos que no hiciste ya no cuentan en «logros completados» ni en colecciones, porque no se pueden hacer: 6.063 en vez de 6.795. Los que sí hiciste siguen contando.

## Pruebas
- 5 pruebas nuevas (221 en total, todas pasan):
  - niveles;
  - repeticiones con tope;
  - tope desconocido;
  - total con diarios y mensuales;
  - históricos y logros ignorados.
- Con tu cuenta, leída en vivo:
  - la tabla de arriba;
  - la pestaña Logros en la ventana de verdad (guardando y restaurando tu cuenta y tu progreso).
