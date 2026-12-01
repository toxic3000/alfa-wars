<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.5.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.5

### Rutas de legendarias sin huecos

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.5.0/docs/capturas/ficha-nota.png" width="820" alt="Cómo se consigue una pieza de la armadura de JcJ">

</div>

---

## 🧭 Ningún paso sin saber de dónde sale

Se midió en las rutas de las 205 legendarias de la armería:
- **Sin la wiki:** 142 objetos distintos salían como «no se sabe de dónde sale».
- **Consultando los vendedores de la wiki:** quedaban 49.
- **Con las notas nuevas:** ninguno.

Las 50 notas nuevas están escritas a mano con lo que dice la wiki (revisada el 1 de diciembre de 2026):
- **Armadura legendaria de JcJ** (las 18 piezas «del héroe glorioso»). Viene en la Caja de armadura del vencedor glorioso, que se compra con vales de torneo. La nota avisa de que esos vales solo se ganan en los torneos mensuales o en eventos especiales.
- **Piedras rúnicas de Aurora:**
  - la druídica, con fragmentos de Draconis Mons (5 al día);
  - las otras catorce, combinándola con su elemento.
- **Diarios de meditación de Visión.** Dónde sentarte en cada mapa de Path of Fire y a quién entregar el libro.
- **Conocimiento legendario** (incursiones: hasta 78 por semana), **Don de garrabélica** (su logro de McM), **Pincho legendario** (cae en McM).
- **Objetos de las colecciones de fractales:** Lección de metalurgia, Martinete del archiadivino cargado, Muestra explosiva…, Tortilla de sierpe y Teoría de Ad Infinitum.
- **La Chispa fractalina sale de un logro de fractales.** La Omnipoción del brujo, que antes se proponía para la chispa, ya no se puede conseguir, y la nota lo dice.

## 🔎 Más wiki, menos huecos

- **Alfa Wars pregunta a la wiki por los vendedores de hasta 160 objetos de una vez,** en lugar de 40. Tus rutas se completan antes.
- **«Las que tienes más cerca»** (Armería legendaria, de la 2.2) también pregunta a la wiki por lo que no se sabe. No espera la respuesta: cuando llega, se vuelve a calcular.

## 🔍 Revisión

Una revisión aparte no encontró nada grave. Lo que encontró ya está arreglado:
- **La armería podía quedarse cargando minutos** esperando a la wiki, o calcular sin su respuesta y guardarlo media hora. Ahora enseña lo que tiene y se recalcula cuando la wiki responde.
- **Si la API o la wiki fallaban,** la consulta se reintentaba hasta 10 veces seguidas. Ahora es una sola consulta con tope.
- **Dos accesos a la vez a la lista de fallidos de la wiki,** desde hilos distintos.
- **Notas corregidas:**
  - la Omnipoción, que ya no se consigue;
  - los fragmentos druídicos, que son de Draconis Mons;
  - el huevo de la tortilla;
  - el aviso de los vales de JcJ;
  - dos «ve a el».

## Lo que queda

- **«Sin huecos» es con la wiki consultada.** La primera vez, hasta que responde, aún puede salir algún «no se sabe».
- **Una ruta rara sigue ahí.** Para la «Placa de metal reclamada», la ruta propone comprar cofres a un vendedor que pide otro cofre que sale una vez al día (en la cuenta de prueba, 1248 cofres para Chuka y Champawat). Para arreglarlo bien hay que saber de dónde salen de verdad esas placas, y no se adivinó.
- **Las notas están en español; los elementos de Aurora y un logro van con su nombre en inglés,** porque no hubo forma de comprobar su nombre en español.
- **Una legendaria (de las 205) sigue sin ninguna ruta.**

## Pruebas

- **795 pruebas, todas pasan. 2 son nuevas:**
  - las 49 notas están y dicen algo, más la de la chispa;
  - la ruta usa la nota en vez de «no se sabe», y lo que de verdad no se sabe lo sigue diciendo.
- **Medido con las 205 legendarias:**
  - precios del Bazar de ese momento;
  - la wiki consultada por tandas;
  - tu archivo de vendedores de la wiki restaurado después.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
