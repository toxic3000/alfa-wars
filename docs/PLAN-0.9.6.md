# Alfa Wars 0.9.6 · La primera vez, sin callejones

Foco: lo primero que ve alguien que instala la 1.0. Un agente aparte revisó en el código qué pasa en cada pestaña en tres casos:
- sin clave de API;
- sin la enciclopedia descargada;
- sin conexión.

No encontró ningún cierre inesperado, pero sí 11 callejones sin salida y mensajes que despistan. Se arreglaron 10; el que queda es inofensivo (ver al final). Además, al comprobarlo en la app salió un fallo de antes: las marcas del juego en los logros.

**Estado: 13 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### La primera vez (1–10)
1. **Inicio, sin enciclopedia:** el botón grande decía «🔍 Buscar un objeto» y llevaba a una página que pedía descargarla, sin botón. Ahora es «⬇ Descargar enciclopedia» y la descarga.
2. **Los nombres en inglés se descargan justo después de la enciclopedia.** Antes solo se pedían al arrancar, así que en la primera sesión no había y el buscador decía «se están descargando» para siempre. Ahora ese aviso solo sale mientras se descargan de verdad.
3. **Si la descarga falla, el error se queda a la vista** hasta el siguiente intento. Antes se borraba al minuto y no te enterabas.
4. **Si se corta la conexión durante la descarga, lo dice:** «Sin conexión o la API no responde: reintentando (2 de 5)…». Antes se quedaba unos 30 s parada sin decir nada.
5. **Oro, sin enciclopedia:**
   - «Gemas y monedas» funciona (antes se bloqueaba todo Oro);
   - el resto explica qué falta y tiene un botón para descargarla.
6. **Logros, sin clave:** se abre en la primera categoría del juego, no en «Casi completados», que sin tu cuenta sale vacía. Sin enciclopedia, dice dónde descargarla.
7. **Mis objetivos, sin enciclopedia:** ya no manda a «las legendarias más cercanas» ni a la Enciclopedia, que aún no funcionan. Dice que primero hay que descargarla y dónde.
8. **Cuenta → «Calcular el valor de tus objetos»:**
   - sin enciclopedia decía «No se pudieron consultar los precios»; ahora dice que falta la enciclopedia;
   - sin conexión, lo dice así.
9. **El asistente de bienvenida ya no tapa los botones de la ventana** (minimizar, maximizar, cerrar). Antes solo se salía con «Empezar» o Alt+F4.
10. **Guías, sin conexión:** un mapa cuyos puntos no se pudieron leer decía «no tiene nada que explorar». Ahora dice que puede ser la conexión y cómo reintentar.

### Un fallo que ya existía (11)
11. **Los logros enseñaban las marcas del juego tal cual**, por ejemplo «`<c=@reminder>`Puedes conseguir experiencia…» en la Guía de aventuras. Ahora se quitan en la lista, en la ficha y en los pasos.

### Pendientes de antes (12–13)
12. **Tus eventos favoritos siguen siendo los mismos aunque la wiki reordene los eventos de un mapa.**
    - Antes se guardaban solo por su número: si la wiki cambiaba el orden, la ☆ pasaba sin avisar a otro evento.
    - Ahora también se guarda su nombre y se vuelve a encontrar, en su mapa o en otro.
    - Los favoritos que ya tenías se apuntan con su nombre la primera vez.

    Pendiente desde la 0.9.0.
13. **El modo para retransmitir también oculta tu gremio** en Personajes. Pendiente desde la 0.9.5.

## Lo que queda
- Durante la descarga, «Volver a descargar la enciclopedia» (Ajustes) y el «Ir» del plan siguen activos. Es inofensivo: se reaprovecha la descarga en curso.
- Si la conexión se corta más de unos 30 s, la descarga empieza de cero al reintentar (unos 3 minutos). Retomarla donde se quedó es un cambio más grande.
- Lo que queda de la 0.9.0: desafíos de héroe por id, y que el instalador espere a versiones muy viejas.

## Pruebas
- **642 pruebas, todas pasan. 10 son nuevas:**
  - favoritos: los de antes, reordenados, en otro mapa, ya retirados, sin datos;
  - texto sin marcas del juego.
- **Arnés `nuevo096`** (tus archivos se restauran después):
  - sin enciclopedia y sin clave: el asistente sin tapar la barra de la ventana, el botón de Inicio, Oro con su aviso y botón, Logros, Objetivos, Enciclopedia y Cuenta;
  - con enciclopedia y sin clave: Logros en «Guía de aventuras: volumen 1» y sin marcas.

  El registro quedó sin errores.
- No se probó una descarga de verdad sin conexión: el aviso de reintento se comprobó en el código.
