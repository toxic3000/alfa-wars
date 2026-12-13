# Alfa Wars 4.1: propuesta de mejoras

**De dónde sale:** de leer el código de la 4.0.0 el 13/12/2026 y de lo que quedó fuera de la 4.0. Nada de la 3.9 ni de la 4.0 se ha visto dentro del juego.

- **[Fallo]**: hoy da un resultado equivocado.
- **[Límite]**: funciona como se diseñó, pero se queda corto.
- **[Nuevo]**: no existe todavía.

## A. Saber si funciona en el juego

1. **Mandarme el resultado de la prueba guiada** [Nuevo]. La prueba (lobo → Más → Probar) tiene 18 pasos. El cambio: un botón «Copiar resultado» que copia los pasos y lo que marcaste, sin nombre ni cuenta, para pegarlo aquí. Así arreglo lo que falle sin adivinar. *(Corrección al hacerlo: «Copiar» ya existía desde la 3.8 en Ajustes → Salud. En la 4.1 el texto lleva el número y el id de cada paso y si se marcó solo, y el aviso del juego dice dónde está.)*
   *Dónde:* `PruebaGuiada` y la fila «Prueba en el juego» de Ajustes → Salud.
2. **Probar la 3.9 y la 4.0 dentro del juego** [lo haces tú, con el punto 1]. Plan que pasa solo, tamaño del cuadro, ruta tuya, «Vuelta hecha», misión entera, ruta del gremio.

## B. Lo de la 4.0, más fino

3. **Atajar con montura** [Límite]. Desde la 4.0, si llegas a una parada de más adelante, las de antes se dan por pasadas, pero solo hasta 600 m de camino. Con grifo o skyscale te saltas más que eso y la flecha te devuelve atrás. El cambio: medirlo en tiempo (unos 40 segundos de viaje a tu velocidad con esa montura) en vez de metros fijos.
   *Dónde:* `Explorador.SaltoHasta` (`maxMetros = 600`) y `Llegar.Velocidad`.
4. **Ver una ruta antes de seguirla** [Nuevo]. Cuando alguien del gremio te pasa un `.alfaruta`, solo ves su nombre, sus minutos y cuántas paradas tiene. El cambio: un dibujo pequeño del mapa con las paradas numeradas en «Tus rutas».
   *Dónde:* `VentanaMisRutas`.
5. **Notas en las paradas** [Nuevo]. Para un puzle de salto o el camino a un jefe, la flecha no basta («salta desde la roca», «usa el grifo aquí»). El cambio: al grabar, escribir una nota en una parada. La nota sale en el cuadro del juego al llegar y viaja en el archivo (limpia y de 80 letras como mucho, como el nombre).
   *Dónde:* `MisRutas` (formato `alfawars-ruta` versión 2; los archivos de la versión 1 se siguen abriendo).

## C. Que llegue más lejos (lo que quedó fuera de la 4.0)

6. **Rutas que aprovechan los puntos de ruta** [Límite]. El orden de un mapa va en línea recta y a pie. Contar los puntos de ruta que ya tienes ahorra vueltas en mapas grandes; lo mismo al pasar de un mapa a otro en una misión.
   *Dónde:* `Mapas.Ordenar` y `Explorador.OrdenParadas`.
7. **Lo que de verdad vale una sesión** [Límite]. Las monedas de mapa y lo ligado a la cuenta suman 0 al oro por hora. El valor de cada moneda ya se calcula en Oro; saldría aparte, como «estimado».
   *Dónde:* `Sesiones` y `Analisis.ValorMonedas`.
8. **Más metaeventos para tu meta** [Límite]. Solo se conocen 3 materiales y los cofres de 4 mapas, todos de Heart of Thorns. Es lo que pone delante el evento «para tu meta».
   *Dónde:* `MetasDeMapa`.
9. **Más eventos con su sitio exacto** [Límite]. 24 eventos llevan hasta su sitio (no 25: una de las claves del archivo es la fuente); los demás, a su punto de ruta.
   *Dónde:* `eventos-sitios.json` (se puede publicar sin versión nueva).
10. **Misiones sin sitio** [Límite]. 54 de 586 misiones no tienen ningún sitio en la wiki y la flecha no sabe adónde ir. El cambio: llevar al menos al mapa donde empieza, con su punto de ruta.
    *Dónde:* `misiones.json` y `Explorador.IniciarMision`.
11. **Revisión automática de los datos** [Nuevo]. Que GitHub compare cada semana los datos con la API y la wiki y avise de lo que cambió.

## Orden recomendado

- **4.1:** 1, 2, 3, 4, 5, 6, 7 y 9.
- **Después:** 8, 10 y 11.

El 2 depende de ti: si puedes jugar un rato con la prueba guiada, la 4.1 puede arreglar lo que salga. Si no, se publica sin él y queda para la siguiente.

## Lo que no metería

- **Un servidor para compartir rutas entre todos:** pasar archivos por Discord ya funciona y no guarda nada de nadie.
- **Más pestañas.**
