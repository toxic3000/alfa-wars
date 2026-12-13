# Alfa Wars 4.0: propuesta de mejoras

**De dónde sale:** de leer el código de la 3.9.0 el 12/12/2026 y de lo que quedó fuera de la 3.9. Nada se ha visto dentro del juego, tampoco la 3.9.

- **[Fallo]**: hoy da un resultado equivocado.
- **[Límite]**: funciona como se diseñó, pero se queda corto.
- **[Nuevo]**: no existe todavía.

## A. Que lo de la 3.9 funcione de verdad en el juego

1. **Probar la 3.9 dentro del juego** [Nuevo]. La prueba guiada (lobo → Más → Probar) tiene los pasos de la 3.8. Añadir los de la 3.9: el plan pasa solo a lo siguiente, el cuadro crece con la interfaz, seguir una ruta tuya, «Tu semana» tras dos partidas.
   *Dónde:* `PruebaGuiada.Pasos`.
2. **En un plan, el farmeo no avanza dentro del juego** [Fallo, visto en el código]. Las vueltas solo se cuentan con «Vuelta hecha», que está en la ventana. Si el plan lleva un farmeo, el juego nunca pasa a lo siguiente. El cambio: «Vuelta hecha» también en el cuadro del juego y, con una ruta tuya, contar la vuelta sola al volver a la salida.
   *Dónde:* `Farmeo.OtraVuelta` (solo la llama la ventana) y `Ahora.LimiteCumplido`.
3. **Una ruta tuya se queda esperando la parada que te saltaste** [Límite]. Las paradas se marcan al llegar a ellas, una detrás de otra. Si atajas, la flecha te manda de vuelta a la que pasaste de largo. El cambio: si estás más cerca de una parada posterior, saltar a esa.
   *Dónde:* `Explorador` (las paradas de tipo Destino no usan `PasarDeLargo`).
4. **«Tu semana» pierde el oro si vuelves a jugar pronto** [Fallo, visto en el código]. El oro de después se lee 5 minutos después de cerrar. Si vuelves a abrir el juego antes de esa lectura, la partida pasa al historial sin oro y la semana dice «de 2 de 3 partidas».
   *Dónde:* `Partidas.Jugando` (archiva) y `Partidas.Cuenta`.
5. **Una sola velocidad para todo** [Límite]. La 3.9 mide a qué velocidad te mueves, pero mezcla ir a pie con cada montura. El cambio: guardar una velocidad por montura y usar la de la montura que llevas.
   *Dónde:* `Velocimetro` y `Llegar` (`EstadoJugador.Montura` ya se lee).

## B. Que llegue más lejos

6. **Misiones parada a parada** [Límite]. De 586 misiones, 192 tienen 2 sitios o más en la wiki, pero la flecha solo lleva al primero; 54 no tienen ninguno. El cambio: llevar por todos sus sitios, del más cercano al siguiente, y marcar cada uno al llegar.
   *Dónde:* `Explorador.IniciarMision` («solo se usa el primero») y `misiones.json`.
7. **Rutas que aprovechan los puntos de ruta** [Límite, de la 3.9]. El orden va en línea recta y a pie; contar los puntos de ruta que ya tienes ahorra vueltas en mapas grandes.
   *Dónde:* `Mapas.Ordenar`.
8. **Lo que de verdad vale una sesión** [Límite, de la 3.9]. Las monedas de mapa y lo ligado a la cuenta suman 0 al oro por hora. El cálculo de cuánto vale cada moneda ya existe en Oro; saldría aparte, como «estimado».
   *Dónde:* `Sesiones` y `Analisis.ValorMonedas`.
9. **Más sitios de farmeo** [Límite, de la 3.9]. Hay 6 rutas para 16 materiales. Con más, «¿Qué hago ahora?» propone farmear lo de tu meta más a menudo.
   *Dónde:* `farmeo.json` (se puede publicar sin versión nueva).
10. **Más metaeventos para tu meta** [Límite, de la 3.9]. Solo se conocen 3 materiales y los cofres de 4 mapas, todos de Heart of Thorns. Desde la 3.9 esto pesa más: es lo que pone delante el evento «para tu meta».
    *Dónde:* `MetasDeMapa`.
11. **Más eventos con su sitio exacto** [Límite]. 24 eventos llevan hasta su sitio; los demás, a su punto de ruta. Además, desde la 3.9 el viaje cuenta lo que se anda desde ese punto.
    *Dónde:* `eventos-sitios.json` (sin versión nueva).
12. **Revisión automática de los datos** [Nuevo, de la 3.9]. Que GitHub compare cada semana los datos con la API y la wiki y avise de lo que cambió.

## C. Nuevo

13. **Pasarle una ruta a tu gremio** [Nuevo]. Una ruta tuya se guarda como archivo (sin tu nombre ni tu cuenta) y otro jugador de La Jauría la abre y la sigue con flechas: una vuelta de farmeo, un puzle de salto, el camino a un jefe. No necesita servidor: el archivo se pasa por Discord.
   *Dónde:* `MisRutas` (ya guarda mapa y sitios, nada personal).

## Orden recomendado

- **4.0:** 1, 2, 3, 4, 5, 6, 9 y 13.
- **Después:** 7, 8, 10, 11 y 12.

## Lo que no metería

- **Compartir alturas y sitios entre todos los jugadores con un servidor:** sigue habiendo una descarga por versión. Pasar archivos dentro del gremio (punto 13) no necesita servidor.
- **Más pestañas.**
