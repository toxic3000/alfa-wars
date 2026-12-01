# Alfa Wars 0.9.9 · Lista para la 1.0: todo revisado otra vez

Foco: la última antes de la 1.0. Igual que en la 0.9.5 con las cuatro versiones anteriores:
- un agente aparte revisó todo lo nuevo de la 0.9.5 a la 0.9.8, sin el contexto de quien lo escribió;
- encontró 7 fallos, cada uno se comprobó en el código y todos se arreglaron;
- además se cerró lo último de accesibilidad en la ventana y se puso al día el README.

**Estado: 8 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### Arreglos de la revisión (1–7)
1. **El modo para retransmitir ya nunca enseña el nombre de verdad de tu personaje** en el panel del juego, la barra de abajo ni Guías. Era un retroceso de la 0.9.5, la versión que empezó a cambiar los nombres por «Personaje N».
   - Fallaba si el personaje no estaba en la lista de tu cuenta: sin clave, sin el permiso «characters», o creado o renombrado después.
   - En ese caso salía el nombre tal cual; ahora sale «tu personaje».
2. **Modo para retransmitir:** el desplegable «Comparar» de Personajes enseñaba los nombres de verdad. Ahora también sale «Personaje N»; por dentro se sigue comparando con el de verdad.
3. **Favoritos de eventos:** si la wiki intercambiaba dos de sitio, se quedaban cambiados, y al quitar uno se iba el otro. Ahora se calcula a dónde va cada uno y se cambian todos a la vez; lo mismo cuando la wiki mete una fase y se corren varios.
4. **La descarga de la enciclopedia ya no se atasca con una página mala.** Antes, una página que no era una lista se guardaba (por ejemplo, la de un proxy o antivirus, o una cortada) y cada reintento fallaba igual durante 24 h. Ahora:
   - solo se guarda lo que es una lista;
   - una guardada que no se lee bien se pide otra vez.
5. **Si entre dos intentos de descarga hay un parche del juego, se empieza de cero.** El total de páginas cambia, y antes se perdían los objetos nuevos hasta la siguiente actualización. Ahora la primera página siempre se pide de nuevo para comprobarlo.
6. Cada ventana de la clave que se cerraba se quedaba en memoria (por el aviso al lector de pantalla). Ahora se suelta al cerrarla.
7. **Cambiar los nombres en el modo para retransmitir es rápido aunque tengas muchos personajes.** Antes, con más de 15, Oro → Qué vender podía trabarse. Ahora es una sola expresión para todos, compilada y guardada: 2.000 textos con 60 personajes en menos de un segundo y medio.

### Accesibilidad (8)
8. **El selector de colores de Ajustes** (temas y acentos) se presenta al lector de pantalla como botones, y dice cuál está elegido. Antes solo se veía por el borde.

### Además
- **README al día**, con todo lo de la 0.9.x: «Tu plan de hoy», Ctrl+K, la ayuda para quien empieza, el modo para retransmitir, la accesibilidad y la descarga que se retoma. Es lo primero que se ve en la página de la versión. No se cuenta como mejora de la app.

## Lo que queda
- El panel del juego sigue siendo solo de ratón. Todo lo que hace está también en la ventana.
- No se probó con Narrador ni NVDA de verdad, sino leyendo lo que estos reciben.

## Pruebas
- **670 pruebas, todas pasan. 4 son nuevas:**
  - dos favoritos que se intercambian (y quitar uno después);
  - una fase nueva que corre varios;
  - el nombre del personaje al retransmitir con y sin lista;
  - rapidez con 60 personajes.
- **Arnés `desc097`, descarga real cortada y retomada** con el cambio del total de páginas:
  - el primer intento se cortó a los 25 s con 65 páginas;
  - el segundo reutilizó 64 (la primera se pide siempre de nuevo);
  - terminó con 74,527 objetos, 15,437 recetas y 8,361 logros, sin repetidos, y la carpeta temporal se borró.
- **Arnés `plan095` con tu cuenta y el modo para retransmitir:**
  - ningún nombre de personaje visible en Inicio, Cuenta, Personajes, Oro ni Qué vender;
  - Tequatl desde Ctrl+K con filtros que lo escondían;
  - el asistente respeta tu elección.

  Tus archivos se restauran después.
