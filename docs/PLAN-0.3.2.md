# Alfa Wars 0.3.2 · El panel lee mejor el juego

Esta vez no hay una cifra redonda: solo mejoras que cambian algo de verdad. El foco es el punto más débil hasta ahora, que el panel nunca se había probado con el juego encendido.
Para eso Alfa Wars tiene ahora un **juego simulado**: escribe el bloque MumbleLink igual que Guild Wars 2 y con él se ha probado el panel de punta a punta. Así salieron cuatro fallos reales, ya corregidos.
**Estado: 30 mejoras, todas hechas.** Sigue faltando la prueba con el juego de verdad.

## Fallos corregidos
1. **Los atajos Ctrl+Alt podían robarte caracteres.** En muchos teclados AltGr es lo mismo que Ctrl+Alt. Por ejemplo, en el teclado de España AltGr+E es «€», y Ctrl+Alt+E (Eventos) se lo quitaba a todos los programas, chat del juego incluido. Ahora cada atajo se comprueba con tu distribución de teclado y no se registra si choca; al arrancar te dice cuál quedó desactivado. Con tu teclado (latinoamericano) no choca ninguno.
2. **Con el tamaño del panel por encima del 100 % el contenido se apretaba.** Por ejemplo, al 120 % el contenido se maquetaba en 300 px en lugar de 360. Ahora la ventana crece con la escala.
3. **El panel ponía «World bosses» como mapa** mientras no estaban cargados los nombres en español. Ahora pone el mapa o nada.
4. **Los botones Anterior / Siguiente / Grabar seguían a la vista** con la guía oculta (por ejemplo, con el perfil «Raid / jefes»). Ahora se ocultan con ella.
5. La identificación ante la wiki decía «0.2.4» en los vendedores: ahora las tres conexiones usan la versión real de la app.

## Lo que el juego cuenta y antes no se usaba
6. El lector se revisó campo a campo contra la disposición oficial de MumbleLink (Mumble + contexto de GW2)
7. «¿El juego tiene el foco?» lo dice el propio juego: ocultarse con el juego en segundo plano es más fiable
8. Número de proceso del juego: funciona aunque el ejecutable tenga otro nombre (por ejemplo, con un lanzador)
9. Modo competitivo (PvP y McM) leído del juego
10. «Escribiendo en el chat»: mientras escribes, los atajos se sueltan y nunca te roban una tecla
11. Tamaño de la interfaz del juego (pequeña, normal, grande, más grande)
12. El panel sigue ese tamaño solo (90 %, 100 %, 110 %, 120 %), con opción para apagarlo
13. Especialización de élite y si eres comandante quedan leídas para próximas versiones

## Pantallas de carga
14. Se distingue «juego cerrado» de «cargando el mapa»: el juego deja de escribir pero su proceso sigue vivo
15. El panel se oculta en las pantallas de carga (opción, activada por defecto)
16. Mientras carga dice «Cargando el mapa…» en vez de «Esperando a Guild Wars 2…»
17. Durante la carga se guarda el último estado leído

## Perfil automático
18. Perfil automático al entrar en PvP o McM (por ejemplo, «Raid / jefes»)
19. Al volver al mundo abierto recupera exactamente lo que tenías
20. Se elige en el menú del panel → Perfiles → «Perfil automático en PvP y McM»

## Rendimiento del lector
21. Una sola lectura del bloque por vuelta, en vez de una por campo
22. La identidad del personaje (JSON) solo se interpreta cuando cambia, no 10 veces por segundo
23. El lector acepta otro nombre de enlace (el argumento `-mumble` del juego), listo para multicuenta

## Pruebas
24. Juego simulado para las pruebas automáticas: escribe el bloque como GW2, con su propio nombre para no chocar con el juego real
25. 24 pruebas nuevas: posición, mapa, personaje, cada bit de la interfaz, montura, proceso, tamaño de interfaz, carga frente a juego cerrado, cambio de personaje, identidad rota, modo competitivo, atajos y el mapa de los eventos (124 en total, todas pasan)
26. Prueba completa del panel con el juego simulado y tu cuenta real:
    - flecha y distancia (40 m), mapa en español, montura;
    - en combate se oculta solo si lo pides;
    - mapa abierto;
    - pantalla de carga;
    - vuelta del juego;
    - McM con perfil automático y vuelta al mundo abierto;
    - interfaz más grande;
    - llegada al destino, que avanza la guía.
27. Comprobado qué atajos chocan con tu teclado real: ninguno

## Publicado
28. Versión 0.3.2, README y este plan
29. Instalador con el asistente de siempre y release en GitHub
30. Ninguna clave de la API en el repositorio, tus ajustes restaurados y ningún proceso abierto

## Lo que sigue pendiente (de verdad)
- Probar con Guild Wars 2 abierto. El simulador escribe el bloque igual que el juego, pero no sustituye al juego. Si lo pruebas y algo no cuadra, el registro (Ajustes → Diagnóstico) ayuda a encontrarlo.
- Usar la especialización de élite en el panel (hace falta su nombre desde la API).
