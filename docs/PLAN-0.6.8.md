# Alfa Wars 0.6.8 · El panel del juego y la bandeja

Foco: lo que tienes delante mientras juegas, el panel, y el icono de la bandeja de Windows. Un arnés abre el panel con la cuenta real y con una carpeta vacía sin API key y lo fotografía.
**Estado: 12 mejoras, todas hechas.**

## Lo que se encontró
1. Sin guía activa, el panel enseñaba una brújula vacía, una barra de progreso vacía y tres botones (Anterior, Siguiente, Grabar) que no hacían nada.
2. «Sesión 0 h 00 min» nada más arrancar.
3. «API: sin clave (☰ → Ajustes)» había que leerlo y buscarlo; no se podía pulsar.
4. **La ✕ del panel cerraba Alfa Wars de golpe**, fácil de pulsar sin querer mientras juegas.
5. Doble clic en el icono de la bandeja con la ventana ya delante la ocultaba (usaba el «abrir o cerrar» de Ctrl + Alt + A).
6. El menú de la bandeja no tenía Oro, y su texto al pasar el ratón era solo «Alfa Wars».
7. «Grabar» estaba activo con el juego cerrado (sin posición que grabar).
8. **El README prometía 60–70 MB de RAM**, pero con el panel funcionando la app sube a 85–120 MB al cabo de unos minutos (la memoria reservada no crece: son páginas que vuelve a usar). La 0.6.7 da lo mismo, así que no viene de esta versión.

## Mejoras
1. Sin guía: fuera la brújula vacía.
2. Sin guía: fuera los botones Anterior, Siguiente y Grabar.
3. Sin guía: fuera la barra de progreso vacía (el panel queda más corto).
4. **«Sin guía activa · Pulsa aquí para elegir una guía o explorar un mapa»**: la caja abre la pestaña Guías.
5. **«🔑 API: sin clave · pulsa aquí para conectarla»** abre la ventana de la API key.
6. **La ✕ oculta el panel y Alfa Wars sigue en la bandeja**; la primera vez avisa de que Ctrl + Alt + O lo vuelve a mostrar y de cómo salir. Mayús + clic en la ✕ cierra la app, igual que «Salir» en la bandeja. Sin icono en la bandeja, la ✕ sigue cerrando.
7. Abrir desde la bandeja (doble clic o «Abrir Alfa Wars») siempre muestra la ventana y la pone delante.
8. «Oro (Ctrl+Alt+G)» en el menú de la bandeja.
9. **Al pasar el ratón por el icono de la bandeja: tu oro y cuánto falta para el reinicio diario** (y si el panel está oculto o atravesable).
10. «Grabar» solo se puede pulsar con el juego abierto.
11. «Sesión recién empezada» el primer minuto.
12. README: la RAM real (unos 55–60 MB al arrancar y 85–120 MB con el panel funcionando).

## Lo que se probó y no se cambió
- Limitar la memoria que .NET reserva para objetos nuevos (4 MB) bajaba el pico de unos 119 MB a unos 84 MB. Para fijarlo dentro del exe habría que tocar opciones del recolector de .NET que no están documentadas, y no me fío; queda apuntado.
- Los botones ☰ ▾ ✕ de la cabecera conservan su borde.

## Pruebas
- 4 pruebas nuevas (381 en total, todas pasan): el texto del icono de la bandeja con oro y reinicio, sin clave, oculto o atravesable, y nunca de más de 63 caracteres (el límite de Windows).
- Arnés `panel068`: el panel con la cuenta real y sin clave, con capturas; la ✕ deja el panel oculto y la app abierta.
- Exe real: arranca sin errores en el registro; memoria medida cada 15 s durante 2,5 min, igual que la 0.6.7 publicada.
