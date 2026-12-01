# Alfa Wars 0.9.14 · Tus datos, a salvo; y rutas que usan lo que ya tienes

Foco: dos partes que aún no tenían su propia revisión.
- **Cómo se guardan tus datos y ajustes:** guardado seguro, copias, restaurar, perfiles, atajos y tu clave.
- **Las rutas de tus objetivos y los consejos para ganar oro**, salvo las cuentas del Bazar, que ya se revisaron en la 0.9.11.

Dos agentes aparte leyeron el código buscando fallos que un jugador notaría. Cada hallazgo se comprobó en el código antes de arreglarlo.

Lo que salió bien en la revisión:
- todo se guarda desde un solo hilo;
- tu clave no aparece en las copias, en el informe de ayuda ni en el registro;
- los atajos de teclado se sueltan al cerrar;
- en las rutas nunca se recomienda comprar algo ligado a la cuenta, y las recetas que se llaman a sí mismas no hacen bucles.

**Estado: 22 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar.
- **2 de ellas arreglan fallos que metí yo en versiones anteriores:**
  - las colecciones de N de M de la 0.9.12 se quedaban con tus cosas;
  - las runas engarzadas de la 0.9.13 contaban como ingredientes libres.
- Ninguna de las dos llegó a dar cifras de oro falsas, pero sí rutas peores.

## Mejoras

### Tus datos y ajustes (1–12)
1. **Guardado a prueba de cortes de luz.** El archivo nuevo se escribe en el disco de verdad antes de cambiarlo por el viejo. Antes, con un corte justo después, podía quedar vacío.
2. **Un archivo de solo lectura (por ejemplo, copiado de un USB) ya no impide guardar.** Antes fallaba cada guardado, en silencio, toda la sesión.
3. **Si no se pueden guardar tus ajustes, se dice abajo en la ventana.** Antes solo iba al registro y podías perder una sesión entera sin enterarte.
4. **Un archivo que otro programa tiene abierto un momento (el antivirus al arrancar) ya no se toma por dañado.** Antes se ponía encima una copia más vieja.
5. **Si al leer tus ajustes alguno no se entiende:**
   - el archivo tal cual se guarda aparte;
   - se avisa de qué ajustes eran;
   - se conserva lo que escribió una versión más nueva.

   Antes se perdía en silencio, y en dos guardados también se pisaba la copia .bak.
6. **Al recuperar un archivo dañado solo se usan las copias automáticas, por su fecha.** Antes valía cualquier .zip de la carpeta: la copia «antes de restaurar» devolvía justo lo que habías decidido cambiar.
7. **Una restauración que falla a medias cierra Alfa Wars y te dice dónde está lo de antes.** Antes seguía abierto sin guardar nada en toda la sesión.
8. **Un .zip sin nada de Alfa Wars no se toma por una copia.** Antes «se restauraba» sin cambiar nada y se cerraba.
9. **Dejar de seguir un objetivo borra también su cantidad, modo e historial.** Antes, al volver a seguirlo, pedía la cantidad y el modo de la otra vez.
10. **Las notas de tus objetivos se guardan al escribirlas.** Antes solo al salir de la caja: cerrando con Alt+F4 o desde la bandeja se perdían.
11. **El último cambio de un deslizador se guarda aunque cierres justo después.**
12. **Ordenado de lo que se guarda:**
    - «Volver a sugerir los N que marcaste como No vender» pregunta antes de borrar la lista;
    - los mapas sin nada marcado ya no se guardan: miles de entradas vacías que se reescribían cada minuto.

### Rutas de objetivos y consejos de oro (13–22)
13. **Fabricar cuesta solo lo que te falta de sus ingredientes.** Antes, con 500 de mineral de mitrilio, te decía que compraras los lingotes si eran 1 c más baratos. Luego el mineral salía en «Qué vender».
14. **Lo que solo se fabrica una vez al día por cuenta:**
    - la ruta lo dice («solo 1 al día: 30 días, o cómpralo»);
    - si te faltan varios y se vende, propone comprarlo;
    - en «Fabricar para ganar» cuenta 1.

    Vale para el trozo de mitrilio, el carrete de hilo de seda, el pegote de residuo de espíritu y el cristal de cuarzo cargado, comprobados con la API.
15. **«Qué vender» ya no sugiere vender lo que estás juntando para un objetivo.** Antes, siguiendo 250 monedas místicas, sugería vender las 120 que llevabas.
16. **Un paso de colección ya hecho ya no aparta su objeto de «Qué vender».**
17. **Si ya completaste la colección que da un objeto, la ruta busca otra forma de conseguirlo.** Antes decía «Completa…» una colección que no se repite.
18. **Las recetas de la Forja Mística que no se han comprobado lo dicen** («la Forja puede dar otra cosa: quizá necesites más intentos»). Las que dan un resultado al azar («da 0») ya no se usan.
19. **«Cómo ganar oro hoy» solo propone recetas que ya sabes hacer.**
20. **Al cambiar de clave a otra cuenta, las rutas se rehacen al momento.**
21. **Colecciones de N de M:** los pasos que se quitan ya no se quedan con tus materiales, monedas ni hojas de receta. Este fallo lo metí en la 0.9.12.
22. **Las runas, sigilos e infusiones engarzados no cuentan como ingredientes libres:** sacarlos necesita un extractor. «¿Dónde lo tengo?» los sigue enseñando. Este fallo lo metí en la 0.9.13.

## Lo que queda (no se arregló, y por qué)
- **El historial de oro al cambiar a otra cuenta:**
  - «desde ayer» puede comparar las dos cuentas durante un día;
  - los objetivos «conseguidos» no se separan por cuenta.

  Hacerlo bien necesita guardar de qué cuenta es cada día.
- **Un objeto de colección que ya tienes pero no has registrado sale como «Ya lo tienes».** En el juego hay que usarlo o equiparlo.
- **«Barato» puede elegir fabricar algo cuya disciplina no tienes,** aunque lo avisa en rojo en el paso.
- **Objetos del Bazar sin nadie que los venda cuentan 0 en el total de oro, sin aviso.**
- **Las sobras de una tanda no se comparten entre dos objetivos.**
- **El carrete de cordel elonio grueso** también es de 1 al día, pero no encontré su número de objeto en la API, así que no está en la lista.
- **Los cambios del panel hechos en PvP/McM se pierden al volver** si tienes el perfil automático (es como funciona el perfil).
- **Si otro programa coge un atajo mientras el chat del juego está abierto,** no se avisa.
- Nada de esto se probó jugando ni con cortes de luz de verdad. Se comprobó en el código y con pruebas.

## Pruebas
- **693 pruebas, todas pasan. 5 son nuevas:**
  - guardar sobre un archivo de solo lectura;
  - recuperar solo de las copias automáticas;
  - leer campo a campo conserva lo desconocido y dice lo perdido;
  - lo engarzado no es un ingrediente libre;
  - la lista de lo que se fabrica 1 vez al día.
- **Pasé las pruebas 15 veces más buscando la que falló una vez en la 0.9.13.** No volvió a fallar.
