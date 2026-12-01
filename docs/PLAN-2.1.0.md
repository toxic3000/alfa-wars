<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.1.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.1

### Tus maestrías: qué llevas y para qué te llegan los puntos

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.1.0/docs/capturas/cuenta-maestrias.png" width="820" alt="La tarjeta de Maestrías en Cuenta">

</div>

---

## 🎓 Maestrías, en Cuenta

Antes Cuenta solo decía cuántos puntos de maestría habías gastado de cada expansión. Ahora la tarjeta **Maestrías** dice, por expansión:
- **cuántos niveles llevas** de todos los que hay, con una barra;
- **tus puntos sin gastar** y **para qué te llegan ya** (por ejemplo, «Te llega para «Robots de jade: Multicarga» (2 puntos)»);
- si no te llegan para nada, **lo más barato que te queda** y cuántos puntos te faltan por conseguir para terminar la expansión.

Un clic en una expansión enseña **sus pistas**, cada una con los niveles que llevas, el siguiente nivel, sus puntos y su experiencia.

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.1.0/docs/capturas/cuenta-maestrias-pistas.png" width="720" alt="Las pistas de una expansión">

## 🗒 En tu plan, en Ctrl+K y en tu progreso

- **Tu plan de hoy** te recuerda los puntos de maestría que tienes sin gastar cuando ya te llegan para algo. **Ir →** te lleva a la tarjeta y **✕** lo quita hasta el reinicio.
- **Ctrl+K** encuentra «maestrías» y cada pista por su nombre, por ejemplo «garrabélica» o «pesca», con lo que llevas.
- **Tu progreso** (en Cuenta) sigue también tus **puntos de maestría**.

## 🔍 Revisión

Una revisión aparte encontró dos fallos antes de publicar. Ya están arreglados:
- **El aviso del plan no se enteraba** de que habías gastado los puntos hasta que abrías Cuenta o reiniciabas la app. Ahora se pone al día en la siguiente vuelta.
- **Justo después de entrenar un nivel**, la tarjeta podía seguir diciendo que te llegaba para ese mismo nivel durante unos minutos. Ahora, cuando cambian tus puntos gastados, se vuelven a leer tus niveles.

También corrigió dos textos: «o para otros 3 niveles» (cada uno por separado, no todos a la vez) y qué decir si no se pudieron leer tus puntos.

## Lo que queda

- **La experiencia de la pista que entrenas** no la da la API. Por eso Alfa Wars dice «te llega para» (tienes los puntos) y no «puedes entrenarlo ya».
- **Las especializaciones de élite de cada personaje** no salen: la API devuelve vacío el entrenamiento de los personajes (se comprobó con una cuenta real).
- **Tus puntos de maestría en «Tu progreso»** empiezan hoy: las fotos de antes de la 2.1 no los guardaban.
- **Si pegas otra clave justo mientras se leen tus maestrías,** la tarjeta podría mezclar las dos cuentas hasta la siguiente lectura. Es un caso raro, y la revisión lo dejó apuntado.

## Pruebas

- **771 pruebas, todas pasan. 8 son nuevas:** leer las pistas y tus niveles, que los puntos gastados cuadren, para qué te llegan los puntos, una expansión terminada, los puntos con el código de la región, el aviso del plan, las fotos de antes de la 2.1 y Ctrl+K.
- **Con una cuenta real:** en las 8 expansiones, los puntos gastados que calcula Alfa Wars con tus niveles coinciden con los que da la API.
- **Capturas de una cuenta real en modo retransmitir.**
