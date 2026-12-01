<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.2.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.2

### Tu armería legendaria: qué te falta y cuál tienes más cerca

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.2.0/docs/capturas/cuenta-armeria.png" width="820" alt="La tarjeta de Armería legendaria en Cuenta">

</div>

---

## ⚜ Armería legendaria, en Cuenta

Antes Cuenta solo decía cuántas legendarias tenías. Ahora la tarjeta **Armería legendaria** dice qué huecos cubren y cuáles te faltan:
- **la armadura de cada peso** (ligera, media y pesada: 6 piezas cada una);
- **los abalorios** (2 anillos, 2 accesorios, amuleto y espalda);
- **runas, sellos y reliquia** (un juego de 7 runas, 8 sellos y una reliquia);
- **las armas**, por tipo.

Un clic en cada bloque enseña sus huecos, con la legendaria que tienes en cada uno.

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.2.0/docs/capturas/cuenta-armeria-huecos.png" width="720" alt="Los huecos de la armería">

## 🎯 Las que tienes más cerca

Debajo, **la legendaria más cercana de cada tipo** (armadura, abalorios, mejoras y armas). Alfa Wars arma la ruta de cada una de las que te faltan (unas 190) con lo que ya guardas y los precios del Bazar de ahora, y te dice:
- cuánto de lo que pide **ya lo tienes**;
- **el oro que falta** en compras;
- **los días mínimos** (lo que se fabrica una vez al día);
- **lo que solo se consigue jugando** (colecciones, McM, mapas…).

**Ver ruta** abre su ruta completa y **Seguir** la añade a tus objetivos.

## 🗒 En tu plan, en Ctrl+K y en tu progreso

- **Tu plan de hoy** te avisa cuando ya te llega el oro para terminar una legendaria comprando: no le falta nada que se consiga jugando y tu cartera cubre las demás monedas (esquirlas espirituales, karma…). Las legendarias que ya sigues no salen aquí, porque ya están en tu plan.
- **Ctrl+K** encuentra la armería («armería», «legendary armory»).
- **Tu progreso** (en Cuenta) sigue también **tus legendarias en la armería**.

## 🔍 Revisión

Una revisión aparte encontró nueve cosas antes de publicar. Ninguna rompía la app ni tus datos, y todas están arregladas:
- **Las rutas de las legendarias se recalculaban cada minuto**, con cada lectura de tu cuenta, y el aviso del plan parpadeaba. Ahora se recalculan solo cuando cambia lo que tienes (y como mucho cada 30 minutos, por los precios). El aviso sigue saliendo mientras tanto, y el panel encima del juego no calcula nada.
- **Dos accesos a la vez desde hilos distintos** (los precios pedidos y lo calculado). Ahora pasan por la ventana.
- **La segunda copia de un anillo, una runa o un sello nunca se proponía:** la ruta decía «ya lo tienes». Ahora se pide una copia más de las que tienes.
- **7 runas legendarias distintas contaban como un juego entero.** Un juego es de la misma runa.
- **El aviso viejo «¡Equipamiento legendario desbloqueado!»**, que la API guarda como legendaria, contaba como una legendaria tuya.
- **Si fallaba una parte de la lista de legendarias,** faltaban huecos enteros hasta reiniciar. Ahora se vuelve a pedir. Lo guardado en el PC ya no puede quedarse viejo si sale una legendaria nueva.
- **El texto del plan** ya no promete la cifra exacta de la ruta: dice «unos X con lo más barato».

## Lo que queda

- **La ruta de cada legendaria es la del generador de rutas de siempre.** Si a una le falta información (por ejemplo, de dónde sale algún material), también falta en esta tarjeta. En la cuenta de prueba, la armadura de incursión sale con cofres del Umbral Verdeante, igual que en su ficha.
- **El porcentaje es de lo que pide la ruta** (pasos que ya tienes), no del oro ni del tiempo. Por eso va acompañado del oro que falta, los días y lo que se consigue jugando.
- **El aviso del plan casi nunca sale todavía:** casi todas las legendarias piden algo que se consigue jugando o monedas que hay que juntar. En la cuenta de prueba, la Runa legendaria se queda en 5 de 50 de una de sus monedas.
- **Tus legendarias en «Tu progreso»** empiezan hoy: las fotos de antes de la 2.2 no las guardaban.

## Pruebas

- **781 pruebas, todas pasan. 10 son nuevas:**
  - leer las legendarias y su hueco;
  - contar los huecos que cubres;
  - las candidatas (sin lo de bajo el agua);
  - lo tuyo sale de la armería y no del banco;
  - la más cercana de cada tipo;
  - el aviso del plan;
  - las fotos de antes de la 2.2;
  - Ctrl+K;
  - las runas y el aviso viejo;
  - que lo calculado no se rehaga con cada lectura de la cuenta.
- **Con una cuenta real:**
  - se leyeron las 205 legendarias de la armería, en 47 huecos;
  - se compararon 194 rutas en medio segundo;
  - se comprobó por qué la Runa legendaria aún no sale en el plan.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
