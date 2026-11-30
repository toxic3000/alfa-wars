# Alfa Wars 0.9.0 · Lista para la 1.0: segura y sin perder nada

Foco: lo que hace falta para que la 1.0 sea de fiar.

Primero se midieron el arranque y la memoria frente a la 0.8.0 publicada. Después se hicieron dos auditorías nuevas:
- **seguridad y privacidad** (14 hallazgos, ninguno crítico);
- **compatibilidad al actualizar** desde cualquier versión vieja (14 hallazgos). Se revisó la historia de cambios de `progreso.json`: en 18 versiones nunca se renombró ni se quitó nada.

Cada hallazgo se comprobó en el código.
**Estado: 28 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar. Lo que no se hizo está al final.

## Medido con tus datos (3 arranques de 30 s cada uno)
| | 0.8.0 | 0.9.0 (antes de estos cambios) |
|---|---|---|
| Panel visible | 558–683 ms | 565–610 ms |
| RAM | 61–81 MB | 64–75 MB |
| Memoria privada | 175–178 MB | 183–196 MB |

No hay retroceso. La memoria privada sube unos 10 MB por los índices de eventos y del buscador. La lectura de la cuenta depende de la API: de 2,8 s a 10,7 s en las mismas vueltas.

## Lo más importante que se encontró
- **Tu clave de API no se filtra a ningún sitio.** Se comprobó que no aparece en el registro, el informe, las copias, los errores ni las direcciones web: solo viaja cifrada por HTTPS en la cabecera de la petición.
- **El instalador y el desinstalador borraban carpetas enteras** solo con que tuvieran un AlfaWars.exe: si guardabas el .exe suelto junto a otras cosas, se borraban.
- **Una copia de seguridad manipulada podía cambiar otros archivos de datos.** Por ejemplo, `guias/../cuenta.json` pasaba el filtro.
- **Un solo valor estropeado en tus ajustes hacía que se ignorara el archivo entero** y volvías a los ajustes de fábrica.

## Mejoras

### Pendientes de la 0.8.9 (1–6)
1. **«¡Mapa explorado!» también cuando el último punto se marca a mano**, una vez por mapa y nunca con un mapa sin puntos.
2. El panel ya no dice que las vistas «se marcan solas al llegar» (desde la 0.8.9 se marcan a mano).
3. La flecha del panel también reconoce las otras versiones de un mapa (en la 0.8.9 quedó sin cambiar ahí).
4. El botón de copiar punto de ruta del panel elige uno ya descubierto y cercano al siguiente punto.
5. «Ver mis pendientes» en vez de «pendientes del día» (no se reinician cada día).
6. **El aviso de restaurar una copia dañada dice lo que pasa**, en vez de «el archivo está en uso».

### Seguridad y privacidad (7–17)
7. **El instalador solo usa carpetas que sean solo de Alfa Wars:** con otras cosas dentro, pide otra carpeta.
8. **Desinstalar, actualizar a otra carpeta y quitar la copia «.anterior» borran solo el .exe y «contenido».** La carpeta se borra solo si queda vacía.
9. **La orden que borra el programa ya no puede romperse por el nombre de una carpeta** con comillas curvas (D’Angelo): las rutas van aparte. Además, PowerShell se lanza desde su ruta de Windows.
10. **Restaurar una copia solo acepta los archivos conocidos y guías con nombre simple**, y nada de más de 50 MB.
11. **Los iconos solo se cargan por HTTPS desde los servidores de ArenaNet**, con extensión de imagen y tamaño máximo.
12. El informe de diagnóstico ya no muestra el nombre de archivo que lleva una huella de tu clave.
13. El informe de diagnóstico cambia tu carpeta de usuario de Windows por %USERPROFILE%.
14. Al cambiar de clave también se borra la copia completa de personajes de la clave anterior.
15. Calendario .ics: el identificador de cada evento solo con caracteres seguros, y los retornos de carro sueltos escapados.
16. Exportar inventario (CSV): las comillas de un nombre se escriben bien y ya no rompen la fila.
17. Tamaño máximo para las respuestas de la API (200 MB) y de la wiki (20 MB).

### Compatibilidad y tus datos (18–28)
18. **Un valor estropeado en tus ajustes solo pierde ese valor:** se lee campo a campo y lo demás se conserva.
19. Un perfil vacío en tus ajustes se quita al cargar, en vez de hacer fallar el panel.
20. **Si algo falla al cargar tus ajustes, Alfa Wars arranca igual.** Antes podía no abrirse.
21. **Los ajustes que escriba una versión más nueva se conservan:** volver a una versión anterior y luego actualizar ya no los pierde. Además, el archivo lleva un número de formato para poder migrarlo en el futuro.
22. `cuenta.json` cambia de versión: la copia vieja no separaba lo ligado al usarlo y, sin conexión, lo volvía a contar como vendible. Se rehace desde la API.
23. Los vendedores de la wiki guardados con el formato viejo ya no se aplican: no sabían leer «10 por 1» ni quitar ofertas retiradas.
24. **Restaurar comprueba antes que los ajustes de la copia se puedan leer.** Si no, no cambia nada y lo dice. Antes se ponían igual y al arrancar se recuperaba en silencio tu copia de antes.
25. Desde que empieza a restaurar, nada de Alfa Wars escribe encima de lo restaurado, y se borran las .bak de lo de antes.
26. Limpieza automática: las 5 últimas copias «antes de restaurar», los 5 últimos archivos apartados por dañados y la lista de mapas vieja.
27. Los tipos de punto de exploración tienen su número fijo: tu progreso no puede cambiar de significado.
28. **Volver a seguir un objetivo que ya conseguiste empieza de nuevo.** Antes contaba como conseguido y no apartaba materiales.

## Lo que queda
- Las vistas marcadas antes de la 0.8.9 solo por pasar por debajo. No hay forma de saber cuáles fueron así; las novedades piden revisarlas.
- Los desafíos de héroe identificados por su orden y no por su id. Cambiarlo ahora perdería el progreso marcado.
- Ocultar el nombre de tu cuenta en el panel (para quien retransmite) y ocultar la clave mientras se pega.
- Los favoritos de eventos si la wiki cambia sus nombres internos.
- Que el instalador espere a que una versión anterior a la 0.8.7 se cierre sola, en vez de cerrarla a la fuerza.

## Pruebas
- 572 pruebas, todas pasan. 14 son nuevas:
  - borrar solo lo de Alfa Wars;
  - qué se restaura de una copia;
  - una copia dañada o que no es un .zip;
  - ajustes con un valor estropeado, un perfil vacío y campos de una versión más nueva.
- Se actualizaron dos pruebas que fijaban el comportamiento de antes: la de una carpeta con el .exe junto a otras cosas, y la del número de versión de `cuenta.json`.
- Arnés `mide090`: arranque y memoria de la 0.8.0 frente a la actual, con tus datos (restaurados después).
- Arnés `tema084`: todas las pestañas con tu cuenta, y el registro queda sin errores.
- El instalador no se ejecutó de verdad. Su borrado se comprobó con las pruebas sobre carpetas temporales.
