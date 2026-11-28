# Alfa Wars 0.3.0 · Eventos y panel del juego 2.0

Salto de versión: 200 mejoras en dos bloques. El primero trae los **eventos y temporizadores** (jefes del mundo y metaeventos), el segundo renueva el **panel que flota sobre el juego**.
**Estado: 177 hechas (probadas fuera del juego) y 23 pendientes** (al final, con el motivo). El panel aún no se ha probado con Guild Wars 2 abierto.

## Bloque 1 · Eventos y temporizadores (100)

### Datos del horario
1. Horario de eventos propio, leído del temporizador de la wiki oficial (licencia GNU FDL 1.2)
2. Viene incluido en la app: funciona sin internet desde el primer arranque
3. 45 grupos: Tyria central, Mundo viviente 2 a 4, Heart of Thorns, Path of Fire, Progenie Gélida, End of Dragons, Secrets of the Obscure, Janthir Wilds, Visions of Eternity, instancias públicas y eventos especiales
4. Se refresca solo una vez por semana con una única consulta a la wiki
5. El horario descargado se guarda de forma segura (temporal + copia .bak)
6. Si la descarga falla, sigue usando el incluido sin avisos molestos
7. La fecha y versión de los datos se muestran al pie de la pestaña
8. Los grupos vacíos de la wiki (la regla de tiempo) se descartan
9. Cálculo del día desde las 00:00 UTC: tramo inicial más patrón repetido
10. Ningún evento del día se sale de las 24 horas (los jefes difíciles tienen un primer tramo largo)
11. Los próximos eventos cruzan la medianoche sin perder ninguno
12. Un evento en curso cuenta como próximo hasta que termina
13. Cada fase tiene clave estable «grupo:fase» para favoritos
14. «Siguiente vez» de cualquier fase en las próximas 48 horas
15. Lectura de los códigos de chat de punto de ruta (base64, tipo 0x04)
16. Códigos inválidos o de otro tipo se ignoran sin errores
17. Nombres en español de cada punto de ruta, de la API oficial
18. Nombres en español de cada mapa, de la API oficial
19. Esos nombres se piden una vez y se guardan 30 días
20. Nombre en español del mapa por su id (para el panel)
21. Cada jefe del mundo se enlaza con su clave de la API (`/v2/worldbosses`)
22. ✔ de «hecho hoy» para los jefes del mundo según tu cuenta
23. Categorías traducidas (Tyria central, Mundo viviente T2…); las expansiones conservan su nombre
24. Colores por expansión, iguales en toda la app

### Pestaña Eventos
25. Nueva pestaña ⏰ Eventos entre Hoy y Cuenta
26. Atajo Ctrl+Alt+E para abrirla desde el juego
27. Reloj con hora local y hora UTC
28. Ciclo de día y noche de Tyria con cuánto falta para que cambie
29. Ciclo de día y noche de Cantha
30. Cuenta atrás del reinicio diario
31. Filtros por expansión y categoría con un clic (se recuerdan)
32. Las categorías ocultas se ven apagadas para volver a mostrarlas
33. «Solo favoritos»
34. «Ocultar jefes ya hechos hoy»
35. Elegir cuántas horas mirar: 1, 2, 4 u 8
36. Sección «Ahora mismo» con lo que está en curso
37. Cada evento en curso dice cuánto le queda
38. Sección «Próximas N h» con hasta 60 eventos
39. Cada próximo evento dice cuánto falta («en 12 min», «en 1 h 05 min»)
40. Hora de inicio en tu hora local
41. Raya de color de su expansión
42. Mapa y punto de ruta en español debajo del nombre
43. Botón ⧉ para copiar el código del punto de ruta y pegarlo en el chat del juego
44. Aviso en el pie: «Copiado … pégalo en el chat»
45. Botón ★ para marcar o quitar favorito
46. Los jefes ya hechos hoy salen con ✔ y en gris
47. Los descansos entre metas («Reset», «Preparations») no ensucian la lista
48. Clic en un evento: su horario completo de hoy
49. Horario de hoy con las horas pasadas apagadas, la actual en verde y las que faltan en dorado
50. Cuántas veces sale hoy
51. Tarjeta «Tus favoritos» con la próxima hora de cada uno
52. Los favoritos en curso dicen «¡ahora!»
53. Elegir con cuántos minutos de antelación avisar (1, 3, 5, 10 o 15)
54. Línea de tiempo: una fila por mapa, de hace 30 minutos a dentro de 2 horas
55. Marcas de hora cada media hora en la línea de tiempo
56. Raya verde en «ahora»
57. Bloques con el color de su expansión; los descansos sin borde
58. Tooltip de cada bloque con su nombre y horas
59. La línea de tiempo respeta los filtros
60. Se desplaza a lo ancho si la ventana es estrecha
61. La pestaña se refresca sola cada 20 segundos
62. Si no hay datos, dice qué revisar en vez de quedarse en blanco
63. Se recuerda como última pestaña abierta
64. Usa la escala de texto de Ajustes
65. Respeta el tema oscuro y los colores de Alfa Wars

### Avisos de eventos
66. Aviso en el panel N minutos antes de cada favorito
67. Cada aviso dice cuántos minutos faltan y en qué mapa
68. Sonido distinto para los avisos de eventos
69. Cada ocurrencia se avisa una sola vez
70. Los avisos funcionan aunque la caja de eventos del panel esté oculta
71. Los avisos se guardan en el historial del panel

### Ajustes guardados
72. Favoritos de eventos
73. Categorías ocultas
74. Minutos de aviso
75. Horas a mirar
76. «Ocultar hechos» y «Solo favoritos»
77. Un progreso.json de una versión anterior arranca con valores por defecto sin perder nada

### Pruebas automáticas (eventos)
78. Prueba: los datos incluidos traen todos los grupos y ninguno vacío
79. Prueba: Taidha a las 00:00 UTC
80. Prueba: Chamán Svanir a las 00:15
81. Prueba: Megadestructor a las 00:30
82. Prueba: El Destructor a la 01:00
83. Prueba: Gólem Mark II a las 02:00
84. Prueba: Tequatl sale a sus seis horas
85. Prueba: hay un jefe del mundo cada 15 minutos (96 al día)
86. Prueba: ningún evento empieza al día siguiente
87. Prueba: los próximos cruzan la medianoche
88. Prueba: un evento en curso sale el primero
89. Prueba: lectura de tres códigos de chat reales
90. Prueba: textos que no son códigos de mapa no dan id
91. Prueba: cada jefe del mundo tiene su clave de la API
92. Prueba: categorías traducidas
93. Prueba: la próxima hora de un favorito

### Pendientes del bloque 1
94. ⏳ Nombres de jefes y fases en español (la wiki solo los da en inglés; hace falta una tabla propia)
95. ⏳ ✔ de «hecho hoy» para metaeventos de mapa (la API solo informa jefes del mundo y algunos mapas)
96. ⏳ Aviso del evento como notificación de Windows además del panel
97. ⏳ Exportar tus favoritos al calendario
98. ⏳ Ruta óptima de jefes («tren de jefes») con tiempos de viaje
99. ⏳ Mostrar recompensas de cada evento
100. ⏳ Probar los avisos con el juego abierto

## Bloque 2 · Panel del juego 2.0 (100)

### Caja de eventos
101. Nueva caja «Próximos eventos» en el panel
102. Con favoritos: tus tres próximos eventos
103. Sin favoritos: los próximos jefes del mundo
104. Cuenta atrás en minutos durante la última hora; si falta más, la hora local
105. «ahora» en verde para lo que está en curso
106. Mapa en español de cada evento
107. Tooltip con el código del punto de ruta
108. Los jefes ya hechos hoy no aparecen
109. Clic en la caja: abre la pestaña Eventos
110. Se recalcula cada 5 segundos, no en cada lectura del juego (consume menos)
111. Se puede ocultar
112. Se oculta en modo compacto

### Avisos
113. Los avisos van en cola: ya no se pisan unos a otros
114. Muestra cuántos quedan en cola («+2»)
115. Con mucha cola, cada aviso dura menos para no quedarse atrás
116. Historial de los últimos 20 avisos con su hora (tooltip del aviso)
117. «Últimos avisos» en el menú del panel
118. Interruptor de sonidos

### Cuándo se oculta
119. Se oculta si Guild Wars 2 no está en primer plano (navegador, Discord…)
120. No se oculta cuando la ventana activa es la propia Alfa Wars
121. Reconoce el proceso del juego (Gw2-64)
122. Recuerda el último proceso visto para no consultarlo 10 veces por segundo
123. Opción: ocultar en combate
124. Ocultar con el mapa abierto, ahora también desde el menú
125. Ctrl+Alt+O sigue ocultándolo siempre
126. Sin el juego abierto, el panel siempre se ve
127. Cada regla se puede apagar

### Atravesable, bloqueo y tamaño
128. Modo atravesable: los clics pasan al juego
129. Ctrl+Alt+T para activarlo y desactivarlo desde el juego
130. Borde turquesa mientras es atravesable, para saber que lo está
131. Aviso al cambiar de modo con cómo volver
132. El panel nunca roba el foco al juego al hacer clic en él
133. Bloquear la posición (no se arrastra por error)
134. Candado 🔒 en la cabecera cuando está bloqueado
135. Tamaño del panel del 70 % al 160 %
136. Tamaños rápidos en el menú: 80, 90, 100, 115, 130 y 150 %
137. Si el panel quedó fuera de la pantalla (otro monitor), vuelve solo a la vista
138. «Volver a la posición inicial» en el menú

### Secciones
139. Mostrar u ocultar personaje, API y oro
140. Mostrar u ocultar el objetivo
141. Mostrar u ocultar la guía y la flecha
142. La guía se sigue viendo mientras exploras un mapa aunque la ocultes
143. Mostrar u ocultar los eventos

### Menú del panel
144. Clic derecho en la cabecera: menú de opciones del panel
145. Todas las opciones con su marca de activada
146. Los cambios se aplican al momento y se guardan
147. Tooltip de la cabecera que explica arrastrar y clic derecho

### Estado
148. El mapa del personaje se muestra por su nombre en español en lugar de su número
149. Si el nombre aún no está cargado, usa el de exploración o el número
150. Mientras lee la API dice «API: leyendo…» en vez de «sin clave»

### Ajustes
151. Sección del panel en Ajustes con todas las opciones nuevas
152. Deslizador de tamaño del panel con su porcentaje
153. Los ajustes del menú del panel y los de la ventana son los mismos
154. Opacidad, compacto y ocultar con el mapa siguen donde estaban
155. Atajos nuevos: Ctrl+Alt+T y Ctrl+Alt+E (y se liberan al cerrar)

### Guardado
156. Escala del panel
157. Atravesable
158. Bloqueado
159. Secciones visibles
160. Reglas para ocultarlo
161. Sonidos

### Pruebas automáticas (panel)
162. Prueba: sin el juego abierto, el panel se ve
163. Prueba: se oculta si el juego queda detrás
164. Prueba: no se oculta si apagas esa regla
165. Prueba: en combate solo se oculta si lo pides
166. Prueba: con el mapa abierto se oculta
167. Prueba: Ctrl+Alt+O siempre lo oculta
168. Prueba: reconoce «Gw2-64» y «gw2»
169. Prueba: no confunde el navegador ni Discord con el juego
170. Prueba: los ajustes nuevos se guardan y se leen
171. Prueba: un progreso.json viejo trae los valores por defecto

### Probado
172. Las 69 pruebas automáticas pasan (`construir.ps1` no genera el instalador si alguna falla)
173. Pestaña Eventos probada con tu cuenta real: en curso, próximos, favoritos y línea de tiempo
174. Panel probado con tu cuenta real: caja de eventos con tus favoritos
175. Ajustes del panel probados con tu cuenta real
176. Tus ajustes se respaldan y restauran al probar
177. Capturas de la pestaña Eventos, la línea de tiempo, los ajustes y el panel
178. Versión 0.3.0 en la app, el instalador y el diagnóstico
179. README con Eventos y el panel 2.0
180. Este plan con el estado real de cada punto
181. Instalador con el asistente de siempre
182. Release en GitHub con el instalador
183. Ninguna clave de la API en el repositorio (revisado antes de subir)
184. Ningún proceso de prueba queda abierto

### Pendientes del bloque 2
185. ⏳ Probar el panel con Guild Wars 2 abierto (flecha, ocultarse en segundo plano y en combate, atravesable)
186. ⏳ Ancho del panel ajustable
187. ⏳ Posición distinta por resolución o monitor
188. ⏳ Perfiles de panel (por ejemplo «raid» y «explorar»)
189. ⏳ Elegir el orden de las secciones
190. ⏳ Mostrar la montura y el tipo de mapa
191. ⏳ Cronómetro de la sesión de juego
192. ⏳ Volumen y sonido propio por tipo de aviso
193. ⏳ Mini lista de pendientes del día en el panel
194. ⏳ Mostrar el progreso diario de la Bóveda del Brujo
195. ⏳ Desvanecer el panel cuando el ratón no está encima
196. ⏳ Atajo para copiar el código de chat del próximo favorito
197. ⏳ Vista previa del panel en Ajustes
198. ⏳ Fijar el panel a una esquina
199. ⏳ Tamaño de fuente propio del panel
200. ⏳ Que el modo atravesable se pueda quitar con el ratón (hoy solo con Ctrl+Alt+T o desde Ajustes)
