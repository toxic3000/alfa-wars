# Alfa Wars 0.9.15 · Claro desde el primer minuto: cómo funciona con el juego

Foco: tu pregunta «si abro GW2, ¿se abre solo o cómo funciona?». Si tú no lo tenías claro, quien lo instala por primera vez tampoco.
- Un agente aparte revisó todo lo que ve alguien nuevo: el instalador, el asistente, el panel, la ayuda, Ctrl+K y el README.
- Conclusión: **la app nunca decía que es un programa aparte que GW2 no abre.** Solo lo insinuaban el instalador y el README.
- Además se arregló lo que quedó pendiente de la 0.9.14, y apareció un fallo nuevo en Hoy.

**Estado: 18 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.

## Mejoras

### Cómo funciona con el juego (1–12)
1. **El asistente tiene un cuarto paso, «Cómo funciona con el juego»:**
   - Alfa Wars es un programa aparte que GW2 no abre;
   - ábrelo antes de jugar;
   - pon GW2 en «Ventana sin bordes»;
   - Ctrl+Alt+A y Ctrl+Alt+O;
   - con la casilla «Iniciar Alfa Wars con Windows (recomendado)».

   El paso de la clave ahora empieza por «Opcional.».
2. **Al instalar por primera vez, «Iniciar con Windows» viene marcado** y dice para qué sirve («así estará listo cuando abras GW2»). En Ajustes lleva una línea que explica lo mismo y cómo salir. Si ya lo tenías instalado, se respeta lo que elegiste.
3. **Si abres Alfa Wars a mano, se abre su ventana.**
   - Antes solo salía el panelito («Esperando a Guild Wars 2…») y parecía que no se había abierto nada.
   - Al encender el PC (con «Iniciar con Windows») sigue saliendo solo el panel.
   - Para distinguirlo, el inicio con Windows lleva «/arranque». Las instalaciones de antes se corrigen solas al abrir esta versión.
4. **Ajustes → Panel del juego explica:** la «Ventana sin bordes» y cuándo se oculta solo (mapa, carga, juego detrás).
5. **Con el juego cerrado, el panel dice qué va a pasar:** «ábrelo y este panel se pondrá encima. Ctrl+Alt+O lo oculta». Se ve también en modo compacto; antes, en ese modo, el panel no decía nada.
6. **Ctrl+Alt+O cuando el panel se ocultó solo** (mapa abierto, carga, juego detrás) **ya no lo esconde para siempre.** Explica por qué no se ve. Al usarlo de verdad dice «Panel oculto: Ctrl+Alt+O lo vuelve a mostrar», y la bandeja se actualiza.
7. **Al cerrar la ventana por primera vez, avisa** de que Alfa Wars sigue abierto y de cómo salir. El menú del panel (clic derecho) tiene **«Salir de Alfa Wars»**: antes solo se podía desde la bandeja o con Mayús + ✕.
8. **Ctrl+K encuentra «Atajos de teclado del juego», «Mostrar u ocultar el panel», «Iniciar con Windows (sí / no)» y «Salir de Alfa Wars».** El botón «Glosario y atajos» se llama ahora «Glosario»: no enseñaba los atajos.
9. **La lista de atajos dice lo que faltaba:**
   - Ctrl+Alt+→ salta el punto si estás explorando;
   - los atajos no van mientras escribes en el chat del juego;
   - si alguno no funciona, lo dice el aviso del panel al arrancar.
10. **El instalador lo dice:**
    - la pantalla final: «GW2 no abre Alfa Wars: ábrelo antes de jugar (o deja «Iniciar con Windows»)», y Ctrl+Alt+O;
    - si no encuentra GW2: «su panel aparecerá encima del juego cuando abras GW2 con Alfa Wars abierto».
11. **Textos viejos corregidos:**
    - la guía de bienvenida y el README decían «Grabar punto»; el botón es «Copiar posición»;
    - el README decía «pulsa 🔑 en el panel», y el panel no tiene ese botón;
    - el README tiene ahora un apartado «Cómo funciona con el juego».
12. **El asistente se puede desplazar si la ventana es baja,** y el logo es más pequeño para que quepa entero en el tamaño normal (comprobado con capturas a 1220×780 y 1000×620).

### Lo que quedó de la 0.9.14 (13–18)
13. **En Hoy, el trozo de mitrilio ya se marca hecho.** La API lo escribe «mithrilium» y Alfa Wars buscaba «mithrillium»: nunca salía ✔ y el plan del día contaba una artesanía de más.
14. **El carrete de cordel elonio grueso también cuenta como de 1 al día** (número 46745, comprobado con la API y la wiki).
15. **Tus objetivos dicen cuántos objetos del Bazar no tiene nadie a la venta ahora,** y entonces no dan el «✔ te alcanza». Antes contaban 0 y podía decir que te alcanzaba sin ser verdad.
16. **«Barato» ya no elige fabricar algo cuya disciplina (o nivel) no tiene ningún personaje** si se puede comprar. Antes salía un paso en rojo en vez de «Compra en el Bazar».
17. **Un objeto de colección que tienes pero no has registrado sale como paso pendiente:** «Registra «X»: úsalo o equípalo un momento para que cuente». Antes salía «Ya lo tienes» y la ruta no decía qué faltaba.
18. **El historial de oro no compara dos cuentas.** Si cambias de clave a otra cuenta, los días de la anterior no cuentan para «desde ayer» ni «esta semana». No se borran.

## Lo que queda
- **Si tenías «Iniciar con Windows» con una versión anterior,** la primera vez que se abra con Windows tras actualizar puede abrirse también la ventana: el arreglo se hace en ese mismo arranque. A partir de ahí, ya no.
- **El panel no enseña los atajos en sus botones** (por ejemplo «Ctrl+Alt+H» en ✔). Están en Ajustes y en Ctrl+K.
- **Los objetivos «conseguidos» no se separan por cuenta.**
- **Nada de esto se probó instalando de verdad ni jugando.** El asistente se comprobó con capturas, con una carpeta de datos aparte (los tuyos no se tocaron). El resto, en el código y con pruebas.

## Pruebas
- **699 pruebas, todas pasan. 6 son nuevas:**
  - la marca «/arranque»;
  - Ctrl+K encuentra salir, panel, inicio con Windows y atajos (4 casos);
  - el cordel elonio está en la lista de 1 al día.
- **Capturas del asistente** a 1220×780 y 1000×620, con una carpeta de datos aparte.
- **Capturas del instalador** en su modo «/capturas», que no instala nada. En la pantalla final la casilla «Abrir Alfa Wars ahora» quedaba cortada y se acortó el texto.
- **Arranque con tu cuenta:** 97 MB, más que antes porque ahora, abierto a mano, también se abre la ventana.
