# Alfa Wars 0.9.17 · Hoy y Personajes, más claros

Foco: las tres pestañas que más se abren (Inicio, Hoy y Personajes), para quien empieza y para quien juega mucho. Además:
- **una revisión independiente de lo que cambié en la 0.9.16,** para no repetir lo de meter fallos al arreglar otros;
- **otra sesión de 10 minutos medida con tu cuenta.**

Dos agentes aparte hicieron las revisiones. Cada hallazgo se comprobó en el código antes de arreglarlo.
- **Uno no se arregló porque no era cierto:** la revisión sospechaba que las listas de cofres de mapa y jefes del mundo estaban anticuadas. Comparadas con la API oficial, coinciden exactamente (19 y 15).
- **El modo para retransmitir salió limpio** en las tres pestañas: ningún nombre de personaje ni de cuenta se escapa.

**Estado: 18 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. 7 son fallos de la 0.9.16 que encontró la revisión.

## Mejoras

### Inicio, Hoy y Personajes (1–11)
1. **Sin el permiso «progression», Hoy no dice «0 de 15 hoy» con ○ en todo, como si no hubieras hecho nada.** Avisa de que a tu clave le falta el permiso y enseña las listas solo como referencia.
2. **Personajes sin los permisos «builds» o «inventories»:**
   - antes: «0 libres» en rojo, «No lleva nada puesto», «Sin build» y 13 huecos «vacíos» en «Mejorar a ascendido»;
   - ahora dice que le falta el permiso a tu clave y esconde lo que no se puede saber.
3. **La Bóveda del Brujo dice «¡Reclámala!» en las tareas hechas pero sin cobrar.** Inicio dice «¡reclama el cofre en el juego!» si la meta diaria está hecha. Antes se veían igual que las ya cobradas.
4. **Los modos de la Bóveda salen como en el juego en español: JcE, JcJ y McM** (antes PvE, PvP, WvW). Debajo hay una línea que explica qué es la aclamación astral.
5. **Sin el permiso «wallet», la tienda de la Bóveda no dice «Tienes 0 de aclamación».**
6. **Hoy ya no se rehace cada 20 segundos:** solo cuando cambia algo o pasa un minuto del reinicio. Antes la tienda parpadeaba («Consultando precios…»), la página podía saltar y con el teclado se perdía el sitio.
7. **La artesanía diaria lleva una línea que explica qué es.** El plan del día solo la sugiere si algún personaje tiene un oficio a nivel 400 o más.
8. **Comparar personajes:**
   - dice de quién es cada cifra («A frente a B»);
   - si uno no es nivel 80, avisa de que la diferencia sale mayor (sus atributos base son otros).
9. **La lista de personajes solo dice «agonía» si tiene algo.** La pista de los fractales («hace falta 150+») solo sale a nivel 80.
10. **Hoy llama igual a los cofres en la cifra y en la tarjeta:** «Cofres de mapa».
11. **El botón ✕ de un pendiente tiene nombre para el lector de pantalla** («Borrar pendiente: …»).

### Lo que encontró la revisión de la 0.9.16 (12–18)
12. **F5 ya no deja el aviso «la lectura sigue en marcha»** cuando la cuenta ya se había leído y solo faltaban precios o vendedores. Antes se quedaba hasta la siguiente lectura y el pie salía en rojo.
13. **Sin icono junto al reloj, los avisos de eventos ya no salen dos veces,** ni uno de ellos con los minutos viejos. El «Panel oculto» ya no sale a destiempo, y «Alfa Wars sigue abierto» dice que salgas desde el menú del panel.
14. **Sin «¡Conseguiste…!» falsos tras cambiar de clave,** tampoco si fallan dos lecturas seguidas. Una lectura rellenada con otra que estaba a medias ya no cuenta como completa.
15. **Si actualizas desde la 0.9.15 y cambias de cuenta,** los días de la cuenta anterior se apuntan a ella. Antes se tomaban como de la nueva y el oro comparaba dos cuentas.
16. **Un aspecto o mini que ya tienes y solo falta equipar o usar también va primero** en las colecciones de N de M. El arreglo de la 0.9.16 se quedó a medias.
17. **Tus ajustes se guardan siempre desde el hilo de la ventana.** Antes, a la vez que el panel, podía fallar el guardado.
18. **El coste de la ficha de un objeto es el de la última vez que lo abriste** (pasando rápido X → Y → X).

## Sesión de 10 minutos (con tu cuenta, como al arrancar con Windows)
Medida con la 0.9.16, antes de estos cambios. Tus archivos se restauraron después.

| minuto | RAM | memoria privada | CPU en ese minuto | manejadores |
|---|---|---|---|---|
| 1 | 74 MB | 178 MB | 3,1 s (arranque) | 998 |
| 5 | 105 MB | 182 MB | 0,3 s | 867 |
| 10 | 116 MB | 184 MB | 0,2 s | 916 |

- **La memoria privada se queda plana** (178–184 MB, algo menos que en la 0.9.10). Los manejadores y los hilos vuelven a su nivel tras cada lectura: no hay fugas.
- **La RAM visible sube algo más que en la 0.9.10** (116 MB frente a 98 MB a los 10 minutos). Es memoria que Windows le deja y no se pierde, pero lo dejo anotado.
- **La CPU en reposo, casi nada.**

## Lo que queda
- **Las incursiones se agrupan por zona** (p. ej. «Espesura Abandonada»), no por «Ala 1…8». No pude confirmar los nombres oficiales en español de cada ala y no los invento.
- **La lista de personajes no tiene buscador.** Con 60 o más personajes se hace larga.
- **Las builds del retornado** pueden salir sin habilidades (dependen de su leyenda).
- **«Terminar» la exploración** no se usa en ningún sitio: el arreglo de la 0.9.16 para ese caso no hacía nada, pero tampoco daño.
- Nada de esto se probó jugando.

## Pruebas
- **708 pruebas, todas pasan. 5 son nuevas:**
  - los modos de la Bóveda en español (4 casos);
  - cambiar de cuenta con un historial de antes no mezcla las cuentas.
