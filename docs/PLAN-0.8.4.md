# Alfa Wars 0.8.4 · Más seguro y más claro, camino de la 1.0

Foco: lo más crítico antes de la 1.0, repartido en cinco frentes: tus datos, la conexión con la API, la estabilidad, el rendimiento y que la interfaz se entienda. Se pidieron 1500 mejoras por versión. Para encontrarlas se hicieron cuatro auditorías del código: estabilidad, datos y red, rendimiento y claridad. Salieron 107 hallazgos, que se comprobaron uno a uno en el código.
**Estado: 106 mejoras reales, todas hechas.** No son 1500: estas son las que existen de verdad, contadas una a una y sin rellenar. Lo que no se hizo está al final.

## Lo más grave que se encontró
- **Restaurar una copia de seguridad no hacía nada.** Al cerrarse para aplicarla, Alfa Wars volvía a guardar sus ajustes de memoria encima de los restaurados.
- **Si la API fallaba en una parte** (banco, logros, cartera…), esa parte desaparecía durante un minuto: de las rutas, de «¿dónde lo tengo?» y del avance de tus objetivos. Sin conexión salía una cuenta vacía, con 0 de oro, que se apuntaba en tu historial.
- **Un campo nuevo o que faltaba en un solo dato de la API** (por ejemplo, en la Bóveda) tiraba la lectura entera de tu cuenta, cada minuto.
- **Un corte a mitad de una respuesta de precios** dejaba hasta 200 objetos como «no se vende», guardado 7 días.
- **La enciclopedia se escribía encima de la buena:** si Alfa Wars se cerraba a medias, no quedaba ninguna. Y dos descargas a la vez (la semanal y el botón) se pisaban.
- **Errores en inglés o técnicos** («Response status code does not indicate success: 503») en Oro, la enciclopedia y Diagnóstico.

## Mejoras

### Colores (1–3)
1. **El tema y el acento se cambian al momento**, sin reiniciar: las ventanas piden sus colores con `DynamicResource`.
2. Lo que se dibuja desde el código (tarjetas, filas) también cambia de color al momento.
3. El panel del juego rehace sus fondos semitransparentes con el tema nuevo.

### Tus datos a salvo (4–23)
4. **Restaurar una copia funciona**: tras restaurar, Alfa Wars se cierra sin volver a guardar encima.
5. La copia se restaura primero a un archivo temporal: una copia cortada no deja tus archivos a medias.
6. Las copias de seguridad se arman en un temporal y se renombran al final: una a medias ya no impide la copia diaria.
7. Las copias leen los archivos aunque estén abiertos.
8. El mensaje de «Restaurar» dice que hay que volver a abrir Alfa Wars.
9. La enciclopedia se guarda en un temporal y se cambia al final.
10. Una sola descarga de la enciclopedia a la vez: la segunda espera a la primera.
11. Un archivo bueno que no sirve (`cuenta.json` de otra clave) ya no se pisa con su copia `.bak` ni da un falso «estaba dañado».
12. La clave se guarda en un temporal y se cambia al final.
13. Si Windows ya no puede descifrar tu clave, queda anotado en el registro (antes parecía «sin clave» sin más).
14. La copia de personajes (`personajes.json`) se escribe en un temporal y sus errores van al registro.
15. Al cambiar de clave se olvidan los personajes de la cuenta anterior.
16. Al cambiar de clave se olvida también su colección.
17. Al borrar la clave se borran también `personajes.json` y `coleccion.json` (equipo, build y colección de esa cuenta).
18. Al cambiar de clave, el «oro de la sesión» empieza de nuevo.
19. Los precios se interpretan antes de tocar nada: un corte a medias ya no los pone a 0.
20. Un precio con campos raros se salta, en vez de perder todo el lote.
21. La caché de vendedores de la wiki se lee con su cerrojo: ya no falla la descarga semanal al final («Collection was modified»).
22. Lo mismo al preguntar si hace falta consultar un objeto.
23. La lista de mapas sin conexión usa la guardada aunque tenga más de una semana.

### La conexión con la API (24–41)
24. **Tiempo máximo también para el cuerpo de la respuesta**: una respuesta que se quedaba a medias colgaba la lectura de tu cuenta toda la sesión.
25. Lo mismo en las descargas de datos guardados (bytes).
26. **En mantenimiento ya no se guarda la página HTML entera en el registro**, cada minuto: solo una línea corta.
27. **Cada parte de tu cuenta se interpreta por separado**: un dato con otra forma pierde esa parte, no toda la lectura.
28. Un personaje raro no tira los demás.
29. **Lo que falla se toma de la lectura anterior**: objetos de ese lugar, logros, personajes, cartera, maestrías, entrega y órdenes del Bazar.
30. Lo mismo con la Bóveda del Brujo, su tienda, las recetas conocidas y las listas de hoy (jefes, mazmorras, incursiones, cofres, artesanía).
31. **Sin los datos básicos de la cuenta no hay lectura vacía**: el panel dice «API sin respuesta» y no se apunta un 0 de oro en tu historial.
32. Interpretar la cuenta (logros, banco, personajes) se hace fuera del hilo de la ventana: el panel ya no se congela un momento cada minuto.
33. Los puntos de un mapa sin conexión usan los guardados aunque sean viejos.
34. Si no se pudieron leer, no se recuerda «vacío» toda la sesión: se reintenta.
35. **Un mapa sin datos ya no sale como «¡explorado!»**.
36. Un error HTTP 401/403 ya no se dice «sin conexión»: se dice que la clave no vale.
37. Un 429 se dice «demasiadas consultas».
38. Un 5xx se dice «en mantenimiento».
39. El panel ya no dice «API sin respuesta» cuando el problema es que la clave ya no vale.
40. **Un clic en «la clave ya no vale» abre la ventana para pegar otra** (antes no hacía nada), con cursor de mano y ayuda.
41. Si la actualización semanal de la enciclopedia falla, el panel lo dice (antes solo iba al registro).

### Estabilidad (42–50)
42. «Precios que vigilas»: un objeto sin vendedores en toda la semana ya no hace desaparecer la lista entera.
43. «Almacén por categoría» ya no falla si la cuenta se relee mientras se calcula.
44. Oro ya no mezcla ni repite contenido si se pide otra sección antes de que acabe la anterior.
45. **Copiar al portapapeles reintenta** si otro programa lo tiene ocupado (17 sitios, también Ctrl+Alt+C).
46. Copiar los puntos de ruta de un mapa dice si no se pudo copiar.
47. La ventana de la clave ya no da un falso «No se pudo comprobar» si la cierras antes de tiempo.
48. **Lo que escribes en «Mis pendientes» ya no se borra** cada 20 s cuando Hoy se repinta, y conserva el foco.
49. Restaurar la ventana: el botón dice «Restaurar» (❐) con la ventana maximizada.
50. Cerrar Alfa Wars del todo desde el ✕ del panel (Mayús, o sin icono en la bandeja) pide confirmación.

### Rendimiento (51–63)
51. **Eventos**: cada día de eventos queda repartido por grupo; la línea de tiempo ya no recorre el día entero por cada grupo (~65 veces). Medido: de ~261 ms a ~147 ms al volver a la pestaña.
52. Los grupos se comparan por referencia y no campo a campo.
53. El orden de los eventos usa comparación ordinal (antes, la de la cultura).
54. Los favoritos usan una sola lista de las próximas 48 h (antes, una por favorito).
55. **Pinceles reutilizados y congelados**: antes se creaba uno nuevo en cada llamada, también 10 veces por segundo en el panel del juego.
56. Los deslizadores del panel (tamaño, ancho) ya no recalculan todas las rutas en cada paso ni guardan en disco a cada movimiento.
57. Lo mismo con la opacidad.
58. El buscador de Eventos busca al dejar de escribir, no en cada tecla.
59. Lo mismo el de Logros (~9.000 logros).
60. Lo mismo «¿Dónde lo tengo?» (74.000 objetos).
61. La carpeta de datos se comprueba una vez y no en cada uso (cada icono, cada línea del registro).
62. **Enciclopedia**: los objetos se ordenan una vez; con el buscador vacío, cambiar un filtro ya no reordena 74.000 objetos.
63. Desaparece el reinicio para cambiar de tema (y su espera de 1,5 s al arrancar).

### Errores que se entienden (64–80)
64. Un error desconocido ya no se enseña en crudo (a veces en inglés): se dice dónde está el detalle.
65. Los mensajes que Alfa Wars ya escribe para personas («Tu clave de API no tiene…») salen tal cual.
66. **Sin el permiso del Bazar, el aviso dice cómo arreglarlo** (dónde crear otra clave y dónde pegarla).
67. «Falta tu clave de API» dice dónde conectarla.
68. **La descarga de la enciclopedia dice qué pasó y qué hacer** (antes, el mensaje técnico).
69. Oro: «No se pudo consultar el Bazar» explicado.
70. Oro → Resumen: «No se pudo calcular» explicado.
71. Oro → Tus órdenes: el error explicado y anotado en el registro.
72. Diagnóstico: «La API no responde» explicado.
73. Diagnóstico: «La clave no funciona» explicado como en la ventana de la clave.
74. Diagnóstico: la wiki sin el texto técnico.
75. La ventana de la clave: el último caso de error ya no sale en crudo.
76. El panel: el último caso de error de la API ya no sale en crudo.
77. **F5 / Ctrl+R ya no dejan «Actualizando…» para siempre**: dicen «Cuenta actualizada a las HH:mm» o qué falló.
78. El botón «Actualizar ahora» se desactiva mientras trabaja y dice cómo fue.
79. «Termínalas comprando» dice que está calculando, en vez de enseñar «0 logros».
80. **La ventana de la clave no se cierra sola si faltan permisos**: antes se cerraba a los 6 s, antes de poder leer la lista.

### Una interfaz que se entiende (81–106)
81. **«Clave de API» en todas partes** (42 textos decían «API key», en inglés).
82. «✔ Clave guardada para la cuenta «Nombre.1234»» (antes parecía que la clave se llamaba así).
83. La Bóveda en Inicio dice por qué no hay datos (sin clave, o sin el permiso «progression»).
84. La Bóveda en Hoy, igual (antes «Sin datos»).
85. «Gemas y monedas» sin conexión lo dice (antes, un hueco vacío).
86. Los filtros «Lo que tengo» y «Lo que puedo fabricar» avisan si no hay clave (antes, «0 resultados»).
87. «¿Dónde lo tengo?» sin enciclopedia dice que hay que descargarla.
88. Objetos sin nombre en Oro (historial, órdenes) salen como «Objeto 1234» y no como « ×5».
89. Plurales bien: «1 resultado», «1 copia», «1 archivo», «1 punto de ruta».
90. Copiar puntos de ruta de un mapa sin ninguno lo dice (antes copiaba nada).
91. **Los reinicios salen en tu hora**: «a las 18:00 (tu hora)», «el lunes a las 01:30 (tu hora)» (antes, en UTC).
92. Lo mismo en Eventos.
93. El panel dice «Viaja a Valle de la Reina» y no «Viaja al mapa 15».
94. «Disciplina» en todas partes (antes «oficios», «artesanía» y «disciplina» para lo mismo).
95. «agonía 150» en vez de «RA 150».
96. «pts» y «puntos de logro» en vez de «PL».
97. Eventos: «al pasar el ratón por encima» en vez de «tooltip».
98. «🎯 Seguir como objetivo» igual en todas partes (había tres nombres).
99. «📌 En el panel» explica qué hace.
100. Minimizar, maximizar y cerrar tienen nombre para lectores de pantalla y foco visible con el teclado.
101. Las cajas de texto (buscar, cantidad, notas, mapa, pendiente) tienen nombre para lectores de pantalla.
102. Las casillas de pasos, compras y puntos de mapa también, con ayuda al pasar el ratón.
103. Las líneas de estado del panel saltan de línea en vez de cortarse.
104. **Antes de borrar**: reemplazar el perfil «Mío», dejar de vigilar un precio con avisos y borrar el progreso de un mapa («No se puede deshacer») piden confirmación.
105. Escribir algo que no es un número en la cantidad o en un precio vigilado lo dice y deja lo que había (antes «abc» apagaba el aviso sin decir nada).
106. La lista de atajos de Ajustes incluye Ctrl+Alt+E, C y T, con la nota de AltGr en teclados españoles.

## Lo que queda para la siguiente
Hallazgos comprobados que no entraron en esta versión, ordenados por lo que más se nota:
- Agrupar los avisos de cambio (`Estado.Avisar`), que recalculan las rutas de todos tus objetivos varias veces por minuto.
- Listas virtualizadas en Oro → Vender (hasta 150 filas pesadas) y en el árbol de la ruta de los legendarios.
- Iconos cargados fuera del hilo de la ventana y desde la caché del disco.
- Reintento automático con espera ante 429/5xx en todas las llamadas.
- Paginación de las órdenes del Bazar con su total real.
- Hacer accesibles con el teclado las filas que hoy solo responden al ratón.
- Reemplazar las dos casillas de exploración, que se contradicen, por tres opciones.

## Pruebas
- 501 pruebas, todas pasan. 13 son nuevas (`PruebasCritico084`):
  - errores sin texto en crudo y códigos HTTP bien dichos;
  - páginas HTML resumidas en una línea;
  - `.bak` que no pisa un archivo bueno;
  - pinceles congelados y reutilizados;
  - un día de eventos por grupo igual que filtrando el día entero;
  - favoritos con la lista compartida.
- Arnés `tema084` con tu cuenta real:
  - cambia de tema en vivo (Jauría → Brasa → Océano con acento amarillo);
  - recorre todas las pestañas;
  - el registro queda sin errores.
