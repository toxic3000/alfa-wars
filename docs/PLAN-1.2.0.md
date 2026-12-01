<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.2.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.2

### Incursiones por alas, temporada de la Bóveda y plazos de tus legendarias

Las mejoras 4 a 7 del estudio de qué usan y piden los mejores jugadores de Guild Wars 2.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## ⚔ Incursiones por alas (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.2.0/docs/capturas/hoy-incursiones.png" width="720" alt="Incursiones por alas">

**Lo que hacen hoy los grupos de incursión:** organizan la semana por alas («full clear de las alas 1 a 8») y piden pruebas de que ya mataste a un jefe (*kill proofs*). Lo miran en webs aparte como killproof.me.

**En Alfa Wars**, la tarjeta de incursiones:
- va por sus **8 alas** (Valle Espiritual, Paso de la Salvación, Fortaleza de los Fieles… hasta Monte Balrior), con lo que llevas hecho de cada una esta semana. Antes las alas 1 a 3 iban juntas;
- te dice cuánta **magnetita** y cuántos **cristales de Gaets** tienes, y te recuerda el **límite de 800 de magnetita por semana**. La API no dice cuánta llevas esta semana, y Alfa Wars no se lo inventa;
- cuenta tus **pruebas**: conocimiento legendario, adivinación legendaria y esencias de fractal inestable.

## 🗓 Temporada de la Bóveda (Hoy)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.2.0/docs/capturas/hoy-temporada.png" width="720" alt="Temporada de la Bóveda">

**Lo que hacen hoy:** cuentan a mano los días que quedan y la aclamación que les falta, o lo miran en webs aparte.

**En Alfa Wars** hay una tarjeta nueva que te dice:
- **cuándo acaba la temporada**, en tu hora. La fecha la da la API oficial;
- **cuánta aclamación astral puedes ganar aún**: lo de hoy y de esta semana sin reclamar, las diarias y semanales que quedan y las especiales;
- **cuánto cuesta lo que te queda por comprar** de esta temporada y **si te alcanza**. Si no, cuánto te faltaría;
- un aviso si estás **cerca del tope de 1.300**, porque lo que reclames por encima se pierde;
- la lista de **lo que conviene comprar antes de que cambie la tienda**, con las destacadas primero.

Además, la **aclamación astral sale en Oro → Tus monedas en oro**, con el oro que te da cada punto en la tienda de la Bóveda. Respeta lo que te queda por comprar de cada oferta.

## ⏳ Plazos de tus legendarias (Objetivos)

**Lo que hacen hoy:** gw2efficiency y las hojas de cálculo te dan el coste en oro, pero no te dicen que, aunque tengas todo el oro, una legendaria tarda días.

**En Alfa Wars, cada objetivo te dice:**
- **los días mínimos**: lo que solo se fabrica una vez al día por cuenta (los materiales ascendidos) pone el plazo. Por ejemplo, «como mínimo 5 días»;
- **lo que no se compra con oro** y hay que jugar: el **Don de la exploración** (completar el mapa del mundo), el **Don de la batalla** (McM), las colecciones y lo demás ligado a la cuenta que no tiene otra forma de conseguirse.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **La aclamación en oro:**
  - se valoraba también con ofertas de la wiki que ya no están en tu tienda;
  - una oferta que solo te queda 1 vez daba su valor a toda tu aclamación. Ahora se cuenta lo que sacarías de verdad, de la mejor oferta a la peor y con lo que te queda de cada una.
- **El plan de la temporada:** si la temporada acabara justo a las 00:00 UTC, contaba una diaria de más.
- **Los plazos de la ruta:** si un mismo don faltaba en dos ramas, solo contaba el de la primera.
- **Los textos:**
  - las esencias de fractal inestable son la prueba de los fractales con desafío, no de las incursiones;
  - por encima del tope de 1.300 la aclamación no se acumula;
  - se quitó una forma de conseguir el Don de la batalla que no estaba comprobada.

## Lo que queda

- **La magnetita de esta semana:** la API solo da cuánta tienes, no cuánta llevas esta semana. Por eso se recuerda el límite y no se calcula lo que te queda.
- **La aclamación que puedes ganar es una estimación:** cuenta con lo que dan las tareas de hoy y de esta semana. Las de otros días pueden dar algo distinto.
- **El nombre de la temporada** sale en inglés: la API no lo traduce.

## Pruebas

- **723 pruebas, todas pasan. 7 son nuevas:**
  - las incursiones van por sus 8 alas, con sus 30 encuentros;
  - una oferta con límite no cuenta más compras de las que te quedan;
  - una oferta de 1 compra no da valor a toda tu aclamación;
  - las diarias y semanales que quedan hasta el fin de temporada, y la del mismo fin no cuenta;
  - el plan suma lo que queda por ganar y lo compara con lo que queda por comprar, sin lo de otras temporadas ni lo que no tiene límite;
  - la ruta dice los días mínimos y lo que no se compra con oro;
  - un bloqueo en varias ramas suma lo que falta.
- **Capturas con tu cuenta en modo retransmitir:** Hoy con la temporada de la Bóveda y con las incursiones.
- **Sin captura:** los plazos de un objetivo, porque tu cuenta no sigue ninguno ahora mismo. Se probó con el código y las pruebas.
