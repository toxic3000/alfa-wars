<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.6.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.6

### Tu plan de hoy, a tu medida

Camino de la 2.0: después de las búsquedas, los planes.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 🗒 Tu plan de hoy (Inicio)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.6.0/docs/capturas/inicio.png" width="720" alt="Tu plan de hoy">

**Antes:** el plan enseñaba 5 cosas, «Ir» solo cambiaba de pestaña y lo que no querías hacer se quedaba arriba todo el día.

**Ahora:**
- **«Tengo: sin límite · 30 min · 1 h · 2 h»**: eliges cuánto tiempo tienes y el plan escoge lo más útil que cabe. Cada cosa dice **cuánto tarda más o menos**, y arriba sale el total.
- **«Ir →» te lleva justo a esa cosa**: el logro que te falta, el evento, la tarjeta de Hoy (la Bóveda, la artesanía, tu rutina) o tu objetivo.
- **✕ «Hoy no»** la quita del plan hasta el reinicio diario. «Ver lo que quitaste hoy» la devuelve.
- **Cuenta más cosas tuyas:**
  - tu rutina diaria y tus pendientes;
  - tus eventos favoritos que empiezan en la próxima hora;
  - **la artesanía diaria sube** si tus objetivos piden lo que solo se fabrica una vez al día, y te dice cuántos días te faltan.
- Enseña hasta 7 cosas en vez de 5.

## 📅 Esta semana (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.6.0/docs/capturas/hoy-semana.png" width="720" alt="Esta semana">

Una tarjeta nueva con lo que se reinicia el lunes:
- **la Bóveda semanal frente a los días que quedan**: cuántas tareas te faltan y cuántas tocan al día;
- **las alas de incursión** que te faltan esta semana;
- **lo que tus objetivos tienen que esperar:** los días mínimos y los pasos que hay que jugar.

Antes, la Bóveda semanal solo salía en el plan el último día.

## 🎮 El plan en el panel del juego

El panel enseña **lo siguiente de tu plan** (las 2 primeras cosas). Con un clic abre Inicio. Se quita en Ajustes → Panel del juego.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **Los botones de tiempo a veces no repintaban el plan:** con el foco en ellos y las mismas tareas se quedaban dos marcados.
- **El panel enseñaba tu rutina y tus pendientes con nombres de personaje en modo retransmitir.** Ahora se ocultan, en el panel y en Inicio. Tus pendientes del panel ya tenían este fallo antes de la 1.6 y también está arreglado.
- **El panel podía congelarse un momento encima del juego:** calculaba las rutas de tus objetivos. Ahora usa solo las ya calculadas.
- **Las rutas se vaciaban desde otro hilo:** podían romper un cálculo a medias.
- **El plan desmarcaba tu rutina sin guardarlo** y la tarjeta de Hoy no se enteraba del reinicio.
- **«Esta semana»** decía la hora del reinicio un minuto antes y contaba un día de menos.
- **«Ir →» a una tarjeta de Hoy** que aún no estaba pintada no hacía nada. Ahora espera a que salga.
- **«Hoy no» en el paso de un objetivo** dejaba de valer en cuanto cambiaba una cantidad.

## Lo que queda

- **Los tiempos son aproximados:** son estimaciones por tipo de tarea (un jefe del mundo, unos 15 min; una tarea de la Bóveda, unos 5 min).
- **El plan del panel no cuenta lo que puedes vender:** ese cálculo necesita los precios del Bazar, que se piden en la ventana.

## Pruebas

- **743 pruebas, todas pasan. 3 son nuevas:**
  - con poco tiempo elige lo que cabe por orden, y la primera entra siempre;
  - tu rutina, tus pendientes y tus favoritos entran en el plan con su destino;
  - la artesanía sube si la piden tus objetivos, y cada cosa lleva a su sitio.
- **Capturas de una cuenta real en modo retransmitir:** Inicio con el plan y Hoy con «Esta semana».
