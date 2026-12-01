<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.7.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.7

### Más estable: revisión de la 2.1 a la 2.6

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

Después de seis versiones con cosas nuevas (maestrías, armería legendaria, puntos de maestría, personajes y rutas), esta revisa todo lo añadido. Lo revisaron **tres revisiones aparte**, cada una de un área:
- las tarjetas de Cuenta;
- tu plan de hoy y Ctrl+K;
- las rutas y los personajes.

La de rutas generó las rutas de las 346 legendarias con los datos de verdad, con y sin cuenta. Ninguna revisión encontró nada grave. Encontraron **14 cosas**, todas arregladas.

## 💰 Lo más importante: el oro que no se sumaba

La wiki escribe algunas monedas de otra forma que la API: «Gold», «Silver», «Laurels», «Trade contract», «Tale of Dungeon Delving», «Ascended Shard of Glory». Alfa Wars las guardaba como texto, y eso tenía dos efectos:
- **Su oro no se sumaba a lo que te falta comprar.** Ejemplos de lo que faltaba:
  - Savia cromática concentrada: 250 de oro.
  - Unos 15 pasos del acólito de piedra sombría: 50 o 25 de oro cada uno.
  - Don de los hylek: 200 de oro.
- **Tampoco se miraba si te alcanzaba la cartera.**

Ahora se reconocen, también lo que ya tenías guardado. Este fallo venía de antes de la 2.1.

## 🔧 Lo demás

- **Armería legendaria:**
  - Sin conexión, recalculaba sus rutas cada 20 segundos. Ahora solo recalcula cuando la wiki responde algo.
  - Jugando, lo que tienes cambia en cada lectura de la cuenta. Ahora calcula como mucho una vez cada 10 minutos.
  - Con la enciclopedia nueva, vuelve a calcular.
  - Si tu armería no se pudo leer, lo dice. Antes decía que no tenías legendarias y te proponía las que ya tenías.
  - La cifra «LEGENDARIAS» de arriba cuadra con la tarjeta: ya no cuenta el aviso viejo de la API.
- **Tu plan de hoy:**
  - El cumpleaños desaparece cuando entras con ese personaje.
  - Si quitas uno con ✕ y hay más de tres el mismo día, ya sale el cuarto.
- **Personajes:**
  - La ficha mira el cumpleaños con el mismo día que la lista y el plan (UTC).
  - «Revisar el equipo» ya no pide runa ni sello en lo que no admite mejoras.
- **Ctrl+K:** las pistas de maestría ya no se guardan en «Recientes» con un avance que se quedaría viejo.

## 📊 Medido

Diez minutos con la ventana abierta, con tu cuenta y en modo normal:

| | 2.6 | 2.7 |
|---|---|---|
| Memoria (RAM) al minuto 1 → 10 | 105 → 156 MB | 110 → 178 MB |
| Memoria privada | 196–209 MB | 205–215 MB |
| CPU por minuto tras arrancar | 0,1–0,3 s | 0,1–0,5 s |

La memoria privada se mantiene casi plana y la CPU, casi a cero. La RAM visible sube algo más en esta medida. Esa cifra varía de una medida a otra con lo que hace Windows, y no es una fuga: la memoria privada no crece.

## Lo que queda

- **Algunos nombres de monedas de la wiki** que no están en la lista siguen como texto, por ejemplo «Influence», que ya no existe en el juego.
- **Las rutas de la armería** pueden tardar hasta 10 minutos en reflejar lo que acabas de conseguir jugando. Al abrir la ficha de una legendaria, su ruta siempre está al día.

## Pruebas

- **802 pruebas, todas pasan. 4 son nuevas:**
  - las monedas que la wiki escribe distinto;
  - el oro de un coste en texto cuenta en lo que falta;
  - lo que no admite mejoras;
  - las pistas fuera de «Recientes».
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
