<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.0.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 3.0

### Tu cuenta en un vistazo

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.0.0/docs/capturas/inicio-vistazo.png" width="820" alt="Tu cuenta en un vistazo">

</div>

---

## 👀 Tu cuenta en un vistazo

En **Inicio**, debajo de tus cifras de siempre, una fila nueva reúne lo de la 2.1 a la 2.9. Cada cifra lleva a su sitio:
- **Maestrías:** tus puntos sin gastar y para qué te llegan. Te lleva a la tarjeta de Maestrías.
- **Legendaria más cerca:** cuánto llevas de la legendaria que tienes más cerca, la misma que propone la armería. Te lleva a la Armería legendaria.
- **Equipo:** cuántas piezas hay que revisar en tus personajes de nivel 80. Te lleva al primero que tenga algo que revisar.
- **Metaevento útil:** el próximo metaevento de las 24 horas siguientes que da algo que les falta a tus objetivos o, si no tienes, a tus legendarias más cercanas. Si ninguno sirve, sale «—».

Con tu cuenta, ahora mismo: 38 puntos de maestría sin gastar, la legendaria más cercana al 46 % y 93 piezas por revisar en 7 personajes. Lo que les falta a tus legendarias más cercanas no sale de un metaevento conocido.

## 🐺 De la 2.0 a la 3.0

| | |
|---|---|
| **2.1** | Tus maestrías: lo que llevas y para qué te llegan los puntos |
| **2.2** | Tu armería legendaria: qué te falta y cuál tienes más cerca |
| **2.3** | Consigue tus puntos de maestría: los logros que dan punto |
| **2.4** | Tus personajes, a punto: revisar el equipo y cumpleaños |
| **2.5** | Rutas de legendarias sin huecos: 50 notas de la wiki |
| **2.6** | Rutas más realistas: sin cientos de cofres diarios |
| **2.7** | Más estable: revisión de la 2.1 a la 2.6 (el oro que no se sumaba) |
| **2.8** | La legendaria que más te sirve, según tus personajes |
| **2.9** | El metaevento que te hace falta |
| **3.0** | Tu cuenta en un vistazo |

El README está reescrito para la 3.0.

## 🔍 Revisión

Una revisión aparte encontró un fallo serio, ya arreglado:
- **Si no se podían leer tus personajes** (por ejemplo, con una clave revocada o sin conexión), la fila se repintaba sin parar, y en cada vuelta volvía a pedir tus personajes a la API. Ahora el fallo se guarda 2 minutos y solo se repinta con la lectura que toca.

Y otras cosas, también arregladas:
- **La legendaria** podía quedarse en «calculando…» para siempre:
  - con todos los huecos llenos;
  - con la armería sin leer;
  - sin conexión.

  Ahora cada caso dice lo suyo, y se repinta cuando acaban las rutas.
- **El metaevento útil** salía para una legendaria cualquiera, no para las que enseña la armería. Ahora sale para las de la armería, y elige el más próximo de todas.
- **«tus 1 personajes»** y otros textos a 0 o 1.
- **Maestrías** ya no dice «aún no te llegan» antes de saberlo.

## 📊 Medido

Diez minutos con la ventana abierta y tu cuenta:

| | 2.7 | 3.0 |
|---|---|---|
| Memoria privada | 205–215 MB | 228–236 MB |
| CPU por minuto tras arrancar | 0,1–0,5 s | 0,1–0,6 s |
| RAM visible, minuto 1 → 10 | 110 → 178 MB | 157 → 187 MB |

Inicio guarda ahora también tus personajes y sus objetos para la fila nueva: por eso la memoria privada empieza unos 25 MB más alta. Durante los 10 minutos se mantiene plana, y la CPU sigue casi a cero.

## Lo que queda

- **La fila se calcula al repintar Inicio,** así que «en 25 min» no avanza segundo a segundo.
- **Con el teclado,** al repintarse Inicio se pierde el foco de una cifra.
- **Lo pendiente de versiones anteriores** sigue en su nota («Lo que queda» de la 2.1 a la 2.9).

## Pruebas

- **810 pruebas, todas pasan.**
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.

Gracias por jugar con La Jauría. 🐺
