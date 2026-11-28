# Alfa Wars 0.2.7 · Oro y Bazar

Estado real de las 100 mejoras propuestas: ✔ hecha · ◐ a medias · ✗ no hecha (con el motivo).
**Resumen: 74 hechas, 9 a medias, 15 no hechas y 2 que ya existían.**

## Valor de lo que tienes
1. ✔ Valor total de la cuenta (oro + objetos)
2. ✔ Valor por lugar (personajes, banco, almacén, compartido)
3. ✔ Valor si vendes ya y si lo pones a la venta
4. ✔ Ya descontada la comisión del 15 %
5. ✔ Los 20 objetos más valiosos
6. ✔ Ligados y sin precio excluidos, con aviso de cuántos
7. ◐ Valor día a día: lista de los últimos días (sin gráfico)
8. ✔ Cambio de la semana (se calcula desde el segundo día)
9. ✔ Almacén de materiales por categoría
10. ✔ Lo que te sobra frente a tus objetivos
11. — Ya existía: lo que falta para tus objetivos, en Mis objetivos
12. ✔ Oro y objetos por recoger en el Bazar
13. ✔ Valor estimado de tus monedas (sin karma: ver 73)
14. ✔ Exportar el inventario valorado a CSV

## Qué hacer con cada objeto
15. ◐ «¿Vendo o guardo?» sí; «reciclar» no (ver 16)
16. ✗ Valor de reciclar: ni la API ni la wiki lo dan de forma fiable
17. ✗ Reciclar contra vender: depende de 16
18. ✗ Basura para el mercader: el precio de mercader no está en la enciclopedia
19. ◐ Refinar a algo más caro: sale en «Fabricar → Con lo que ya tienes»
20. ✗ Valor esperado de bolsas y botines: no hay datos de lo que sueltan
21. ✗ Qué dar a la Forja: las recetas de la Forja con azar no tienen probabilidades
22. ✔ No sugiere vender lo que piden tus objetivos
23. ✔ Lista «Qué vender», ordenada por valor
24. ✔ Copiar el nombre para buscarlo en el Bazar
25. ✔ Agrupado por personaje o lugar
26. ✔ Objetos repartidos entre varios personajes
27. ✔ Huecos que liberas en bolsas y banco
28. ✔ «No vender» para que no te lo vuelva a sugerir
29. ✔ Recuerda lo que marcaste (y se puede deshacer)
30. ✔ «Si vendes esto, ganas ~X»

## Fabricar para ganar oro
31. ✔ Beneficio de cada receta (venta − 15 % − ingredientes)
32. ✔ Solo las que tus personajes pueden hacer
33. ✔ Las 60 más rentables ahora
34. ✗ Beneficio por hora: no hay forma fiable de medir el tiempo
35. ✔ Las que puedes hacer con lo que ya tienes
36. ✔ Coste de oportunidad: si te conviene más vender los materiales
37. ◐ Aviso de poca salida por demanda y diferencia de precios (la API no da el volumen de ventas)
38. ✗ Artesanía diaria: esas piezas están ligadas a la cuenta y no tienen precio
39. ◐ Recetas que aún no puedes hacer (sin el coste de aprenderlas)
40. ✔ Lista de compras de la receta (al seguirla como objetivo)
41. ✔ Seguir una receta rentable como objetivo
42. ✔ Refinados incluidos (lingotes, tablones, telas…)
43. ✗ Forja con beneficio esperado: sin probabilidades
44. ✗ Coste de subir una disciplina: queda para otra versión
45. ✗ Ruta para subir una disciplina: queda para otra versión
46. ✗ Aviso si depende de un solo vendedor: queda para otra versión
47. ✔ Beneficio mínimo configurable
48. ✔ Precios actualizados al abrir la vista

## Bazar en vivo
49. ✔ Precio de compra y venta en la ficha de cada objeto
50. ✔ Margen de reventa
51. ✔ Cuántos piden y cuántos ofrecen
52. ✔ Profundidad del mercado (las 3 órdenes más cercanas a cada lado)
53. ✔ Tus órdenes de compra, con aviso si te superaron
54. ✔ Tus ventas, con aviso si alguien vende más barato
55. ✔ Aviso en el panel cuando te superan
56. ✔ Lo que compraste en 90 días
57. ✔ Lo que vendiste en 90 días
58. ✔ Balance real (ventas sin el 15 % − compras)
59. ✔ Lo que más compras y más vendes
60. ✔ Lista de precios vigilados
61. ✔ Aviso cuando baja de tu precio
62. ✔ Aviso cuando te pagan más de tu precio
63. ◐ Historia del precio: guardada a diario; se ve la media y el cambio, sin gráfico
64. ✔ Precio medio de la semana
65. ✔ Subidas o bajadas fuertes desde ayer (más del 15 %)
66. ◐ Comisión del 15 % aplicada en todos los cálculos (sin calculadora aparte)

## Gemas y monedas
67. ✔ Gemas → oro en vivo (400 y 2.000 gemas)
68. ✔ Oro → gemas en vivo
69. ✔ Cuántas gemas te da tu oro
70. ◐ Precio de la gema día a día (lista, sin gráfico)
71. ✔ Aviso cuando la gema baja de tu precio
72. ✗ Precios de la tienda de gemas: no hay API pública
73. ✔ Equivalencia de monedas en oro (estimada; sin karma, porque sus datos en la wiki no cuadran)
74. ✔ La mejor forma conocida de gastar cada moneda
75. ✔ Monedas que te sobran (no las pide ningún objetivo)
76. — Ya existía: monedas que piden tus objetivos, en Mis objetivos

## Integración
77. ✔ Pestaña «Oro» con 6 secciones
78. ◐ Inicio muestra el valor de la cuenta (el cambio semanal está en Oro)
79. ◐ La ficha muestra margen, oferta, demanda y profundidad (la historia está en «Precios que vigilas»)
80. ✔ Mis objetivos: si vendiendo lo que sobra te alcanzaría
81. ✔ Lista de compras: precio con órdenes de compra
82. ✔ Cuánto ahorras con órdenes frente a comprar ya
83. ✔ Panel: avisos de órdenes superadas
84. ✗ Panel: valor de lo recogido en la sesión (queda para otra versión)
85. ✔ Panel: oro ganado en la sesión
86. ✔ Hoy: oro de la sesión
87. ✔ Cuenta: lo que lleva cada personaje
88. ✗ Enciclopedia: filtro «se vende caro» (pediría precios de 28.000 objetos)
89. ✗ Enciclopedia: filtro «fabricar con beneficio» (queda para otra versión)
90. ✔ Atajo Ctrl + Alt + G

## Técnico
91. ✔ Hora de los precios visible
92. ✔ Precios por lotes de 200
93. ✔ Historial de valor, gemas y precios guardado en tu PC
94. ✔ Como mucho 4 consultas a la vez
95. ✔ Fabricar y precios vigilados funcionan sin API key
96. ✔ Aviso claro si la API key no tiene el permiso «tradingpost»
97. ✔ Errores del Bazar en el registro
98. ✔ Probado con una cuenta real
99. ✔ Capturas de cada sección
100. ✔ Publicada en GitHub con su instalador
