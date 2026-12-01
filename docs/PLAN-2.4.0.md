<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.4.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.4

### Tus personajes, a punto

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.4.0/docs/capturas/personajes-revisar.png" width="820" alt="La tarjeta Revisar el equipo en Personajes">

</div>

---

## 🛡 Revisar el equipo

Antes, la tarjeta «Mejorar a ascendido» de cada personaje solo miraba la rareza. Ahora **Revisar el equipo** mira todo lo que lleva puesto un personaje de nivel 80 (en su plantilla de equipo activa) y dice, con una línea por tipo y en el orden en que conviene arreglarlo:
- **Sin pieza:** huecos de armadura, abalorios o arma principal en los que no llevas nada.
- **Sin runa:** armadura sin runa.
- **Sin sello:** armas sin sello. Las de dos manos llevan dos, y si les falta uno también lo dice.
- **Huecos de infusión vacíos:** sin contar el de enriquecimiento del amuleto.
- **Sin ascender:** cada pieza, con su rareza.

En la lista de personajes, cada uno dice **cuántas piezas tiene por revisar**.

## 🎂 Cumpleaños

- La cabecera de cada personaje dice **cuándo cumple años**, por ejemplo «cumple 1 año en 188 días (07/06)».
- El día de su cumpleaños, la lista lo marca con 🎂 y **tu plan de hoy** te recuerda que entres con él para recibir su regalo. **Ir →** abre el personaje.

## 🔍 Revisión

Una revisión aparte no encontró nada grave. Arreglé lo que encontró:
- **El hueco de enriquecimiento del amuleto** contaba como un hueco de infusión vacío: casi todos los amuletos ascendidos salían con «1 hueco de infusión vacío».
- **Sin el equipo leído** salían 13 avisos de «no llevas nada». Ahora no sale nada.
- **El cumpleaños en el plan** se mira con el día UTC, como el resto del plan y su «✕ hoy no». Antes, entre medianoche y la 1 o las 2 de la madrugada en España, el aviso podía volver a salir esa misma noche.
- **El aviso de cumpleaños:**
  - «Ir →» lleva al personaje.
  - Quitarlo ya no se olvida al cambiar el modo retransmitir.
  - El texto ya no suena urgente: si hoy no entras, el regalo te espera.
- **La lista** dice «⚠ N por revisar» (antes «por mejorar», y no cabía).

## Lo que queda

- **Las piezas de la armería legendaria no se revisan.** No he podido comprobar si la API da sus runas, sellos e infusiones (tu cuenta no tiene legendarias), y antes que marcarlas mal, no se marcan.
- **Solo lo que lleva puesto en la plantilla de equipo activa.** Las otras plantillas no se miran.
- **No se juzga si la runa, el sello o el prefijo son los buenos para tu build.** Para eso está «Comparar con la build de una guía», de la 1.4.
- **La mano izquierda vacía** junto a un arma de una mano no se marca: hay builds que la usan así.

## Pruebas

- **793 pruebas, todas pasan. 7 son nuevas:**
  - todo en orden no dice nada;
  - encuentra cada tipo de aviso y los agrupa en orden;
  - sin los datos de un objeto, solo mira la runa;
  - el enriquecimiento no cuenta y la armería no se marca;
  - los cumpleaños, incluido el 29 de febrero y el día UTC;
  - el aviso del plan;
  - los personajes guardados por versiones anteriores se siguen leyendo.
- **Con una cuenta real:** se revisaron los 8 personajes y lo que dice cada tarjeta coincide con su equipo puesto.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
