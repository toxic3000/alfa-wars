# Alfa Wars 0.4.2 · Atributos como en el juego

Foco: la pestaña Personajes. Los atributos que enseñaba no se parecían a los del panel de héroe del juego. Solo sumaba los prefijos y las infusiones del equipo: un necromante con «Potencia 1.215» tiene en el juego más de 2.300, porque faltaban los 1.000 de base de nivel 80 y las runas. Tampoco calculaba nada a partir de los atributos (crítico, salud, armadura…).
**Estado: 4 mejoras, todas hechas.**

## Medido con tus 8 personajes
| Personaje | Potencia antes | Potencia ahora | Lo que faltaba |
|---|---|---|---|
| Tosiic (necromante) | 1.215 | **2.390** | base 1.000 + runas del ogro 175 |
| Ladytoxik (hipnotizador) | 1.138 | **2.313** | base 1.000 + runas del hipnotizador 175 |
| Nordtoxic (retornado) | 1.104 | **2.164** | base 1.000 + runas del retornado 60 (a todas las estadísticas) |

- 7 de los 8 personajes llevan runas. Todas se leen desde la API.
- Las bonificaciones que no son un atributo fijo (duración de furia o de quemaduras, velocidad de movimiento) no se suman.

## Mejoras
1. **Atributos totales**: base de nivel 80 (1.000 de potencia, precisión, dureza y vitalidad), más el equipo (prefijos e infusiones), más las runas. Al pasar el ratón por un atributo se ve de dónde sale cada parte. Por debajo de nivel 80 no se suma la base, porque cambia con cada nivel, y así se dice.
2. **Runas**: cada runa da sus bonificaciones según cuántas iguales lleves (hasta 6), leídas del texto en español de la API:
   - «+25 de potencia»;
   - «+8 a todas las estadísticas» (los 9 atributos, comprobado en la wiki);
   - «+5 % de duración de bendición».
3. **Lo que el juego calcula** a partir de los atributos (nivel 80):
   - probabilidad de crítico: 5 % + (precisión − 1.000) / 21;
   - daño crítico: 150 % + ferocidad / 15;
   - salud: base de la profesión + vitalidad × 10;
   - armadura: defensa de las piezas + dureza;
   - duración de condiciones y de ventajas, con el % de las runas.
4. **Comparar con otro personaje** usa los totales.

No incluye rasgos, ventajas ni comida: la API no da sus efectos como números, y así lo dice la tarjeta. No se pudo comparar con el juego abierto.

## Pruebas
- 17 pruebas nuevas (259 en total, todas pasan):
  - bonificaciones de runas, «todas las estadísticas» y porcentajes;
  - lo que no se suma;
  - totales con y sin base;
  - crítico, salud y armadura;
  - salud por profesión.
- Tus 8 personajes leídos en vivo, y la pestaña Personajes en la ventana de verdad.
