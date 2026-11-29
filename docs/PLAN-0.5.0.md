# Alfa Wars 0.5.0 · Tu colección

Foco: lo que tu cuenta tiene desbloqueado. La API de GW2 lo da con el permiso «unlocks» (aspectos, minis, tintes, monturas, alas, remates…) y Alfa Wars no lo enseñaba en ninguna parte. Además, con lo que ya sabe de tu inventario, puede decirte qué objetos que guardas **desbloquean algo nuevo** si los usas.
**Estado: 3 mejoras, todas hechas.**

## Tu cuenta hoy
| Categoría | Tienes |
|---|---|
| Aspectos | 802 de 10.689 |
| Minis | 40 de 994 |
| Tintes | 235 de 643 |
| Monturas | **9 de 9 ✔** |
| Aspectos de montura | 34 de 489 |
| Alas de planeador | 11 de 148 |
| Remates | 7 de 70 |
| Novedades | 11 de 281 |
| Atuendos | 17 de 136 |
| Títulos | 23 de 499 |
| Carteros | 4 de 16 |
| Esquifes | 3 de 21 |
| Gestos | 3 de 14 |
| Decoraciones de la heredad | 32 de 1.219 |
| Armería legendaria | 0 de 206 |

**Puedes desbloquear ya 8 aspectos** con armas y espaldas que guardas en el banco y en un personaje: el Mandoble de dragón de cascada, la Pistola de serpiente flamígera, cinco corsés espinales… Basta con equiparlas un momento.

## Mejoras
1. **«Tu colección» en la pestaña Cuenta**: cada categoría con lo que tienes, lo que hay en el juego y una barra. Las completas, en verde. Los totales son los de la API (incluyen algunos que ya no se pueden conseguir), y así lo dice.
2. **Lo que puedes desbloquear ya** con objetos que tienes, y dónde están:
   - armas, armaduras y espaldas con un aspecto que no está en tu armario;
   - minis y tintes que aún no tienes;
   - hojas de receta que aún no has usado.

   Lo que llevas puesto no se sugiere, porque ya desbloqueó su aspecto o lleva otro encima. Las bolsas tampoco, porque no van al armario.
3. **Solo se pide al abrir la pestaña Cuenta** y se recuerda 10 minutos: son unas 30 consultas pequeñas en paralelo (unos 0,6 s), no cada minuto. Los detalles de tus objetos se guardan en el PC, como los de la pestaña Personajes.

Sin el permiso «unlocks», la tarjeta lo dice y no supone nada.

## Pruebas
- 5 pruebas nuevas (299 en total, todas pasan):
  - lo que desbloquea algo nuevo (aspecto, mini, tinte, receta);
  - lo ya desbloqueado no sale;
  - sin permiso no se supone nada;
  - lo puesto y las bolsas no se sugieren;
  - categorías completas.
- La pestaña Cuenta en la ventana de verdad con tu cuenta: las 15 categorías y los 8 aspectos (en la primera prueba salían también objetos puestos y bolsas: corregido).
