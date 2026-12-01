<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.3.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.3

### Rutina diaria, Mundo contra Mundo y JcJ

Las mejoras 8 a 14 del estudio de qué usan y piden los mejores jugadores de Guild Wars 2 (menos la 10, que queda para otra versión).

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## ☀ Rutina diaria (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.3.0/docs/capturas/hoy-rutina.png" width="720" alt="Rutina diaria">

**Lo que hacen hoy los jugadores que más oro sacan:** dejan personajes aparcados junto a cofres y nodos, recogen la residencia y compran a los agentes del Pacto cada día. Lo llevan con listas aparte o con módulos como Taskmaster y Where Is My PSNA. Las guías lo califican como muy rentable y muy aburrido, por eso se olvida.

**En Alfa Wars**, una tarjeta nueva en Hoy junta:
- **dónde están hoy los 6 agentes de suministros del Pacto**, con su zona y un botón para copiar su punto y pegarlo en el chat (o los 6 a la vez). Cambian a las 08:00 UTC, que sale en tu hora;
- **cuántos nodos de recolección tiene tu residencia**;
- **tu propia rutina**: alts aparcados, nodos o lo que hagas cada día. Se desmarca sola con el reinicio diario.

## ⚔ Mundo contra Mundo (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.3.0/docs/capturas/hoy-mcm.png" width="720" alt="Mundo contra Mundo">

**Lo que hacen hoy:** miran el marcador en webs como Mistwar o gw2skirmish.

**En Alfa Wars**, sin abrir nada más:
- **tu equipo** (la API lo da con tu clave; si no, lo eliges una vez) y **en qué puesto vais** esta semana por puntos de victoria;
- **la escaramuza en curso** y cuándo acaba;
- los tres equipos con sus puntos de la escaramuza, bajas y muertes;
- **cuándo se rehacen los equipos**.

## 🏆 JcJ y pilas repartidas (Cuenta)

**JcJ:** con el permiso «pvp» de tu clave, tu rango, victorias y derrotas, tu liga y división y tus **últimas 10 partidas**.

**Pilas repartidas:** lo que tienes repartido entre personajes y banco, y los materiales que caben en tu almacén. Juntarlos libera huecos sin vender nada. Lo hace también una web aparte (Dedupe-o-Tron), pero aquí ya están tus datos.

## 📋 Para jugar con otros y en directo

- **Eventos → LFG:** copia un texto corto para buscar grupo: el evento, cuándo empieza y su punto de ruta.
- **Ajustes → obs.txt:** Alfa Wars escribe un archivo de texto con tu sesión, el próximo evento y el mapa donde estás. En OBS añades una fuente «Texto» que lo lea. Respeta el modo para retransmitir.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **Tu equipo de McM no llegaba nunca de la API:** solo sale con un esquema de la API más nuevo que el que usa el resto de la app. Ahora se pide aparte. Si tu cuenta no tiene equipo asignado (pasa hasta que entras en McM), lo dice y te deja elegir uno.
- **El equipo elegido a mano no se podía cambiar:** ahora hay un botón «Cambiar de equipo», y lo elegido caduca cuando se rehacen los equipos.
- **Las tarjetas volvían a preguntar a la API cada minuto**, porque Hoy se repinta a menudo. Ahora la partida se guarda 3 minutos, la reasignación 1 hora y tu residencia y tu JcJ hasta la siguiente lectura de tu cuenta.
- **Lo que escribías en tu rutina se borraba** al repintarse Hoy.
- **Pilas repartidas:**
  - sugería juntar una pila llena con una suelta, que no libera nada. Ahora solo sale lo que libera huecos, y dice cuántos;
  - contaba cosas que quizá no se apilan, como cajas o artilugios;
  - mandaba al almacén materiales que ya lo tienen lleno.
- **JcJ:** la liga podía salir de una temporada antigua.
- **obs.txt** se quedaba con el último texto al quitar la opción. Ahora se borra.
- **Rutina:** una marca justo después del reinicio podía perderse.

## Lo que queda

- **Comparar tu equipo con la build meta (idea 10):** queda para otra versión. El código de build del juego solo trae especializaciones, rasgos y habilidades, no el equipo. Hacerlo bien pide más que una tarjeta.
- **Tu equipo de McM:** si tu cuenta no tiene equipo asignado, lo eliges tú.
- **Las ubicaciones de los agentes del Pacto** se leyeron de la wiki el 1-12-2026. Si ArenaNet cambia la rotación, hay que volver a leerlas.
- **La residencia:** la API dice qué nodos tienes, no si ya los recogiste hoy. Por eso van en tu lista.
- **El JcJ necesita el permiso «pvp»:** sin él la tarjeta lo dice y no pregunta a la API.

## Pruebas

- **730 pruebas, todas pasan. 7 son nuevas:**
  - los agentes del Pacto están donde dice la wiki el 1-12-2026, y cambian a las 08:00 UTC;
  - el código de chat del punto es el del juego;
  - la rutina se desmarca con el reinicio diario;
  - la partida de McM encuentra tu color, tu puesto y la escaramuza;
  - las pilas repartidas no cuentan lo puesto ni el equipo;
  - solo cuentan lo que se apila y libera huecos;
  - el texto para buscar grupo cabe en el chat.
- **Capturas de una cuenta real en modo retransmitir:** Hoy con la rutina y con McM, y Cuenta con las pilas y el JcJ. La cuenta de las capturas no tiene equipo de McM asignado, así que la de McM sigue un equipo elegido a mano.
- **Sin captura:** el botón LFG y obs.txt. Están probados con el código y las pruebas.
