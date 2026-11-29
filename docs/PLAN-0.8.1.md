# Alfa Wars 0.8.1 · Oro y tus objetivos, también en pantalla pequeña

Foco: seguir lo de la 0.8.0 en las pantallas que no se revisaron entonces: todas las secciones de Oro, Mis objetivos con rutas reales y el panel del juego en su ancho mínimo, con la ventana mínima (1000 × 620) al 100 % y al 130 %.
**Estado: 12 mejoras, todas hechas.**

## Lo que se encontró
1. **La barra de secciones de Oro se cortaba**: «Precios que vigilas» y «Gemas y monedas» quedaban fuera en la ventana mínima al 130 % (el mismo fallo que las pestañas en la 0.8.0).
2. **Mis objetivos, al 130 % en la ventana mínima, no se podía usar**: el nombre del objetivo y las rutas se cortaban («Crepúscul…», «Lo más bara…») y los pasos y la lista de compras no se veían. Con poca altura, «Legendarias más cercanas» tapaba además la lista de lo que sigues.
3. Los modos de ruta y los filtros de pasos podían cortarse igual; la línea de estado de abajo también.
4. Sin compras ni ventas en 90 días, «Tus órdenes e historial» enseñaba tres tarjetas a «0 c» y dos listas vacías.
5. El panel del juego a 280 px y al 130 % se ve bien (tras el arreglo de la 0.8.0 ya no deja hueco sin guía).

## Mejoras
1. **Las secciones de Oro pasan a otra fila** si no caben.
2. Los modos de ruta («Lo más barato», «Fabricar todo», «Comprar todo»), también.
3. Los filtros de pasos («Todos», «Comprar», «Vendedores», «Fabricar», «Colecciones»), también.
4. La línea de estado de abajo, también (los avisos largos ya no se pierden).
5. **Historial del Bazar vacío: un mensaje** («No has comprado ni vendido nada en el Bazar en los últimos 90 días…») con por dónde empezar.
6. **Mis objetivos en pantalla estrecha: la columna izquierda se estrecha** (de 320 a 250).
7. **Los botones (En el panel, Dejar de seguir, Cantidad) van encima del título** cuando no caben al lado: el nombre y las rutas se leen enteros.
8. **Pasos y lista de compras uno debajo del otro** cuando no caben en dos columnas.
9. Con poca altura, «Legendarias más cercanas» se oculta (si sigues algo) para que se vea tu lista.
10. Con poca altura, las patitas de avance (decorativas) se ocultan.
11. **Con poca altura, la ruta se desplaza entera** y los pasos y la lista de compras mantienen una altura fija, cada uno con su barra.
12. Novedades de esta versión en Inicio.

En tamaño normal (1360 × 900, 100 %) Mis objetivos queda exactamente igual que antes.

## Pruebas
- 463 pruebas, todas pasan (esta versión es de colocación en pantalla; se comprobó con capturas).
- Arnés `oro081`: las siete secciones de Oro al 130 % en la ventana mínima, sin textos cortados fuera de la cabecera.
- Arnés `obj074`: Crepúsculo, Aurora y una infusión conseguida al 130 % en la ventana mínima y a 1360 × 900.
- Arnés `panel068`: el panel a 280 px y al 130 %.
