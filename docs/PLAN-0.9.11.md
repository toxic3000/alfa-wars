# Alfa Wars 0.9.11 · Tu oro, bien contado; y sin sustos si la API falla

Foco: dos partes que aún no tenían su propia revisión.
- **Las cuentas del Bazar y del oro.** Quien juega desde hace años se fía de estas cifras para ganar oro, así que una cuenta mal hecha es lo peor que puede pasar.
- **Qué pasa cuando la API de GW2 o la red fallan:** sin internet, límite de consultas (429), mantenimiento (503), clave revocada o sin permisos.

Dos agentes aparte leyeron el código buscando fallos que un jugador notaría. Cada hallazgo se comprobó en el código antes de arreglarlo.

**Estado: 22 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Lo que no se arregló está en «Lo que queda», con el motivo.

## Mejoras

### Cifras del oro que estaban mal (1–12)
1. **El valor de tu cuenta cuenta lo que tienes en el Bazar:**
   - el oro de tus órdenes de compra;
   - lo que te darán tus ventas (el 90 %: el 5 % de publicar ya lo pagaste);
   - el oro por recoger.

   Antes, poner 500 o en órdenes de compra bajaba el valor 500 o («−500 o desde ayer»). Recoger lo vendido lo subía como si fuera oro nuevo.
2. **«Si vendes ya» cuenta como mucho lo que piden.** Antes 1.000 trofeos con 120 pedidos contaban como si se vendieran los 1.000 a la mejor oferta.
3. **Como cambia la forma de contar, «desde ayer» y «esta semana» no comparan con días contados de antes.** Es el mismo cuidado que en la 0.9.4: empiezan de nuevo, sin una subida falsa.
4. **«Esta semana» solo sale con un día de hace 7 o más.** Antes, con 2 días apuntados, enseñaba el cambio de esos 2 días como si fuera la semana.
5. **Las pérdidas se ven con su signo:**
   - el oro de la sesión en Oro salía «5 o» cuando habías perdido 5 o;
   - cualquier cantidad negativa salía mal (−58 p salía «0 c»; −1 o 23 p 45 c salía «-45 c»). Pasaba, por ejemplo, en el margen de reventa de los precios que vigilas.
6. **Reventa: los objetos que no vendieron ninguno ya no salen los primeros.**
   - Si la oferta no había cambiado, contaba como «sin datos» en vez de «0 vendidos». Puntuaba como el mejor y entraba en el plan con la cantidad máxima.
   - Ahora se quedan fuera del plan, como ya decía el texto.
   - El rótulo de «vendidos» dice que es aproximado: la oferta también baja si alguien retira lo suyo.
7. **La ficha de un objeto da la misma cuenta de reventa que el buscador de Oro:** subir 1 c tu orden y vender 1 c por debajo. Antes podía decir «+1 c por unidad» en la ficha y no salir en el buscador, o «perderías 0 c».
8. **Si la mejor orden de compra ya es la tuya, se dice «es la mejor: no la subas».** Antes el plan te decía que la superaras en 1 c.
9. **Fabricar: el beneficio de una receta que da varios dice «por cada N», no «c/u».** Era el beneficio de una fabricación entera: una receta que da 5 y deja 50 p son 10 p cada uno.
10. **Precio de 1 gema, siempre cambiando 100 o, como el aviso y el historial:**
    - el cambio empeora cuanto más cambias, y antes se miraba con todo tu oro: con mucho oro salía otro precio que el del aviso;
    - con menos oro que una gema no salía ninguno;
    - lo que te dan por todo tu oro sigue saliendo aparte.
11. **Sin conexión, los avisos de precio no saltan y no se apuntan precios guardados como de hoy.** Los precios guardados pueden ser de hasta una semana: antes un aviso podía saltar por un precio que ya no existía.
12. **Precios que vigilas, por fechas:**
    - «desde ayer» compara con el precio de ayer; antes, con el último día apuntado, aunque fuera de hace semanas;
    - la media de la semana usa los últimos 7 días; antes, los 7 últimos apuntados;
    - las cuentas usan números grandes: ya no se desbordan con los legendarios.

### Cuando la API o la red fallan (13–22)
13. **Si una parte de la API falla al abrir Alfa Wars, se rellena con tus datos guardados.**
    - Antes la primera lectura se hacía sin ellos. Un 429 en la cartera dejaba 0 de oro, el banco vacío en rutas y «¿Dónde lo tengo?», y sin avance de logros.
    - El panel decía «se usan los de antes» sin ser verdad.
    - Además, el «oro de la sesión» se fijaba en 0 y salía «+todo tu oro esta sesión» toda la sesión. Ahora nunca se fija desde una lectura en la que falló la cartera.
14. **Tu cuenta se vuelve a guardar en el PC aunque haya un aviso.**
    - «Personajes de la última vez» o un logro que ya no existe impedían guardar cuenta.json durante horas.
    - Al abrir otra vez (o sin conexión) veías datos de hace horas o días.
15. **Los puntos de logro no bajan si falla la lectura de logros.**
    - Los topes de los repetibles se pedían antes de rellenarlos con la lectura anterior: el total bajaba miles y así se guardaba.
    - Los logros que ya no existen se apuntan sin puntos y no se piden cada minuto.
16. **F5 o «Actualizar» durante una lectura ya no se pierde: se relee al acabar.**
17. **Si cambias de clave mientras se lee la cuenta, esa lectura (de la cuenta de antes) se tira y se lee la nueva.** Antes la cuenta vieja se quedaba hasta la siguiente vuelta (1 a 5 minutos).
18. **Una clave nueva no se mezcla con los datos de la cuenta anterior** si una parte falla al leerla la primera vez.
19. **En Oro, una clave revocada, el límite de consultas y el mantenimiento se dicen como son.** Antes todo era «Sin conexión… revisa tu internet».
20. **Personajes con la clave revocada dice que la clave no vale.** Antes enseñaba la copia con «la API no responde».
21. **Sin el permiso «wallet» el oro sale «—» con el motivo, no «0».** Sin «inventories», «¿Dónde lo tengo?» lo explica en vez de «No tienes nada con ese nombre».
22. **Sin el permiso «unlocks», la colección no repite 17 consultas fallidas cada minuto:** espera 2 minutos. El diagnóstico ya no culpa a la clave cuando es la red, un 429 o el mantenimiento.

## Lo que queda (no se arregló, y por qué)
- **Comisión de objetos de menos de ~20 c:** la mínima de 1 c por cada parte no se cuenta por separado. El buscador de reventas ya deja fuera lo de menos de 1 p. No se pudo comprobar cómo redondea el juego, y no se cambia a ciegas.
- **Los días del historial van por la hora de tu PC, no por el reinicio de las 00:00 UTC.** Es una decisión, no un fallo claro.
- **Sin conexión al arrancar, «actualizando…» puede tardar hasta un minuto** antes de decir «API sin respuesta».
- **Si un personaje llegara con datos que no se entienden, sus objetos podrían contarse dos veces.** Solo pasaría si la API cambiara de formato.
- **Durante un mantenimiento, la descarga de la enciclopedia reintenta mucho antes de rendirse** (unos 50 s). Termina bien al volver la API.
- **F5 durante una lectura dice «✔ Cuenta actualizada» un momento antes de tiempo.** La relectura llega unos segundos después.
- Nada de esto se probó con la API caída de verdad: se comprobó en el código y con pruebas.

## Pruebas
- **680 pruebas, todas pasan. 5 son nuevas:**
  - cantidades negativas;
  - reventas con 0 vendidos (fuera del plan) y con oferta que sube (sin datos);
  - «vender ya» como mucho lo que piden;
  - lo que tienes en el Bazar cuenta en el valor;
  - la nueva forma de contar el valor no se compara con días de antes.
- **Se ajustó una prueba de la 0.9.5:** daba por buena «esta semana» con solo 3 días.
