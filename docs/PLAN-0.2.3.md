# Alfa Wars 0.2.3 · 100 mejoras en Rutas y objetivos

Esta versión se centra en una sola cosa: que la ruta para conseguir cualquier objeto sea **completa, barata y fácil de seguir**.

## Datos que faltaban (la API oficial no los publica)
1. Recetas de la Forja Mística sacadas de la wiki oficial de GW2 (miles, en vez de 23 a mano)
2. Los dones de cada legendaria (Don del Amanecer, Don del Crepúsculo…) ya tienen receta
3. Vendedores: qué objeto vende cada uno y a qué precio
4. Precios en cualquier moneda (karma, laurel, magia volátil, esquirlas…)
5. Si el vendedor cobra en objetos, ese objeto entra en la ruta
6. Las recetas revisadas a mano mandan sobre las de la wiki
7. Se descartan las recetas que se usan a sí mismas
8. Herramienta `tools/extraer_wiki.py` para refrescar estos datos antes de cada versión
9. Licencia y fecha de los datos de la wiki visibles en Ajustes y en el README
10. Caché de precios del Bazar (15 minutos) para no repetir consultas
11. Los precios que faltan se piden solos y la ruta se recalcula
12. Los objetos que no se venden quedan anotados para no volver a preguntar
13. Nombres de las monedas en español en los pasos

## Generador de rutas
14. Modo «Lo más barato»
15. Modo «Fabricar todo»
16. Modo «Comprar todo»
17. Coste de fabricar calculado hasta el último material
18. Compara fabricar, comprar en el Bazar y comprar a un vendedor
19. A igual precio prefiere comprar (menos pasos)
20. Si hay varias recetas, elige la más barata
21. Las promociones de la Forja (con azar) solo se usan si salen a cuenta
22. Prefiere vendedores que cobran en oro; si no, el que puedes pagar con tu cartera
23. Recetas que dan varias unidades por vez calculadas bien
24. Se indica «da N por vez» en el paso
25. Árbol más hondo (hasta 10 niveles)
26. Memoria de costes para que calcular sea rápido
27. Protección contra ciclos al calcular costes
28. Dice qué personaje tuyo puede fabricar cada paso
29. Si no llegas al nivel, dice cuál es tu mejor nivel y en qué personaje
30. Avisa si ningún personaje tiene la disciplina
31. Tu inventario se reparte entre objetivos por prioridad (no cuenta dos veces lo mismo)
32. Las rutas se guardan en memoria y solo se recalculan cuando algo cambia
33. Los pasos del mismo material se juntan sumando cantidades
34. Pasos ordenados por fases
35. Se fabrica de lo más hondo a lo más alto
36. Fase 1: comprar en el Bazar
37. Fase 2: comprar a vendedores
38. Fase 3: conseguir en el mundo
39. Fase 4: colecciones y logros
40. Fase 5: fabricar
41. Fase 6: Forja Mística
42. Textos de paso más claros («Compra X en el Bazar», «Compra X a un vendedor»)
43. El precio del paso es el de toda la cantidad juntada
44. La lista de compras suma el mismo material de todo el árbol
45. Lo que piden los vendedores se suma por moneda
46. Recorrido del árbol con pila (rápido aunque sea muy grande)
47. Cálculo del oro que te falta por objetivo

## Mis objetivos
48. Elegir el modo de ruta de cada objetivo
49. Ver cuánto oro costaría con cada modo, para compararlos
50. Prioridad con ▲ ▼ (los de arriba usan primero tu inventario)
51. Títulos de fase en la lista de pasos
52. Cuántos pasos tiene cada fase
53. Filtro «Vendedores»
54. Los pasos sin fuente conocida salen en rojo
55. Contador de pasos sin fuente conocida
56. Total en oro: Bazar + vendedores
57. Comparación con tu oro (✔ o cuánto te falta)
58. Monedas de los vendedores comparadas con tu cartera
59. Iconos de las monedas
60. Notas personales por objetivo
61. Copiar la ruta completa por fases
62. Doble clic en un paso abre su ficha
63. Los pasos marcados a mano salen al final, en su propio grupo, para deshacerlos
64. Historial diario del avance (60 días)
65. Fecha en que empezaste a seguir el objetivo
66. Cuánto avanzaste esta semana
67. «Legendarias más cercanas»: las que menos te faltan según lo que tienes
68. Las sugerencias se calculan aparte, sin congelar la ventana
69. Clic en una sugerencia abre su ficha
70. Oro que falta en cada objetivo de la lista
71. El modo de cada objetivo se ve en la lista
72. Oro total de todos tus objetivos
73. Botones rápidos de cantidad (×1, ×10, ×250)
74. Menú contextual en los pasos: abrir ficha
75. … marcar como hecho o deshacerlo
76. … copiar el nombre para buscarlo en el Bazar
77. … copiar el código de chat
78. … buscar en la wiki (el vendedor, si el paso es de vendedor)
79. Lista de compras con casilla «ya lo compré»
80. Precio por unidad en la lista de compras
81. El último paso (el objetivo) lleva 🏁
82. Aviso 🏆 al conseguir un objetivo
83. Los objetivos conseguidos quedan anotados
84. Al conseguir el objetivo del panel, se pasa solo al siguiente

## Enciclopedia (al servicio de las rutas)
85. La ficha usa los precios del Bazar para decidir la ruta más barata
86. Coste de lo que te falta por la ruta más barata
87. Chip «Lo vende un vendedor»
88. Vendedores y precios en la ficha
89. «Se usa para»: en qué se fabrica este objeto (con enlace a su ficha)
90. Índice inverso de recetas para que «Se usa para» sea instantáneo

## Panel del juego
91. Muestra la fase del siguiente paso y cuántos quedan
92. Completa los precios después de leer la API
93. Guarda la foto diaria del historial
94. Aviso y sonido al conseguir un objetivo
95. Atajo Ctrl + Alt + H: marcar como hecho el paso del objetivo

## Ajustes
96. Repartir el inventario entre objetivos: sí o no
97. Pasar solo al siguiente objetivo: sí o no
98. Modo de ruta por defecto para objetivos nuevos
99. Información de los datos de la wiki (fecha, recetas y vendedores)
100. Atajos de teclado actualizados en Ajustes
