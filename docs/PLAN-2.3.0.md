<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.3.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.3

### Consigue tus puntos de maestría

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.3.0/docs/capturas/cuenta-maestrias-logros.png" width="820" alt="Los logros que dan punto de maestría, en la tarjeta de Maestrías">

</div>

---

## 🏆 Dónde conseguir los puntos que te faltan

La 2.1 decía para qué te llegan tus puntos de maestría y cuántos te faltan para terminar cada expansión. La 2.3 dice **dónde conseguirlos**.

Casi todos los puntos de maestría salen de logros. En la tarjeta **Maestrías** (Cuenta), cada expansión que aún no terminaste dice:
- **cuántos logros que dan punto te quedan**;
- **cuál tienes más cerca**, por ejemplo «Dominio de Secrets of the Obscure: Acto 1» (7/8). Un clic lo abre.

Al abrir una expansión salen **los cinco logros que dan punto que tienes más cerca**, con lo que llevas de cada uno. Debajo siguen sus pistas, como antes.

No cuentan los históricos (que ya no se pueden hacer), los repetibles, los diarios, los ocultos ni los que están al 100 % sin cerrar.

## 🗒 En tu plan y en Ctrl+K

- **Tu plan de hoy** te avisa con «Te falta poco para «X»» cuando llevas al menos 3/4 de un logro que da un punto de maestría en una expansión que aún no terminaste. Si ese logro ya sale en «Te falta poco», no se repite.
- **Ctrl+K** → «puntos de maestría» te lleva a la tarjeta y abre la expansión con el logro más cercano.

## 🔍 Revisión

Una revisión aparte no encontró nada grave: un fallo medio y cuatro pequeños, todos arreglados:
- **Un logro al 100 % sin cerrar** podía salir el primero y en el plan («Llevas 10 de 10»). Ya no sale.
- **Sin tus maestrías leídas todavía,** el plan podía proponer un logro de una expansión ya terminada. Ahora espera a saberlo.
- **Logros sin nombre, diarios o sin categoría** (retirados) ya no cuentan, igual que en la pestaña Logros.
- **Ctrl+K** ahora abre la expansión con los logros; antes solo llevaba a la tarjeta.

## Lo que queda

- **Se cuentan logros, no puntos.** Unos pocos puntos salen de la historia. Con una cuenta real, los logros con punto que has hecho coinciden exactamente con tus puntos en 5 de las 8 expansiones. En las otras 3 hay de 1 a 3 de diferencia.
- **Si quitas el aviso del plan con ✕,** no se propone el siguiente logro hasta el reinicio, como el resto de avisos.
- **Los logros sin empezar no salen en la lista** (no hay avance que comparar). Sí cuentan en «quedan N».

## Pruebas

- **786 pruebas, todas pasan. 5 son nuevas:**
  - la región de cada punto;
  - los logros que quedan y los más cercanos (sin hechos, repetibles, históricos, ocultos, al 100 % ni sin categoría);
  - el aviso del plan, que solo sale para expansiones sin terminar y espera a tus maestrías;
  - que no se repite con «Te falta poco»;
  - Ctrl+K.
- **Con una cuenta real:** 909 logros dan punto de maestría. Se compararon los que has hecho con los puntos de la API en las 8 expansiones.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
