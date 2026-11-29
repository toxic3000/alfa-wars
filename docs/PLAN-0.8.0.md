# Alfa Wars 0.8.0 · Para ventanas pequeñas y texto grande

Foco: la app en las condiciones más difíciles de pantalla: la ventana en su tamaño mínimo (1000 × 620) al 100 % y con el texto al 130 % (Ajustes → Tamaño del texto), que es como la usa quien tiene un portátil pequeño o necesita la letra grande. Además: errores que se entienden y el orden del buscador.

Pediste 500 mejoras para esta versión. **Son 11, todas reales y medidas**: no he rellenado la cuenta.

## Cómo se midió
- Arnés `repaso080`: todas las pestañas (Oro incluida) con la cuenta real, en la ventana mínima al 100 % y al 130 %, con capturas y la lista de textos recortados con «…».
- Arnés `panel068` con el panel del juego al 130 % y 300 px de ancho.
- Arnés `busca080`: 16 búsquedas típicas en la Enciclopedia, con tiempo y primer resultado.

## Lo que se encontró
1. **Con la ventana mínima, las pestañas no cabían en una fila: Mis objetivos, Guías y Ajustes quedaban fuera de la pantalla y no se podían abrir** (también al 100 %).
2. **Al 130 %, las tarjetas de cifras se aplastaban hasta «1 h 08…», «9…», «14…»** (Hoy, Personajes, Inicio, Oro, Logros…).
3. La caja de tu cuenta de la cabecera, sin sitio, se recortaba y enseñaba **«31 o 75 p» en vez de «831 o 75 p»**.
4. En Hoy, las ofertas de la tienda de la Bóveda se cortaban con «…»; en Personajes, la línea de cada pieza de equipo (prefijo, runas, sellos, infusiones).
5. En el panel, sin guía, quedaba un hueco vacío bajo «Sin guía activa» (líneas vacías que seguían ocupando sitio).
6. Los errores de la API salían tal cual en el panel («API: API de GW2 (503): API not active») y en cinco pantallas (colección, personajes, mapas, guardar y restaurar copias) con el mensaje técnico.
7. Buscador: «infusion +1» daba primero la «Infusión de velocidad de natación +12».

## Mejoras
1. **Las pestañas pasan a una segunda fila cuando no caben**: todas se ven y se pueden abrir.
2. **Rejillas que se adaptan al ancho** (`RejillaAdaptable`): quitan columnas en vez de aplastar las tarjetas. Se usan en las 28 rejillas de la app.
3. **La caja de la cuenta se oculta si no cabe el oro entero**; nunca enseña una cifra cortada.
4. El nombre de la cuenta y su detalle se recortan con «…» (y su globo de ayuda) en vez de cortarse a secas.
5. **Las filas de dos columnas (Hoy, Oro) saltan de línea** en vez de cortarse.
6. La línea de cada pieza de equipo en Personajes salta de línea.
7. Panel sin guía, sin hueco vacío.
8. **Errores de la API en el panel, en español y en una línea**: «la clave ya no vale», «demasiadas consultas», «GW2 en mantenimiento», «sin respuesta, revisa tu conexión».
9. **Errores claros en cinco pantallas** (colección, personajes, mapas, guardar y restaurar copias): «sin conexión», «la API key no vale», «Windows no deja escribir en esa carpeta», «no queda sitio en el disco»…; el detalle técnico va al registro.
10. **Buscador: lo que coincide con palabras enteras va primero** («infusion +1» → Infusión de +1 de Resistencia a la Agonía).
11. Novedades de esta versión en Inicio.

## Resultados
| | Antes | Ahora |
|---|---|---|
| Pestañas alcanzables, ventana mínima | 8 de 11 | 11 de 11 |
| Textos cortados en Personajes al 130 % | 30 | 0 |
| Textos cortados fuera de Eventos y Logros (130 %) | 42 | 0 |

Los textos que siguen recortados son las etiquetas de la línea de tiempo de Eventos y la lista de categorías de Logros, que se recortan a propósito y tienen globo de ayuda.

El buscador tarda 3–16 ms por búsqueda (unos 136 ms si tiene que corregir una errata).

## Pruebas
- 13 pruebas nuevas (463 en total, todas pasan): columnas de la rejilla según el ancho, errores para personas, errores de la API en el panel y orden del buscador.
