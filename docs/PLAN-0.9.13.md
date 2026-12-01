# Alfa Wars 0.9.13 · Explorar sin perderse y una enciclopedia que encuentra lo que buscas

Foco: dos partes que aún no tenían su propia revisión.
- **La exploración de mapas y las guías dentro del juego:** la flecha, las distancias, cuándo se da algo por hecho y el orden de la ruta.
- **La enciclopedia:** el buscador, los enlaces de chat, la ficha de cada objeto, «¿Dónde lo tengo?», los vendedores y Ctrl+K.

Dos agentes aparte leyeron el código buscando fallos que un jugador notaría. Cada hallazgo se comprobó en el código antes de arreglarlo.

La revisión confirmó que lo principal está bien:
- la lectura del juego (MumbleLink);
- las cuentas de la flecha y las distancias;
- las tildes, la ñ y los enlaces de chat de objetos en el buscador.

**Estado: 22 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### Exploración y guías (1–11)
1. **Tras usar un punto de ruta, o al volver a un mapa, la ruta se reordena desde donde apareces.** Antes la flecha seguía el orden viejo: a lo mejor a un kilómetro, con puntos sin hacer al lado.
2. **Un mapa que tarda en descargarse ya no te devuelve a él.**
   - Pasaba si entrabas en A y, antes de que llegaran sus puntos, te ibas a B.
   - Al llegar los de A, el panel decía «Viaja a A» estando tú en B.
3. **Las guías funcionan en cualquier versión de un mapa.** Antes, en otra versión del mismo mapa, decían «Viaja a» el mapa en el que ya estabas y el paso no se cumplía nunca.
4. **Un paso de «llegar» tiene en cuenta la altura.** En un salto de plataformas o una ciudad de varios pisos se cumplía estando debajo.
5. **Mientras exploras, la guía que no se ve no avanza.** Antes sonaba «✔ Paso completado» de una guía oculta, y su avance se guardaba.
6. **«Anterior» deja leer cualquier paso.** Al volver a un paso de logro o de objeto ya cumplido, saltaba otra vez al instante. Al empezar una guía, los ya cumplidos se siguen saltando como antes.
7. **La lista de mapas marca con 📍 el mapa en el que estás y lo elige al abrir, aunque sea otra versión.**
8. **Una lista de puntos leída a medias no se toma por el mapa entero.** Antes salía una ruta cortada y «¡explorado!» con puntos sin hacer.
9. **Si no se pueden leer los puntos de un mapa (sin conexión), se dice.** Antes ponía «Guiando…» sin hacer nada.
10. **Con todos los tipos de punto quitados, el panel dice «No hay tipos de punto elegidos».** Antes ponía «¡explorado!» con 0 / 0.
11. **Los datos que vienen con Alfa Wars ya no se leen como si fueran guías al arrancar:** unos 1,4 MB leídos para nada.

### Enciclopedia (12–22)
12. **La ficha de un objeto ya no enseña datos del que miraste antes.** Al cambiar rápido de objeto, el árbol, el coste y el mercado del anterior aparecían en la ficha del nuevo.
13. **Al activar el modo para retransmitir, la ficha abierta oculta los nombres al momento.** Antes se quedaban en «¿Dónde lo tengo?» hasta la siguiente lectura de la cuenta.
14. **Los vendedores del objeto que abres se buscan siempre.**
    - Antes se perdían si había otra búsqueda en marcha.
    - Y si ya tenías el objeto, nunca se buscaban.
15. **«¿Dónde lo tengo?» no pierde lo que escribes cuando llega una lectura de la cuenta.**
16. **Las runas, sigilos e infusiones engarzados en una pieza cuentan como tuyos:** en «¿Dónde lo tengo?», la ficha y las rutas. Salen como «(engarzado)» y no se sugiere venderlos. Antes la infusión cara de tu armadura salía como «No lo tienes».
17. **«moneda de mística» encuentra la Moneda mística.** Antes, si algo llevaba también la palabra «de», el que buscabas desaparecía.
18. **Pegar un enlace de chat que no es de un objeto (receta, aspecto, punto de ruta) ya no busca cosas sin sentido.** Además, de un texto pegado con un enlace dentro se usa el enlace.
19. **«+5» no se toma por el objeto número 5.**
20. **La ficha dice «nadie lo vende ahora» o «nadie lo pide ahora»** en vez de «0 c».
21. **Bajar por la lista con las flechas va fluido:** la ficha se abre cuando te paras. Antes se congelaba ~0,5 s en cada legendario.
22. **Ctrl+K busca al dejar de escribir y ya no se traba.** Las flechas e Intro usan lo último que escribiste.

## Lo que queda (no se arregló, y por qué)
- **Puntos de ruta y de interés que se marcan solos.**
  - Se marcan por distancia en el mapa, sin altura: en cuevas o ciudades de varios pisos se puede marcar uno pasando por encima o por debajo.
  - El radio es corto (~11 m).
  - Cambiarlo bien necesita guardar la altura de cada punto, que la API no da. Se deja para no marcar cosas de más ni de menos a ciegas.
- **Mapas con varias versiones:** los puntos se toman de la versión más antigua. No se pudo comprobar en la API qué mapas cambian de puntos entre versiones.
- **Las percepciones de dominio** salen en la ruta, pero no cuentan para el «X / Y» del mapa (el juego tampoco las cuenta).
- **«Ligado al alma»** sale como «Ligado a la cuenta».
- **Algunos costes de vendedores de la wiki** pueden guardarse en inglés si se consultaron antes de descargar los nombres en inglés.
- **Los «×n» de la lista de la enciclopedia** no se actualizan con cada lectura de la cuenta: rehacerla cada minuto te movería la lista mientras miras.
- **Nada de esto se probó jugando.** Se comprobó en el código y con pruebas.

## Pruebas
- **688 pruebas, todas pasan. 6 son nuevas:**
  - volver atrás a un logro ya hecho;
  - la altura en «llegar»;
  - la palabra de enlace en la búsqueda;
  - enlaces de chat que no son de objetos, o pegados dentro de un texto;
  - «+5»;
  - lo engarzado no se vende.
- **Una vez falló 1 prueba y no se repitió en 5 pasadas más.** No se pudo ver cuál fue; puede haber una prueba que depende del momento en que se ejecuta.
