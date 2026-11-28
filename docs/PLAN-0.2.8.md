# Alfa Wars 0.2.8 · Personajes y equipo

Foco: ver a fondo cada personaje (equipo, estadísticas, build y plantillas), con los permisos «characters» y «builds» de la API que antes no se usaban.
**Estado: las 100 hechas y probadas con una cuenta real de 8 personajes.** Lo que se dejó fuera a propósito está al final.

## Lista de personajes
1. Nueva pestaña «Personajes»
2. Ordenados: primero el que estás jugando, luego por horas
3. 📍 marca el personaje que juegas ahora
4. Color de su profesión
5. Su especialización de élite (Augurador, Justiciero…)
6. Nivel
7. Horas jugadas
8. Resistencia a la agonía en la lista
9. Huecos libres en la lista
10. Total de horas de la cuenta
11. Total de muertes
12. Botón «Actualizar personajes»

## Cabecera de la ficha
13. Nombre en grande
14. Profesión y especialización de élite
15. Raza
16. Título que lleva puesto
17. Fecha de creación
18. Antigüedad en años
19. Gremio con su etiqueta (p. ej. Lajauria [DOG])
20. Los gremios se guardan en el PC (no se piden cada vez)
21. «Jugando ahora»
22. Borde del color de la profesión

## Cifras rápidas
23. Resistencia a la agonía total
24. Recordatorio de los 150 que piden los fractales altos
25. Piezas ascendidas o mejores (de 13: armadura, abalorios y arma)
26. Legendarias contadas aparte
27. Horas
28. Muertes
29. Huecos libres en las bolsas
30. En rojo si quedan menos de 10
31. Oficios activos
32. Nivel de cada oficio activo

## Equipo puesto
33. Lo que lleva en la plantilla de equipo activa
34. Nombre de la plantilla
35. Ranuras en orden lógico (armadura, espalda, abalorios, armas…)
36. Icono de cada pieza
37. Color de su rareza
38. Ranura en español
39. Prefijo de estadísticas (de berserker, celestial…)
40. Prefijo del propio objeto cuando no es seleccionable
41. Runas
42. Sellos
43. Joyas de los abalorios
44. Cuántas infusiones lleva
45. Marca de las piezas de la armería legendaria
46. Armas del juego B
47. Reliquia
48. Herramientas de recolección y sus glifos
49. Caña de pescar
50. Equipo acuático
51. Clic en una pieza abre su ficha en la Enciclopedia
52. Las piezas de otras plantillas no se mezclan

## Estadísticas del equipo
53. Suma de atributos de lo que lleva puesto
54. Barras para compararlos de un vistazo
55. Ordenadas de mayor a menor
56. Nombres en español (Potencia, Ferocidad, Pericia…)
57. Incluye las infusiones
58. Unifica nombres antiguos de la API (CritDamage → Ferocidad)
59. Nota clara de lo que no incluye (runas, rasgos, comida)
60. Resistencia a la agonía calculada con las infusiones

## Build
61. Build de la plantilla activa
62. Nombre de la plantilla
63. Sus 3 especializaciones con icono
64. Rasgos elegidos con icono
65. Nombre de cada rasgo
66. Al pasar el ratón, la descripción del rasgo
67. Habilidades (curación, utilidades y élite) con icono
68. Al pasar el ratón, de qué tipo es cada una
69. Copiar la build como texto (para compartirla)
70. El texto incluye el equipo por prefijos
71. Detecta la especialización de élite
72. Todas sus plantillas de build
73. La activa marcada con ▶
74. Las vacías marcadas como «(vacía)»
75. Todo en español

## Plantillas de equipo
76. Lista de plantillas de equipo
77. La activa marcada
78. Cuántas piezas tiene cada una

## Mejorar a ascendido
79. Ranuras que aún no son ascendidas ni legendarias
80. Rareza que tiene ahora cada una
81. «Todo ascendido o legendario ✔» cuando ya está
82. Consejo para seguir la pieza como objetivo y tener su ruta

## Comparar personajes
83. Elegir con qué personaje comparar
84. Atributos de los dos lado a lado
85. Diferencia en positivo o negativo
86. Resistencia a la agonía primero
87. Horas jugadas
88. Recuerda con quién comparabas

## Datos y conexión con el resto
89. Lectura completa de cada personaje (equipo, bolsas, plantillas, oficios, gremio, título)
90. Tolera piezas sin ranura (las guardadas en la armería)
91. Caché de 5 minutos
92. Detalles de objetos pedidos por lotes de 150
93. Nombres e iconos (objetos, prefijos, especializaciones, rasgos, habilidades, títulos) guardados 14 días en el PC
94. Todo pedido en español
95. Errores al registro
96. Cuenta: clic en un personaje abre su ficha
97. Inicio: tesela «Personajes»
98. Panel del juego: clic en el nombre del personaje abre su ficha
99. Probado con una cuenta real de 8 personajes
100. Versión 0.2.8 publicada en GitHub con su instalador

## Fuera a propósito (para otra versión)
- Código de build para el chat del juego: su formato necesita la paleta de habilidades de cada profesión; mejor hacerlo bien aparte.
- Atributos totales en combate: la API da runas, rasgos y comida como texto, no como números.
