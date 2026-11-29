# Alfa Wars 0.4.0 · Lo que te falta hoy

Foco: la pestaña Hoy. La API de GW2 solo dice lo que ya hiciste (jefes, cofres, mazmorras, incursiones). La pestaña enseñaba esa lista tal cual: en inglés, con el nombre interno de la API («Charged quartz crystal», «Admiral taidha covington») y sin decir cuánto quedaba. Para saber qué te falta hoy había que saberse la lista de memoria.
**Estado: 4 mejoras, todas hechas.**

## Antes y ahora
| | 0.3.9 | 0.4.0 |
|---|---|---|
| Jefes del mundo | solo los hechos, en inglés | **los 15**, hechos ✔ y pendientes ○, en español |
| Cofres de metaevento | solo los hechos, nombre interno | **los 19**, por mapa, en español |
| Mazmorras | solo las rutas hechas | **las 8 mazmorras y sus 33 rutas** |
| Incursiones | «N encuentros» | **las 6 alas y sus 30 encuentros de la semana** |
| Cifras de arriba | «N hechos hoy» | «N / 15», «N / 19» |
| Panel en el juego | profesión | **profesión y élite** («Guardabosques · Bestialma») |

## Mejoras
1. **Jefes del mundo y cofres de metaevento.**
   - Listas completas, con lo hecho primero en verde.
   - Los nombres de los mapas salen de la API en español.
   - Los jefes usan los mismos nombres que la pestaña Eventos.
2. **Mazmorras e incursiones.** Cada mazmorra con sus rutas (historia y explorables) y cada ala con sus encuentros, marcando los hechos.
   - Los nombres propios (Gorseval, Sabetha, Qadim…) se dejan como en el juego.
   - Los nombres de las alas, que no tienen traducción oficial en la API, también.
3. **Nada se pierde.** Si la API marca como hecho algo que aún no está en la lista (un jefe o un mapa nuevo), aparece igual, con su nombre de la API.
4. **Élite en el panel.** El panel en el juego ya decía tu profesión. Ahora dice también tu especialización de élite, con el nombre en español de la API (36 élites), leída de MumbleLink.

## Pruebas
- 10 pruebas nuevas (231 en total, todas pasan):
  - lo hecho venga como venga;
  - lo no hecho;
  - lo hecho que no está en la lista;
  - listas completas y sin repetir;
  - élite o línea normal en el panel.
- La pestaña Hoy en la ventana de verdad, con tu cuenta leída en vivo.
- El panel con el simulador de MumbleLink (sin GW2 abierto): la élite aparece; ocultarse en combate, con el mapa y en las pantallas de carga, el perfil de McM y la escala siguen igual.
