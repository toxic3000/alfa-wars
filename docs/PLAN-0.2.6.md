# Alfa Wars 0.2.6 · 100 mejoras

Foco: **Logros y colecciones** (la app ya los descargaba, pero no los enseñaba) y un **instalador la mitad de pesado**.

## Pestaña Logros
1. Nueva pestaña Logros en la ventana principal
2. Puntos de logro de tu cuenta (aproximados con la API)
3. Logros completados / total
4. Colecciones completadas / total
5. Cuántos logros tienes al 75 % o más
6. Lista «★ Casi completados», ordenada por lo que te falta
7. Lista «📚 Colecciones en curso»
8. Lista «🎯 Los que sigues»
9. Los 19 grupos de logros del juego, en su orden
10. Las 360 categorías, con su icono
11. Progreso de cada categoría (hechos / total)
12. Las categorías completas se marcan en verde
13. No se cuentan diarios, semanales ni repetibles
14. Buscador de logros por nombre (sin importar tildes)
15. Filtro «Ocultar completados»
16. Filtro «Dan un objeto»
17. Icono de cada logro (o el de su categoría si no tiene)
18. Barra de avance en cada logro de la lista
19. Cifra de avance (993/1000) o ✔
20. Puntos de logro en la lista si aún no lo empezaste
21. «Colección» marcada en la lista
22. Requisito con la cifra puesta («Mata a 1.000 sierpes»)
23. Hasta 400 resultados, con aviso para afinar

## Ficha del logro
24. Grupo y categoría del logro
25. Nombre e icono grandes
26. Chip «Completado»
27. Chip «Colección»
28. Chip con sus puntos de logro
29. Chip «Repetible»
30. Chip «Oculto»
31. Aviso si falta la API key
32. Descripción del logro
33. Requisito
34. Barra y texto de avance («Llevas 993 de 1000, 99 %»)
35. Niveles del logro con sus puntos (10 → 100 → 500 → 1000)
36. «Aún no lo has empezado» cuando toca
37. Recompensas en objetos, con el color de su rareza
38. Clic en una recompensa abre su ficha
39. Recompensas en monedas
40. Recompensas de punto de maestría, con la región
41. Recompensas de título
42. «Antes necesitas»: logros previos, con ✔ si ya los tienes
43. Clic en un logro previo abre su ficha
44. Pasos de la colección con ✔ o ○
45. Icono de cada objeto que pide
46. Instrucción de cada paso
47. Clic en un paso con objeto abre su ficha
48. Contador de pasos hechos
49. Botón «Wiki», que abre la página exacta en inglés
50. Botón «Seguir como objetivo»

## Logros como objetivos
51. Seguir un logro como objetivo (igual que un objeto)
52. Su ruta son los pasos de la colección
53. Cada objeto que pide se resuelve con recetas, Bazar, vendedores o Forja
54. Los pasos ya hechos se descuentan con la API
55. Logros de contador («derrota 1000…») muestran cuánto llevas
56. El avance del objetivo es el del logro, no el de los pasos
57. Icono del logro en la lista de objetivos
58. Se reparten el inventario con los demás objetivos
59. Aparece en el panel del juego como cualquier objetivo
60. Si está completado, el botón «Seguir» se desactiva
61. En un logro no se edita la cantidad
62. En la ficha de un objeto, «Premio de “…” ›» abre el logro que lo da
63. Tesela «Logros» en Inicio

## Instalador la mitad de pesado
64. El instalador es la propia app: pasa de 131 MB a 69 MB
65. .NET va dentro una sola vez
66. El ejecutable va comprimido
67. Al llamarse «Instalar-AlfaWars.exe» se abre como asistente
68. Con `/instalar` también se abre como asistente
69. Se copia a sí mismo a la carpeta elegida
70. Saca de dentro las guías y los datos de la wiki
71. Desinstalar es la misma app (`/desinstalar`), sin una segunda copia de 70 MB
72. Al desinstalar no se cierra a sí misma
73. Cierra solo las otras copias abiertas de Alfa Wars
74. El logo del asistente sale del tema de la app
75. `/silencioso` sigue funcionando para instalar o desinstalar
76. `/capturas` sigue funcionando
77. Proyecto de instalador aparte eliminado (una cosa menos que mantener)
78. `construir.ps1` más simple: 2 pasos en vez de 3
79. Probado de verdad: instala, registra en Windows, crea accesos, arranca y se desinstala sin dejar rastro
80. Versión 0.2.6 en Programas de Windows

## Datos y robustez
81. La enciclopedia guarda grupos y categorías de logros
82. Guarda puntos y niveles de cada logro
83. Guarda iconos de los logros
84. Guarda tipo (colección o no) y marcas (repetible, oculto, diario)
85. Guarda logros previos
86. Guarda las recompensas que no son objetos
87. Guarda la descripción además del requisito
88. Índice de logros por id (búsquedas instantáneas)
89. Índice de categoría por logro
90. Si la enciclopedia guardada es de una versión anterior, se actualiza sola en segundo plano
91. Aviso en el panel mientras se actualiza
92. Nunca se lanzan dos descargas a la vez
93. Arreglado: la API manda los logros de cada categoría como objetos y la descarga se rompía
94. Lee los ids en los dos formatos de la API (número u objeto)
95. La app arranca desde código (no desde XAML) para poder ser también instalador
96. Las ventanas del asistente cierran la app al terminar
97. Los textos de requisito se limpian de etiquetas
98. Los logros sin nombre no se muestran
99. Las fichas de logros se abren desde objetos, objetivos y otros logros
100. Tamaño y posición de la nueva pestaña se recuerdan como las demás
