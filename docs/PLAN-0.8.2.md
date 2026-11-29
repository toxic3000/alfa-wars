# Alfa Wars 0.8.2 · Enciclopedia, Logros y Guías en pantalla pequeña

Foco: terminar el repaso de pantalla pequeña (ventana mínima 1000 × 620 y texto al 130 %) con las tres páginas que faltaban, con contenido de verdad: la ficha de un objeto (Pegote de ectoplasma, Crepúsculo), el detalle de un logro (Coleccionista de basura) y la ficha de un mapa (Estepas Crestafulgurante).
**Estado: 11 mejoras, todas hechas.**

## Lo que se encontró
1. **Enciclopedia: la ficha de un objeto no se podía desplazar.** Solo se veían la cabecera y la descripción; los botones (Seguir, Wiki, Vigilar precio…), el Bazar, dónde lo tienes y cómo se consigue quedaban fuera. La lista se quedaba además con más de la mitad del ancho.
2. **Logros: las cuatro cifras de arriba ocupaban casi todo el alto y el detalle del logro se quedaba en una franja de ~80 px.**
3. **Guías: el nombre del mapa se cortaba** («Estepas Cr…») y la lista de puntos no se veía.
4. Los textos «Elige un objeto de la lista…» y «Elige un mapa…» se cortaban por los lados en vez de partirse en líneas.

## Mejoras
1. **Enciclopedia: la lista se estrecha** (de 420 a 320) cuando la ventana es estrecha.
2. **Ficha: «Bazar» y «Dónde lo tienes» uno debajo del otro** cuando no caben en dos columnas.
3. **La ficha se desplaza entera con poca altura**; «Cómo se consigue» mantiene una altura fija con su barra.
4. «Elige un objeto de la lista…» salta de línea.
5. «Elige un mapa de la lista» salta de línea.
6. **Logros: categorías y lista más estrechas** cuando la ventana es estrecha, para que el detalle se lea.
7. **Logros: con poca altura, sin las cuatro cifras de arriba** (las listas ganan el sitio).
8. Guías: la lista de mapas se estrecha (de 380 a 300).
9. **Guías: los botones van encima del nombre del mapa** cuando no caben al lado.
10. **La ficha del mapa se desplaza entera con poca altura**; la lista de puntos mantiene su barra.
11. Novedades de esta versión en Inicio.

**En el tamaño por defecto (1220 × 780) nada cambia**: comprobado que la página de la Enciclopedia mide 1170 × 619 y sigue con la lista de 420 y sin desplazamiento.

## Pruebas
- 463 pruebas, todas pasan (es una versión de colocación en pantalla; se comprobó con capturas).
- Arneses `ficha082`, `logro082` y `guia082` con la cuenta real, al 130 % en la ventana mínima y a 1220 × 780.
