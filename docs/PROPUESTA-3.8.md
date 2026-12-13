# Alfa Wars 3.8: propuesta de mejoras

**Reto:** mejorar mucho la precisión, la calidad y la experiencia.

**De dónde sale:** de leer el código de la 3.7.0 el 12/12/2026. Nada se ha probado dentro del juego para este análisis, y no se pudieron ver tus datos de uso reales.

- **[Fallo]**: comprobado en el código, hoy da un resultado equivocado.
- **[Límite]**: funciona como se diseñó, pero la cifra o la flecha es aproximada.
- **[Nuevo]**: no existe todavía.

## Lo que enseñan los modelos mentales

| Modelo | Lo que no estábamos considerando | Puntos |
|---|---|---|
| **Mapa ≠ territorio** | El mapa de la API no tiene altura. La flecha apunta bien en plano y mal en cuevas, torres y mapas de varios pisos. | 3, 4, 11, 12 |
| **Primeros principios** | «Completé el mapa» es de cada personaje; los logros son de toda la cuenta. No se puede deducir lo uno de lo otro. | 1 |
| **Inversión** (¿qué haría que lo desinstales?) | Que te mande a un sitio al que no puedes entrar, o a un jefe al que ya no llegas. | 2, 5 |
| **Margen de error** | Se enseñan cifras exactas hechas con datos aproximados, sin decir cuáles son. | 7, 8, 9, 10 |
| **Ciclo de retroalimentación** | Alfa Wars estima cuánto tardas, pero nunca mira cuánto tardaste. | 6, 18 |
| **Segundo orden** | Si el juego se actualiza, casi todos los datos incluidos se quedan viejos hasta que publiques otra versión. | 13, 14 |
| **Cuello de botella** | Lo que frena no es programar: es comprobar en el juego. Cada prueba cuesta una partida tuya. | 11, 12, 15 |
| **Regla del pico y el final** | La partida termina sin decirte qué conseguiste. | 19 |
| **Coste de oportunidad** | Los minutos de espera a un jefe se pierden. | 17 |

## A. Precisión

1. **El mapa completo, por personaje** [Fallo]. Los logros «Explorador» son de la cuenta y solo cuentan zonas. Hoy, si los tienes, **todos** tus personajes salen con el mapa al 100 %, incluidos vistas, corazones y puntos de héroe que la API dice que te faltan. El cambio: el logro solo sugiere «¿Lo tienes completo?», y lo que dice la API manda siempre.
   *Dónde:* `Explorador.Completo` y `EstaHecho`.
2. **No mandarte a mapas de expansiones que no tienes** [Fallo]. Los eventos ya lo miran; «siguiente mapa» y «¿Qué hago ahora?» no.
   *Dónde:* `Explorador.SiguienteMapa`.
3. **Altura en las flechas** [Límite]. Alfa Wars sí sabe tu altura. Puede guardar la del punto cuando lo completas y, con tu siguiente personaje, decir «está 30 m más arriba». Donde no la sepa, lo dice: «puede estar en otro piso».
4. **El último tramo de los eventos** [Límite]. De 89 eventos con punto de ruta, solo 10 tienen el sitio exacto; en los demás la flecha te deja en el punto de ruta. Añadir los metaeventos principales, y que tú puedas fijar el sitio con un clic estando allí.
5. **«¿Qué hago ahora?» cuenta el viaje** [Fallo]. Hoy puntúa más alto lo que acaba de empezar, justo a lo que es más difícil llegar, y no suma el tiempo de viaje. El cambio: favorecer lo que empieza en 3 a 8 minutos y bajar lo que ya empezó si no estás en ese mapa.
   *Dónde:* `QueHago.Ideas`.
6. **Tiempos medidos, no supuestos** [Límite]. Toda misión son 25 min y cada punto de héroe 5 min. Medir lo que tardas de verdad y usar tu media a partir de 3 veces.
7. **El farmeo no cuenta lo que compras** [Fallo]. «Lo que llevas» es lo que tienes ahora menos lo que tenías: si compras 200 en el Bazar, cuentan como farmeados y la media por vuelta sale mal; si los gastas, baja. Restar compras y esperar la lectura nueva de la API antes de cerrar la vuelta.
   *Dónde:* `Farmeo.Calcular`.
8. **Oro por hora que no engañe** [Límite]. Sale desde los 3 minutos, pero tus datos pueden llegar varios minutos tarde. Mostrarlo como «aún midiendo» hasta los 15 min, y al terminar esperar una última lectura.
9. **Vender mucho de algo, a su precio real** [Límite]. «Véndelo ya» multiplica todo por la mejor oferta, aunque esa oferta sea de 10 unidades. Para cantidades grandes, recorrer las ofertas de verdad (esa consulta ya existe en la ficha).
   *Dónde:* `PrecioBazar.NetoRapido`.
10. **De dónde sale cada cifra** [Nuevo]. Una marca pequeña e igual en toda la app: *de tu cuenta*, *medido por ti*, *de la wiki* o *estimado*, con su fecha al pasar el ratón.

## B. Calidad

11. **Grabar una partida y repetirla** [Nuevo]. Un botón guarda en tu PC, sin tu nombre ni el chat, por dónde fuiste y qué decían las flechas. Después se repite sin abrir el juego. Es lo que más acelera todo lo demás: un 👎 se convierte en algo que se puede arreglar y probar.
12. **Prueba guiada dentro del juego** [Nuevo]. La lista de `PRUEBA-JUEGO-3.5.md` sigue sin marcar. Pasarla al cuadro del juego: de una en una, con Bien / Mal, y que lo que se pueda comprobar solo se marque solo.
13. **Datos que se actualizan sin versión nueva** [Nuevo]. Solo el horario de eventos se renueva desde la wiki cada semana. Vendedores por zona, farmeo, misiones y puntos de mapa vienen dentro del programa. Descargarlos de GitHub cuando cambien, comprobados, y volver a los incluidos si algo falla.
14. **Aviso de parche del juego** [Nuevo]. Si GW2 cambió de versión desde la última comprobación, revisar los datos y decir qué puede estar viejo.
15. **Pruebas automáticas en cada cambio** [Nuevo]. Las unas 900 pruebas solo corren en tu PC. Que GitHub las ejecute en cada subida.
16. **Arreglos pequeños juntos** [Fallo]:
    - si falla una vez la lectura de categorías de materiales, todo sale como «Otros» hasta reiniciar;
    - tres consultas a la API no usan la conexión compartida con reintentos;
    - el README aún dice 3.6.

## C. Experiencia

17. **Mientras esperas** [Nuevo]. Si faltan 8 minutos para el jefe, proponer algo corto cerca: un punto de héroe, una vista, reclamar la Bóveda. Con aviso para volver a tiempo.
18. **Que aprenda mejor** [Límite]. Hoy «Otra idea» cuenta como rechazo aunque solo estés mirando, y lo de hace meses pesa igual que lo de ayer. Que lo viejo pierda peso, y separar «ahora no» de «esto no me interesa».
19. **Resumen al cerrar la partida** [Nuevo]. Qué hiciste, qué ganaste, cuánto avanzó tu meta y por dónde seguir mañana. Una tarjeta en Inicio, sin ventana emergente.
20. **«¿Atascado?»** [Nuevo]. Si llevas 2 minutos cerca del punto sin llegar, o te alejas, ofrecer otro punto de ruta, abrir la wiki de ese punto o dejarlo para el final.

## Orden recomendado

1. **Primero, los fallos:** 1, 2, 5, 7 y 16. Son cambios acotados y corrigen respuestas equivocadas.
2. **Después, la base para comprobar:** 11, 12 y 15.
3. **Luego, precisión que se nota:** 3, 4, 6, 8, 9 y 10.
4. **Al final, experiencia:** 17, 18, 19 y 20.
5. **Si la versión crece demasiado:** 13 y 14 pueden ser la 3.9, porque piden un sitio nuevo desde donde publicar datos.

## Lo que no metería

- **Más pestañas o más herramientas de oro:** la 3.5 acaba de juntar las que había.
- **Estadísticas de combate o marcadores como los de TacO:** otras herramientas ya lo hacen mejor.
- **Traducir la app:** el manual está en 10 idiomas, pero primero conviene saber quién la usa.
- **Partir el archivo grande de la ventana (3.141 líneas):** ayuda a programar, pero tú no lo notarías. Mejor poco a poco.
