<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.1.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.1

### Sesión de farmeo, «en este mapa» y fractales del día

Las tres primeras mejoras del estudio de qué usan y piden los mejores jugadores de Guild Wars 2.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## ⏱ Sesión de farmeo (Oro → Sesión de farmeo)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.1.0/docs/capturas/oro-sesion.png" width="720" alt="Sesión de farmeo">

**Lo que hacen hoy los jugadores que más farmean:** miden su oro por hora con el Farming Tracker (DRF) o el Session Tracker de Blish HUD. Esos módulos **pierden la sesión si se cuelga el juego** y no cuentan el valor de tu cuenta.

**Cómo funciona en Alfa Wars:**
- Le pones nombre (opcional), empiezas, juegas y ves el **balance**: oro, objetos que han entrado y salido y monedas de la cartera. Los objetos se valoran «si vendes ya» y «si lo pones a la venta», ya sin el 15 % del Bazar.
- Ves también el **oro por hora**, en la pestaña y en el panel del juego.
- **Se guarda en tu PC**: si se cierra el juego o Alfa Wars, al volver sigue donde estaba.
- **El tiempo solo cuenta con el juego abierto**: dejarla abierta de noche no estropea el oro por hora.
- **Tu historial** guarda cada sesión con su oro por hora y marca con ★ la que más rinde, para comparar tus farmeos con tus propios números. Las tablas públicas se contradicen y caducan con cada parche.
- **Para que las cifras sean de fiar:**
  - empieza siempre con una lectura nueva y completa de tu cuenta, nunca con la guardada, que puede ser de ayer;
  - una lectura a medias o sin tus órdenes del Bazar no cuenta como pérdida: se queda la última buena;
  - mientras dura la sesión, las bolsas de los personajes se leen al día, así que depositar o vender no cuenta dos veces;
  - no compara dos cuentas si cambias de clave.

## 🗺 «En este mapa» (panel del juego)

**Lo que hacen hoy:** juntan tres módulos (Quarry, World Events y True World Completion) para saber qué les queda en el mapa donde están.

**En Alfa Wars es una caja del panel que cambia sola al entrar en un mapa**, sin inyectar nada en el juego. Te dice:
- la **próxima meta** de ese mapa («ahora» si está en marcha, «✔ ya hoy» si ya la hiciste);
- tus **desafíos de héroe** de ese mapa con el personaje que llevas, por ejemplo «12 / 15 (te faltan 3)». Hace falta que tu clave tenga los permisos «characters» y «progression»;
- lo que llevas **marcado explorando** y las **percepciones de dominio** del mapa.

En el vestíbulo de los fractales enseña los **fractales del día**. Se activa o se quita con clic derecho en el título del panel o en Ajustes.

## 🌀 Fractales de hoy (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.1.0/docs/capturas/hoy-fractales.png" width="720" alt="Fractales de hoy">

**Lo que hacen hoy:** consultan la wiki antes de entrar, porque la API no da los fractales del día.

**En Alfa Wars**, la pestaña Hoy enseña:
- los **tres T4 del día**, cada uno a su escala de nivel 4, y los **tres recomendados**;
- la **resistencia a la agonía que aconseja el juego** para cada escala y **tu nivel de fractales**, con lo que te falta para T4;
- a qué hora cambian (las 00:00 UTC, en tu hora).

Al pasar el ratón por un fractal salen las inestabilidades que **pueden** salir en él. La wiki no publica las de cada día, y Alfa Wars no se las inventa.

**De dónde salen los datos:** se leyeron de la wiki oficial el 1 de diciembre de 2026 (rotación de 15 días, escalas, inestabilidades y agonía, licencia GNU FDL). Se comprobó que el conjunto calculado para ese día es el mismo que la wiki marca como el de hoy.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró varios fallos antes de publicar, ya arreglados:
- **Sesión de farmeo:**
  - podía empezar con los datos guardados de ayer;
  - un fallo al leer tus órdenes del Bazar parecía una pérdida;
  - las bolsas llegaban hasta 5 minutos tarde, y depositar o vender contaba dos veces;
  - el tiempo con todo cerrado contaba para el oro por hora;
  - «Terminar» y «Descartar» se podían pulsar a la vez.
- **«En este mapa»:**
  - sin los permisos de la clave, la consulta de desafíos borraba los permisos guardados de la clave cada 5 minutos;
  - salía la fase de preparación de una meta como si fuera la meta;
  - con los puntos de mapa guardados por versiones antiguas salía «0 / N».

## Lo que queda

- **La caja «en este mapa» no tiene captura:** necesita el juego abierto. Se probó con el código y las pruebas, no jugando.
- **Las inestabilidades exactas de cada día:** la wiki no las publica, así que solo se dicen las que pueden salir.
- **Los datos de fractales se leyeron de la wiki el 1-12-2026.** Si ArenaNet cambia la rotación o añade un fractal, hay que volver a leerlos.
- **La sesión de farmeo depende de la API oficial,** que tarda unos minutos en reflejar el botín. No es al instante como DRF.

## Pruebas

- **716 pruebas, todas pasan. 8 son nuevas:**
  - el conjunto de fractales del día es el de la wiki;
  - los años bisiestos se cuentan igual que en la wiki;
  - la agonía por escala;
  - las inestabilidades en español;
  - lo que entra y sale en una sesión;
  - el valor sin el 15 % y sin lo ligado;
  - solo vale una lectura nueva, completa y de la misma cuenta;
  - solo cuenta el tiempo con el juego abierto.
- **Capturas con tu cuenta en modo retransmitir:** Hoy con los fractales y Oro → Sesión de farmeo.
