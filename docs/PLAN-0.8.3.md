# Alfa Wars 0.8.3 · Elige tus colores

Foco: colores e interfaz. Petición: «cambia a colores diferentes o deja una opción para cambiar el color a placer». Se hicieron las dos cosas: temas listos y un color de acento libre.
**Estado: 14 mejoras, todas hechas.** Se pidieron 1000; estas son las mejoras reales de esta versión, contadas una a una, sin rellenar.

## Lo que se encontró
1. Alfa Wars solo tenía un juego de colores (el verde de La Jauría), sin forma de cambiarlo.
2. **Los estilos comunes no podían seguir otro color**: en `Tema.xaml` pedían sus colores con `StaticResource` dentro del mismo diccionario, y WPF los fija al cargarlo. Al probar el primer tema, la pestaña activa, las casillas, las tarjetas de Inicio y el botón «Actualizar» seguían en verde aunque el resto fuera azul o morado.
3. El texto encima del acento (botón principal, ✓ de las casillas) era siempre verde muy oscuro: con un acento oscuro elegido a mano no se leería.
4. El destello del panel al completar un paso era verde fijo.

## Mejoras
1. **Ajustes → Colores**: 7 temas con vista previa (fondo, texto, acento) — Jauría, Océano, Amatista, Brasa, Carmesí y Grafito.
2. **Tema «Alto contraste»**: fondo negro, texto y bordes blancos y acento amarillo, para ver mejor.
3. **Color de acento a mano**: 10 colores listos, más «El del tema» para volver al suyo.
4. **Cualquier color escribiendo su código** (#RRGGBB); si está mal escrito se ignora.
5. **Aviso si el acento elegido cuesta de ver** sobre el fondo del tema (contraste WCAG menor de 3).
6. **El texto encima del acento se pone oscuro o blanco solo**, el que más contraste dé.
7. **Botón «Reiniciar Alfa Wars para aplicarlo»**: el tema se aplica al arrancar; el reinicio espera a que la instancia anterior se cierre.
8. **El panel del juego sigue el tema** (fondo, cabecera y línea de la Bóveda), manteniendo su transparencia.
9. **Los estilos comunes siguen el tema**: pestañas, casillas, botones, menús, listas, tarjetas y cuadros de texto (ahora con `DynamicResource`).
10. El borde de foco del teclado usa el color de acento.
11. El destello del panel al completar un paso usa el acento y el borde del tema.
12. Las vistas previas de los temas se eligen también con el teclado (Intro o Espacio) y tienen nombre para lectores de pantalla.
13. **Las 7 paletas cumplen el contraste WCAG**: texto ≥ 7 (AAA) y texto secundario ≥ 4,5 (AA) sobre el fondo y las tarjetas, y acento ≥ 3; comprobado con pruebas.
14. Novedades de esta versión en Inicio.

**Los colores con significado no cambian**: verde = hecho o «ahora», dorado = oro, rojo = aviso, y los colores de rareza, profesión y expansión son los del juego. Así un tema no confunde lo que quiere decir cada cosa.

**Lo que queda fuera**: un tema claro (fondo blanco). Hay colores pensados para fondo oscuro (rarezas, categorías de eventos, avisos ámbar) que sobre blanco no se leerían bien; hacerlo bien pide revisarlos uno a uno.

## Pruebas
- 25 pruebas nuevas (`PruebasTemas083`): contraste de cada tema, los 10 acentos en los 7 temas, código de color, tema desconocido → Jauría, el acento a mano manda, la mezcla de colores, el texto sobre el acento y que `Tema.xaml` no vuelva a usar `StaticResource` para los colores del tema.
- Arnés `tema083` con la cuenta real: capturas de Inicio, Oro, Ajustes y el panel en los 7 temas y con un acento rosa a mano.
