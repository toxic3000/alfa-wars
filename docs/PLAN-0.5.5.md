# Alfa Wars 0.5.5 · Permisos claros y clave a salvo

Foco: cómo ve la app quien **no** tiene una clave con todos los permisos, o no tiene clave. Hasta ahora todas las pruebas en la ventana se hacían con tu cuenta, que lo tiene todo.
**Estado: 5 mejoras, todas hechas.**

## Lo que se encontró
1. **Las instrucciones pedían 4 permisos, y la app usa 8.** La ventana de la clave y el README decían «account, progression, inventories y characters». Pero desde hace varias versiones la app usa también:
   - wallet: cartera, monedas, aclamación de la Bóveda, «Termínalas comprando»;
   - unlocks: «Tu colección», recetas que conoces, armería legendaria;
   - tradingpost: órdenes, historial y entrega del Bazar;
   - builds: equipo y builds en Personajes.

   Quien siguiera las instrucciones se quedaba sin todo eso, sin saber por qué. Solo el diagnóstico de Ajustes lo decía.
2. **La ventana de la clave enseñaba la clave guardada entera.** Si la abres mientras compartes pantalla o haces stream, cualquiera podría copiarla.
3. **Sin API key**, el coste en monedas de un objetivo decía «591.990 Karma · tienes 0 (faltan 591.990)». Sin clave no se sabe lo que tienes.
4. Revisión de las 11 pestañas sin cuenta y con una cuenta vacía (todas las secciones de Oro, las 4 listas de Logros): **ningún error ni texto roto**.

## Mejoras
1. **Una sola lista de permisos**, con para qué sirve cada uno, usada en la ventana de la clave, en el diagnóstico y en la pestaña Cuenta.
2. **La ventana de la clave pide los 8 permisos** y, al probarla, dice cuáles le faltan y qué te pierdes sin cada uno.
3. **La pestaña Cuenta avisa** si a tu clave le falta algún permiso, con lo que no verás y cómo arreglarlo.
4. **La clave guardada ya no se enseña**: solo sus últimos 4 caracteres. La caja queda vacía, y «Probar y guardar» sin pegar nada comprueba la que tienes.
5. **Sin API key**, el coste en monedas dice solo lo que cuesta.

El README pide ahora los 8 permisos y explica qué falta sin cada uno.

## Pruebas
- 3 pruebas nuevas (313 en total, todas pasan): los 8 permisos con su explicación, qué falta con una clave hecha con las instrucciones antiguas, y que con todos no falta nada.
- Las 11 pestañas sin cuenta y con cuenta vacía en la ventana de verdad, buscando errores y textos rotos.
- La ventana de la clave: ya no enseña la clave.
