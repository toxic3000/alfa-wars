# Alfa Wars 0.6.6 · Repaso de todas las pestañas

Foco: de cara a la 1.0, recorrer todas las pestañas de la ventana (no solo Oro) con la cuenta real y también como alguien nuevo, sin API key, que es como llegará la gente con la 1.0. Un arnés abre cada pestaña, baja por ella, hace capturas y señala textos raros o cortados.
**Estado: 18 mejoras, todas hechas.**

## Lo que se encontró
1. En la cartera el oro salía como «831 o 75 p Moneda».
2. Cuenta → Bazar decía «Oro por recoger: 0 c».
3. Una disciplina sin subir salía como «Joyero 0».
4. La Enciclopedia decía «Nv 0» (lista) y «NIVEL 0» (ficha) en los objetos sin nivel: legendarios de colección, contenedores, consumibles…
5. Mis objetivos sin nada seguido: medio panel vacío y los botones ▲▼ activos sin nada que mover.
6. Logros: la cifra «Casi los tienes: 53» y la lista «Casi completados · 80 logros» parecían contradecirse (la lista enseña los 80 con más avance; 53 están al 75 % o más).
7. Eventos: «quedan 1 h 21 min» no cabía y tocaba la raya de color, y «quedan menos de 1 min» ocupaba tres líneas.
8. Eventos: «Invasions», «World bosses», «Day and night»… salían en inglés (son grupos, no mapas, y la API no los traduce).
9. Guías: «121 mapas · progreso de (sin personaje)».
10. Ajustes: la última línea de atajos se cortaba («… F5 o Ctrl +»).
11. **Sin API key**: Oro → Resumen solo decía «conecta tu API key» y Gemas no se abría, aunque Revender, Fabricar, Precios que vigilas y el cambio de gemas no la necesitan. Hoy quedaba casi vacío. Ningún aviso tenía un botón para conectar la clave.

## Mejoras
1. La cartera enseña el oro sin la palabra «Moneda».
2. «Oro por recoger: nada» cuando no hay nada.
3. Disciplinas sin subir: «Joyero (sin subir)».
4. Lista de la Enciclopedia sin «Nv 0».
5. Ficha sin «NIVEL 0».
6. Mis objetivos sin objetivos: el panel derecho explica qué verás y por dónde empezar (distinto con y sin API key).
7. Los botones de prioridad ▲▼ solo se activan con dos objetivos o más.
8. Logros: «Casi completados · 80 logros (53 al 75 % o más)», y la cifra dice dónde están.
9. Eventos: la columna de la hora es más ancha y «quedan 1 h 21 min» ya no pisa la raya.
10. Eventos: 12 grupos en español (Invasiones, Jefes del mundo, Jefes del mundo difíciles, Anomalía de líneas ley, Incursiones fractales, Convergencias, Día y noche de Tyria, Cantha y Castora, Torneos PvP, La torre del brujo), en la lista y en la línea de tiempo.
11. Guías: sin personaje dice «el progreso se guarda por personaje: abre el juego».
12. Ajustes: los atajos se leen enteros.
13. **Los avisos de «conecta tu API key» llevan el botón «🔑 Conectar mi API key»** (Oro, Hoy, Cuenta, Personajes, Gemas), con lo que verás al conectarla.
14. **Oro sin API key: «Esto funciona sin clave»** con botones a Revender, Fabricar para ganar, Precios que vigilas y Gemas.
15. **Gemas y monedas funciona sin API key** (cambio oro ↔ gemas, aviso de gemas y precio día a día); solo la parte de tu cartera pide la clave.
16. Fabricar sin API key: en vez de una casilla que no hacía nada («recetas que tus personajes aún no pueden hacer»), dice que salen todas porque no se sabe qué disciplinas tienes.
17. Hoy sin API key: la lista de los 15 jefes del mundo y los 19 cofres de metaevento del día.
18. Eventos: «quedan < 1 min» en vez de «quedan menos de 1 min» partido en tres líneas.

## Lo que no se cambió
- Los nombres de las incursiones («Forsaken Thicket»…), «Wild Island» y algunos festivales siguen en inglés: no hay una traducción oficial segura a mano y prefiero el nombre original a uno inventado.
- Los textos de logros que vienen así de la API en español (p. ej. «Elimina a / kryptis») no se tocan.

## Pruebas
- 8 pruebas nuevas (365 en total, todas pasan): sin «Nv 0», los grupos de eventos en español y la tabla de nombres sin claves duplicadas.
- Arnés `repaso066`: todas las pestañas con la cuenta real, con capturas y búsqueda de textos raros y cortados (0 textos raros; los cortes que quedan son nombres largos en la línea de tiempo de Eventos y en listas estrechas, que se leen enteros al pasar el ratón).
- Arnés `nuevo066`: la app con una carpeta de datos nueva y sin API key, pestaña por pestaña y todas las secciones de Oro.
