# Alfa Wars 0.3.1 · Eventos completos y panel con bandeja

200 mejoras en dos bloques: terminar lo que quedó pendiente de los eventos en la 0.3.0 y darle al panel del juego lo que le faltaba, con un icono en la bandeja de Windows.
**Estado: 159 hechas y 41 pendientes** (al final de cada bloque, con el motivo). El panel sigue sin probarse con Guild Wars 2 abierto.

## Bloque 1 · Eventos completos (100)

### Nombres en español
1. Tabla propia de nombres en español para jefes y metaeventos (la wiki solo los da en inglés y la API ya no los publica)
2. Los 13 jefes del mundo traducidos (Megadestructor, Tequatl el Sombrío, Triple amenaza…)
3. Metaeventos de Heart of Thorns traducidos
4. Metaeventos de Path of Fire traducidos
5. Mundo viviente 2, 3 y 4 traducidos
6. Progenie Gélida traducida
7. End of Dragons traducido
8. Secrets of the Obscure traducido
9. Janthir Wilds traducido
10. Visions of Eternity traducido
11. Instancias públicas (Ojo del Norte, Convergencias) traducidas
12. Festivales (Acantilados Laberínticos, Dragon Bash, Halloween) traducidos
13. Torneos automáticos de PvP traducidos
14. Fases sueltas (Día, Noche, Amanecer, Descanso, Preparativos…) traducidas
15. Las fases que son un mapa (anomalía, incursiones, Dragon Bash) usan el nombre oficial en español de la API
16. Si algo no está en la tabla, sale el original en inglés (nunca un hueco)
17. El nombre original sale siempre en el tooltip
18. Opción «Nombres en inglés» para quien juega con el cliente en inglés
19. La tabla va en `contenido/eventos-es.json`: se puede corregir sin tocar el código
20. Las notas de la tabla no se confunden con nombres
21. Nombres en español también en el tren de jefes, el panel, los favoritos, los avisos y el calendario exportado
22. El pie de la pestaña explica que la traducción es de Alfa Wars

### Hecho hoy, también para los mapas
23. ✔ para los metaeventos de mapa cuyo cofre ya reclamaste hoy (API `account/mapchests`)
24. El nombre del mapa se convierte en la clave del cofre («Dragon's Stand» → `dragons_stand`)
25. Funciona con los mapas que empiezan por «The» (The Echovald Wilds…)
26. Funciona con apóstrofos (Dragon's Stand, Jahai Bluffs…)
27. Los descansos de un mapa no salen como hechos
28. Los jefes de Tyria central siguen usando los jefes del mundo de la API
29. «Ocultar lo ya hecho hoy» oculta también las metas con el cofre reclamado
30. El panel tampoco muestra lo ya hecho (salvo si está en curso)
31. La lista de relleno incluye ahora «Prep» y «(continued)»

### Tren de jefes
32. Nueva tarjeta «Tren de jefes» en Eventos
33. Los próximos 8 jefes del mundo que te faltan hoy
34. En orden de hora
35. Sin repetir un jefe
36. Incluye Tequatl, Triple amenaza y la Reina karka
37. Salta los que ya hiciste hoy según tu cuenta
38. Mapa en español de cada jefe
39. Botón para copiar el punto de ruta de cada uno
40. «Copiar la ruta entera»: horas y puntos de ruta en orden, para el chat del grupo
41. Si ya hiciste todos, te lo dice
42. Sin API key, te dice que la conectes
43. Un jefe que empezó hace menos de 3 minutos todavía cuenta

### Buscar
44. Buscador en la pestaña Eventos
45. Busca por el nombre en español
46. Busca por el nombre en inglés
47. Busca por el grupo («hard world», «Path of Fire»)
48. Busca por mapa en español o inglés
49. El cuadro de búsqueda no pierde lo escrito al refrescarse la pestaña cada 20 s
50. La búsqueda se combina con el resto de filtros

### Calendario
51. «Exportar favoritos (.ics)»: tus favoritos de los próximos 7 días
52. Se abre con Google Calendar, Outlook o el calendario de Windows
53. Cada evento con su nombre en español, mapa y punto de ruta
54. Recordatorio 5 minutos antes dentro del calendario
55. Identificador único por evento (si lo importas dos veces no se duplica)
56. Formato estándar con saltos CRLF y caracteres escapados
57. Si no tienes favoritos, te lo dice en vez de guardar un archivo vacío

### Avisos de eventos
58. Notificación de Windows de tus favoritos cuando el juego no está delante o el panel está oculto
59. La notificación trae el punto de ruta y cómo copiarlo
60. Interruptor para las notificaciones de Windows
61. Interruptor propio para el sonido de los avisos de eventos (aparte del resto de sonidos)
62. Los avisos de eventos usan el nombre en español
63. Ctrl+Alt+C copia el punto de ruta de tu próximo favorito
64. Si no tienes favoritos, copia el del próximo jefe que te falta
65. Un evento que acaba en menos de un minuto no se copia

### Pruebas automáticas (eventos)
66. Prueba: Tequatl, Megadestructor, Día y Descanso salen en español
67. Prueba: con «nombres en inglés» se deja el original
68. Prueba: un nombre sin traducción queda igual
69. Prueba: todos los jefes del mundo tienen nombre en español
70. Prueba: la tabla ignora las notas
71. Prueba: claves de cofre de cuatro mapas
72. Prueba: el cofre reclamado marca el mapa, y otro cofre no
73. Prueba: los descansos son relleno y los jefes no
74. Prueba: el tren va en orden y sin repetir
75. Prueba: el tren salta los jefes ya hechos
76. Prueba: la búsqueda encuentra por nombre en inglés, en español y por grupo
77. Prueba: buscar en blanco lo deja todo
78. Prueba: el .ics trae solo los favoritos, seis veces Tequatl, a su hora
79. Prueba: el .ics sin favoritos no trae eventos

### Probado con tu cuenta
80. Pestaña Eventos con nombres en español
81. Tren de jefes con los que te faltan hoy
82. Buscador y botón de calendario visibles
83. Favoritos con nombre en español

### Pendientes del bloque 1
84. ⏳ Recompensas de cada evento (no hay fuente fiable en la API)
85. ⏳ Revisar la traducción con el cliente del juego en español (los nombres son traducción propia)
86. ⏳ ✔ de hecho hoy para metas sin cofre (Ojo del Norte, festivales)
87. ⏳ Tiempos de viaje entre jefes en el tren
88. ⏳ Tren de jefes como guía con flecha en el panel
89. ⏳ Elegir los minutos del recordatorio del .ics
90. ⏳ Notificación nativa de Windows 11 (se usa el globo de la bandeja, que Windows muestra como notificación)
91. ⏳ Avisos para los eventos en curso que aún no has hecho
92. ⏳ Historial de eventos hechos por día
93. ⏳ Probar los avisos con el juego abierto
94. ⏳ Ordenar la lista por expansión además de por hora
95. ⏳ Favoritos por grupo entero (todas las fases de un mapa)
96. ⏳ Compartir el tren con el grupo como enlace
97. ⏳ Mostrar quién del grupo ya lo hizo (la API solo es de tu cuenta)
98. ⏳ Fondo de color por expansión en la línea de tiempo
99. ⏳ Mini calendario semanal
100. ⏳ Exportar a la agenda en vivo (suscripción) en vez de archivo

## Bloque 2 · Panel y bandeja (100)

### Icono en la bandeja
101. Icono de Alfa Wars en la bandeja de Windows
102. Doble clic: abre Alfa Wars
103. Menú: abrir Alfa Wars
104. Menú: mostrar u ocultar el panel (igual que Ctrl+Alt+O)
105. Menú: panel atravesable, con su marca (ahora se puede quitar con el ratón)
106. Menú: elegir perfil del panel
107. Menú: abrir Eventos
108. Menú: copiar el punto de ruta del próximo evento
109. Menú: salir
110. El tooltip del icono dice si el panel está atravesable
111. Se puede quitar el icono en Ajustes
112. El icono se retira al cerrar (no queda un icono fantasma)
113. Si Windows no deja crearlo, la app sigue sin él y lo anota en el registro
114. Windows Forms solo para la bandeja, sin choques con WPF

### Perfiles del panel
115. Perfiles: guardan secciones, compacto, orden, tamaño, ancho y opacidad
116. Perfil «Completo»
117. Perfil «Raid / jefes»: eventos arriba, sin guía ni objetivo, más estrecho
118. Perfil «Explorar»: guía y objetivo, sin eventos
119. Perfil «Mínimo»: compacto, pequeño y más transparente
120. «Guardar lo actual como Mío»
121. «Actualizar» el perfil activo con lo actual
122. El perfil activo sale marcado en el menú
123. Cambiar de perfil desde el panel o desde la bandeja
124. Los perfiles iniciales no pisan los tuyos
125. Los perfiles se guardan con tus ajustes

### Tamaño, ancho y posición
126. Ancho del panel ajustable de 260 a 600 px
127. Anchos rápidos en el menú: 280, 320, 360, 420 y 480
128. Deslizador de ancho en Ajustes
129. Llevar el panel a cualquiera de las cuatro esquinas
130. Las esquinas respetan la barra de tareas
131. La posición se recuerda por resolución: cada monitor o configuración tiene la suya
132. Al volver a una resolución conocida, el panel vuelve a su sitio
133. Si quedó fuera de la pantalla, sigue volviendo solo

### Transparencia
134. «Más transparente si el ratón no está encima»
135. Al pasar el ratón vuelve a la opacidad normal
136. Nunca baja de un 25 % para que no se pierda

### Orden de las secciones
137. «Eventos arriba del todo»: la caja de eventos antes del objetivo
138. Al quitarlo vuelve a su sitio de siempre
139. El margen se ajusta según dónde esté

### Nuevas líneas del panel
140. Tiempo de sesión
141. Oro ganado o perdido en la sesión, junto al tiempo
142. Bóveda del Brujo: tareas diarias hechas
143. Bóveda del Brujo: tareas semanales hechas
144. ✔ cuando ya reclamaste el premio
145. Clic en la Bóveda: abre la pestaña Hoy
146. Tus 3 primeros pendientes del día en el panel
147. Se marcan como hechos desde el panel
148. Al marcar uno sale el siguiente
149. Cada línea se puede ocultar
150. Todas se ocultan en modo compacto

### Estado del personaje
151. Tipo de mapa: PvP, instancia, McM o tutorial
152. Montura actual (chacal, grifo, saltarín, deslizador, raptor, escarabajo, garra de guerra, escamacielo, tortuga de asedio)
153. Esquife
154. En mundo abierto sin montura no añade nada

### Menú del panel
155. Opciones nuevas: Bóveda, pendientes, sesión, eventos arriba
156. Submenú de perfiles
157. Submenú de ancho
158. Submenú de esquinas
159. Transparencia al no tener el ratón encima
160. Sonido de eventos y notificaciones de Windows

### Ajustes
161. Todas las opciones nuevas también en Ajustes
162. Deslizadores de tamaño y ancho con su valor
163. Nota de dónde están perfiles, esquinas e historial

### Pruebas automáticas (panel)
164. Prueba: texto de la Bóveda diaria
165. Prueba: Bóveda reclamada y semanal juntas
166. Prueba: sin datos de la Bóveda no sale nada
167. Prueba: tipos de mapa
168. Prueba: monturas
169. Prueba: los perfiles se aplican, se guardan y se leen
170. Prueba: los perfiles iniciales no pisan los tuyos
171. Prueba: un progreso.json viejo trae los valores nuevos por defecto
172. 100 pruebas automáticas en total, todas pasan

### Probado y publicado
173. Panel probado con tu cuenta: sesión, Bóveda, pendientes y tus eventos en español
174. Tus ajustes se respaldan y restauran al probar, y no queda ningún proceso abierto
175. Versión 0.3.1, README, este plan e instalador con el asistente de siempre
176. Release en GitHub sin ninguna clave de la API en el repositorio

### Pendientes del bloque 2
177. ⏳ Probar el panel con Guild Wars 2 abierto (flecha, montura, ocultarse, atravesable, notificaciones)
178. ⏳ Nombre propio para cada perfil guardado (hoy se guarda como «Mío»)
179. ⏳ Borrar perfiles desde el menú
180. ⏳ Orden libre de todas las secciones
181. ⏳ Tamaño de letra propio del panel (hoy se usa la escala)
182. ⏳ Vista previa del panel en Ajustes
183. ⏳ Cambiar de perfil solo al entrar en McM, PvP o una instancia
184. ⏳ Detalle de cada tarea de la Bóveda en el panel
185. ⏳ Añadir pendientes desde el panel
186. ⏳ Oro por hora en la sesión
187. ⏳ Reiniciar el cronómetro de sesión a mano
188. ⏳ Elegir el sonido de cada tipo de aviso
189. ⏳ Volumen de los avisos
190. ⏳ Anclar el panel a una esquina para que se mantenga al cambiar de tamaño
191. ⏳ Mostrar u ocultar el icono de la bandeja sin reiniciar
192. ⏳ Mostrar el próximo favorito en el tooltip del icono de la bandeja
193. ⏳ Atajos configurables
194. ⏳ Ocultar el panel en pantallas de carga
195. ⏳ Panel en varios monitores a la vez
196. ⏳ Tema claro para el panel
197. ⏳ Animación al mostrar u ocultar
198. ⏳ Mostrar el reinicio semanal además del diario
199. ⏳ Lectura del nombre del mapa al instante sin esperar a cargar los nombres
200. ⏳ Probar el icono de la bandeja en Windows 10
