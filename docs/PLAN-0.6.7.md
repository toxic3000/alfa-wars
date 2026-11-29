# Alfa Wars 0.6.7 · El primer arranque

Foco: lo primero que ve alguien que instala Alfa Wars: el asistente de bienvenida, la ventana para pegar la API key y qué pasa si abre la app otra vez. Se probó con una carpeta de datos vacía, con claves mal pegadas, una clave inventada y sin conexión.
**Estado: 19 mejoras, todas hechas.**

## Lo que se encontró
1. **La ventana de la API key no tenía fondo propio**: salía con el fondo blanco de Windows y el texto claro del tema, casi ilegible. Es la primera ventana que abre un usuario nuevo.
2. Cualquier cosa que se pegara se mandaba tal cual a la API, y los errores salían en inglés: «API de GW2 (401): Invalid access token», «(400): invalid key».
3. Sin conexión salía el mensaje técnico de Windows («No se puede establecer una conexión ya que el equipo de destino denegó…»).
4. Pegar el nombre de la cuenta (Nombre.1234) en vez de la clave, o una clave a medias, solo daba «Invalid access token».
5. «Borrar clave» borraba sin preguntar y estaba activo aunque no hubiera clave.
6. Abrir Alfa Wars cuando ya estaba abierto (desde el menú Inicio o el escritorio) solo decía «ya está abierto, pulsa Ctrl + Alt + A».
7. El asistente seguía ofreciendo «Conectar» y «Descargar» después de hacerlo, y no decía que sin clave también se puede usar buena parte de la app.

## Mejoras
1. **La ventana de la API key usa el tema oscuro de la app**, con un título («Conecta tu cuenta de Guild Wars 2») y los permisos en un tono más suave que el texto principal.
2. Al pegar se quitan espacios, saltos de línea y comillas que se cuelan al copiar.
3. **Se comprueba la forma de la clave antes de preguntar a la API**: una clave incompleta dice cuántos caracteres tiene (una API key tiene 72).
4. Si sobran caracteres (p. ej. pegada dos veces), lo dice.
5. **Si pegas el nombre de tu cuenta (Nombre.1234), te explica que eso no es la API key.**
6. Si no tiene la forma de una clave, lo dice sin esperar a la API. Las subclaves (las que empiezan por «eyJ…») también valen.
7. **Clave rechazada: «La API de GW2 no reconoce esa clave. Puede que la borraras en account.arena.net o que no esté completa: crea una nueva y pégala aquí.»**
8. Demasiadas consultas (429) o API en mantenimiento (5xx): mensajes propios, que dejan claro que la clave no se ha perdido.
9. Sin conexión: «Sin conexión con la API de GW2. Revisa tu conexión a internet y vuelve a probar.»
10. Botón «📋 Pegar».
11. Enter en la caja prueba la clave.
12. «Probar y guardar» se desactiva mientras comprueba (sin dobles clics).
13. «Borrar clave» pregunta antes y solo está activo si hay una clave guardada.
14. La ventana se abre centrada sobre la de Alfa Wars y con el cursor en la caja.
15. El error técnico de cada intento queda en el registro (para el diagnóstico), no en pantalla.
16. **Abrir Alfa Wars cuando ya está abierto trae su ventana delante**, sin mensaje y sin abrir una segunda copia.
17. Esa ventana se pone por encima del resto aunque Windows no le pase el foco.
18. Asistente: lo ya hecho se ve en los botones («Cambiar clave»; «Descargar» desaparece cuando la enciclopedia ya está).
19. Asistente: sin clave dice qué se puede usar igualmente (Enciclopedia, Eventos, guías de mapas y Oro: Revender, Fabricar para ganar y gemas), y el botón dice «Empezar sin clave».

## Lo que queda por comprobar
- Que la ventana reciba también **el foco del teclado** al abrir Alfa Wars por segunda vez. En la prueba, la segunda copia se lanzaba desde una consola en segundo plano, que no puede ceder el foco. Con doble clic en el escritorio o el menú Inicio sí debería recibirlo (la nueva copia cede el permiso con `AllowSetForegroundWindow`). Lo comprobado es que la ventana se abre, queda por encima de todas las ventanas normales y no queda una segunda copia abierta.

## Pruebas
- 12 pruebas nuevas (377 en total, todas pasan): limpieza al pegar, forma de la clave (buena, subclave, incompleta, pegada dos veces, nombre de cuenta, letras raras), errores 401/400/429/503 explicados y sin conexión sin el mensaje de Windows.
- Arnés `asis067` con una carpeta de datos vacía: asistente y ventana de la clave con 6 entradas (vacía, corta, con espacios, nombre de cuenta, entre comillas y con salto de línea, inventada), con y sin conexión.
- Exe real: abrirlo dos y tres veces deja un solo proceso con la ventana encima; 56 MB solo con el panel y sin errores en el registro.
