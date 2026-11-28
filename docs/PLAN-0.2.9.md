# Alfa Wars 0.2.9 · Calidad y estabilidad

Foco: antes de saltar a la 0.3.0, asentar lo construido. Pruebas automáticas, tus datos a salvo, rendimiento medido y diagnóstico para cuando algo falle.
**Estado: las 100 hechas.** Las mediciones están al final.

## Pruebas automáticas
1. Proyecto de pruebas (xUnit) dentro del repositorio
2. `construir.ps1` pasa las pruebas antes de generar el instalador y se detiene si alguna falla
3. Catálogo de prueba en memoria: las pruebas no necesitan internet ni tu cuenta
4. Las pruebas de archivos usan una carpeta temporal: nunca tocan tus datos reales
5. Prueba: una receta se descompone en sus ingredientes
6. Prueba: recetas que dan varias unidades por vez
7. Prueba: lo que ya tienes se descuenta
8. Prueba: si ya tienes el objeto, no hay pasos
9. Prueba: dos objetivos no cuentan dos veces el mismo material
10. Prueba: una receta que se usa a sí misma no cuelga el generador
11. Prueba: modo «Comprar todo» compra en el Bazar
12. Prueba: modo «Lo más barato» fabrica si sale más barato
13. Prueba: modo «Lo más barato» compra si fabricar es más caro
14. Prueba: con partes ligadas compara con lo que sí tiene precio (el caso de Amanecer)
15. Prueba: avisa si ningún personaje tiene el nivel de artesanía
16. Prueba: dice qué personaje puede fabricarlo
17. Prueba: un objeto ligado con vendedor se compra al vendedor, con su moneda
18. Prueba: un premio de colección lleva a sus pasos
19. Prueba: los pasos marcados a mano cuentan como hechos
20. Prueba: los pasos del mismo material se juntan y suman
21. Prueba: los pasos van por fases y el último es el objetivo
22. Prueba: la lista de compras suma y calcula el oro que falta
23. Prueba: 0 cobre se escribe «0 c»
24. Prueba: 57 cobre se escribe «57 c»
25. Prueba: 4.631 cobre se escribe «46 p 31 c»
26. Prueba: 83.175.000 cobre se escribe «8.317 o 50 p»
27. Prueba: la flecha apunta de frente cuando miras al objetivo
28. Prueba: la flecha apunta a la izquierda (−90°)
29. Prueba: la flecha apunta a la derecha (+90°)
30. Prueba: las distancias están en metros reales
31. Prueba: el radio de llegada depende del tipo (corazón grande, vista pequeña)
32. Prueba: el recorrido mejorado nunca es más largo que el simple (60 puntos)
33. Prueba: la comisión del 15 % del Bazar se descuenta bien
34. Prueba: una orden sin precio conocido no se marca como superada
35. Prueba: el cambio de la semana se calcula bien
36. Prueba: los ajustes se guardan y cargan aunque haya valores NaN
37. Prueba: un archivo dañado se recupera de su copia
38. Prueba: guardar no deja archivos temporales
39. Prueba: el requisito de un logro lleva su cifra y suma sus puntos
40. Prueba: los reinicios diario y semanal están en el futuro
41. Prueba: los atributos del equipo suman prefijos e infusiones y unifican nombres antiguos
42. Prueba: ranuras y atributos en español
43. 38 pruebas en total, todas en verde

## Tus datos a salvo
44. Guardado seguro: se escribe en un archivo temporal y luego se reemplaza (un corte de luz no deja el archivo a medias)
45. Copia «.bak» automática de cada archivo al guardarlo
46. Si un archivo está dañado, se recupera solo de su copia
47. El panel avisa si tuvo que recuperar algo
48. Aplicado a tus ajustes y objetivos (progreso.json)
49. Aplicado al historial de oro
50. Aplicado a los vendedores consultados
51. Aplicado a los mapas guardados
52. Aplicado a los nombres e iconos guardados
53. Aplicado a los gremios
54. Un error al guardar queda en el registro y no cierra la app
55. Copia de seguridad automática diaria
56. Se guardan las 7 últimas
57. Guardar una copia a mano (.zip)
58. Restaurar una copia (antes guarda una de lo que hay ahora)
59. Al restaurar solo se aceptan archivos conocidos (nada sale de la carpeta de datos)
60. La API key nunca va en las copias
61. Restaurar pide confirmación y cierra la app para aplicarlo
62. Fecha y número de copias en Ajustes
63. Botón para ver las copias automáticas
64. Una sola copia de Alfa Wars abierta a la vez (dos se pisarían atajos y ajustes)
65. Aviso «Alfa Wars ya está abierto» con el atajo para verlo

## Rendimiento
66. El panel aparece a los 0,5 s, sin esperar a la enciclopedia
67. La enciclopedia (75.000 objetos) se carga en segundo plano
68. Tras cargarla se devuelve a Windows la memoria temporal de la descompresión
69. Textos repetidos de la enciclopedia guardados una sola vez
70. Iconos reducidos a 64 px
71. Iconos compartidos: un mismo icono en 20 sitios ocupa memoria una vez
72. Límite de iconos en memoria
73. Tiempos de cada fase del arranque en el registro
74. Memoria usada en el registro
75. Medición de memoria y tamaño con y sin compresión del ejecutable (ver abajo)

## Diagnóstico
76. Sección «Diagnóstico» en Ajustes
77. Versión, .NET y Windows
78. Memoria en uso
79. Tiempos de arranque
80. Carpeta de datos y tamaño de cada archivo
81. Se actualiza al abrir Ajustes
82. «Probar la conexión»: responde la API de GW2 y en cuánto tiempo
83. Comprueba tu API key y dice qué permisos le faltan
84. Comprueba la wiki
85. «Copiar informe» para pedir ayuda (sin tu API key)
86. El informe lleva los últimos registros
87. El informe dice el estado de la enciclopedia, la API y el juego
88. Abrir la carpeta de datos
89. Limpiar cachés (mapas, nombres, vendedores) sin tocar tus ajustes
90. La barra de estado avisa en rojo si la API falla («sin conexión, se reintenta cada minuto»)

## Comodidad
91. Tamaño del texto de la ventana: del 85 % al 130 %
92. Se recuerda
93. Ctrl + F: buscar
94. Ctrl + 1…9: cambiar de pestaña (también con el teclado numérico)
95. F5 o Ctrl + R: actualizar tus datos
96. Atajos de la ventana listados en Ajustes
97. Confirmación antes de dejar de seguir un objetivo
98. Al dejar de seguirlo se borran sus notas y pasos marcados a mano
99. Sección «Pruebas» en el README
100. Versión 0.2.9 publicada en GitHub con su instalador

## Mediciones
| | Antes (0.2.8) | 0.2.9 |
|---|---|---|
| Panel visible | esperaba a la enciclopedia | 0,4 s |
| Enciclopedia cargada | ~0,7 s bloqueando | 0,95 s en segundo plano |
| Memoria a los 15 s | 333 MB | **238 MB** |
| Instalador | 69 MB | 157 MB |

Decisión: el ejecutable va **sin comprimir**. Comprimido pesaba 69 MB, pero al abrirse se descomprime en memoria y usaba ~94 MB más; para un programa que va abierto junto al juego, pesa más la memoria.
