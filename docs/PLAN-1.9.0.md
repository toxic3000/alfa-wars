<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.9.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.9

### Más estable: revisión de todo lo nuevo

La última parada antes de la 2.0: una revisión independiente de todo lo que se añadió de la 1.1 a la 1.8 y sus arreglos.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 🔍 Qué se revisó

Tres revisiones aparte, por zonas:
- **los datos y la API:** sesiones de farmeo, fotos de tu cuenta, cachés, fechas y permisos de la clave;
- **la interfaz:** repintados, foco, teclado, modo retransmitir y textos;
- **los propios arreglos de esta versión.** Encontró dos fallos que habían metido estos arreglos, y también están arreglados.

## 🐞 Lo que se arregló

**Fallos que se notaban:**
- **«Buscar «x» en la Enciclopedia» desde Ctrl+K volvía a abrir la búsqueda** en vez de ir a la Enciclopedia. Pasaba desde la 1.5 fuera de la Enciclopedia.
- **Hoy se rehacía entero cada minuto** (por la cuenta atrás del reinicio) y con cada lectura de tu cuenta. Perdías el foco y se cerraba el desplegable de McM. Ahora solo cambian las cifras de la cuenta atrás.
- **Al cerrar Ctrl+K, el foco iba siempre a la caja de arriba:** la siguiente letra volvía a abrir la búsqueda o pisaba la de la Enciclopedia. Ahora vuelves a donde estabas.
- **«Tu progreso»:** cambiar el rango rehacía toda la pestaña Cuenta. Ahora solo rehace su tarjeta.

**Sesión de farmeo:**
- **Una orden del Bazar puesta justo antes de empezar** contaba como oro ganado durante toda la sesión. Ahora tus órdenes se piden de nuevo al empezar y al terminar.
- **Al terminar una sesión, la siguiente lectura usaba las bolsas de antes de empezarla.** Además, si abrías Alfa Wars con una sesión en marcha, la primera lectura no leía los personajes al día.

**Tu cuenta y la API:**
- **Fotos de tu cuenta:** con dos cuentas el mismo día, la segunda pisaba la foto de la primera.
- **Menos consultas:**
  - tu JcJ (hasta 5 consultas) y los nodos de tu residencia se pedían con cada lectura de tu cuenta, más o menos cada minuto. Ahora se guardan 10 y 30 minutos;
  - si tu equipo de McM no se podía leer una vez, no se volvía a intentar hasta reiniciar.
- **Equipo de McM elegido a mano:**
  - casi nunca caducaba. Ahora caduca cuando se rehacen los equipos, también el elegido con versiones anteriores;
  - el desplegable para cambiarlo no tenía «Cancelar».
- **Fechas:** con Windows en un idioma de otro calendario, una fecha guardada por versiones anteriores podía cortar la lectura de tu cuenta. Ahora se ignora.

**Modo retransmitir:** tus pendientes de Hoy y los nombres de tus sesiones de farmeo (en el panel del juego y en Oro) ya no enseñan nombres de personaje.

**Detalles:**
- Una tarjeta cuyo título lleva un número que cambia (como «Próximas 3 h») se recuerda plegada igual.
- Arrastrar la barra de la lista de la Enciclopedia ya no guarda una búsqueda reciente.
- Esc en la Enciclopedia vacía también la caja de arriba.

## 📊 Estabilidad

Se midió una sesión de 10 minutos de la app instalada con la cuenta real, panel abierto y sin el juego:

| | 0.9.17 | 1.9 |
|---|---|---|
| Memoria (RAM) al minuto 1 → 10 | 74 → 116 MB | 80 → 108 MB |
| Memoria privada | plana, ~182 MB | plana, ~189 MB |
| CPU por minuto (después del arranque) | casi 0 | 0–0,6 s |

Con todo lo añadido de la 1.1 a la 1.9 (sesiones, mapas, McM, JcJ, planes, gráficas…), gasta lo mismo que antes. La memoria privada no crece y la CPU está casi a cero cuando no hay nada que hacer.

## Lo que queda

- **Dos copias de los personajes** se pueden escribir a la vez en un caso raro. No pierde nada: lo apunta en el registro y la siguiente lectura la rehace.

## Pruebas

- **761 pruebas, todas pasan. 3 son nuevas:**
  - dos cuentas el mismo día no se pisan la foto;
  - una fecha ilegible (o de otro calendario) no rompe el historial;
  - una tarjeta con un número que cambia es la misma.
