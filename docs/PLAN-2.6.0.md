<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.6.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.6

### Rutas más realistas

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.6.0/docs/capturas/cuenta-armeria.png" width="820" alt="Las legendarias que tienes más cerca, con lo que de verdad piden">

</div>

---

## 🗺 Cientos de cofres diarios, fuera

En la 2.5 se vio una ruta absurda: Chuka y Champawat pedía 1248 cofres de elección del héroe, que salen una vez al día. Revisando las 205 legendarias salió que no era un caso suelto. **17 legendarias de segunda generación** (las que llevan Fulgurita, lingotes áuricos o cristalinos), además de Visión y Aurora, sacaban las monedas de mapa de Heart of Thorns de cofres de elección.

La causa: la wiki guarda «abrir el cofre de elección del comandante» como si fuera un vendedor, y ese cofre se cambia por karma y el cofre diario del héroe. Ahora:
- **Un cofre de elección ya no cuenta como vendedor**, ni en las rutas ni en la ficha del objeto.
- **Notas nuevas, comprobadas en la wiki:**
  - **Chispa de línea ley:** Profundidades Enredadas.
  - **Botella de aceite de aeronave:** Umbral Verdeante.
  - **Montón de polvo áurico:** Valle Áurico.
  - **Mineral cristalino:** vainas nocivas, cofres, pistas de recompensas e intercambio de Gharr Leadclaw.
  - **Placa de metal reclamada:** sale de reciclar armas reclamadas; las raras la dan siempre.
- **La Insignia de Campeón Prismático**, la única legendaria sin ruta, ya dice cómo se consigue: es el premio del metalogro «Temporadas de los dragones». La API solo lo da como título.

Con tu cuenta, «Las que tienes más cerca» dice ahora para Chuka y Champawat «232 × Chispa de línea ley; 179 × Botella de aceite de aeronave; 149 × Esquirla de obsidiana…», y compara 199 legendarias en lugar de 194.

## 🔍 Revisión

Una revisión aparte, que generó las rutas de las 210 legendarias con los datos de verdad, encontró dos fallos que las pruebas no veían. Los dos están arreglados:
- **Con una cuenta que no hubiera hecho el logro «Guerrero de ensueño»,** 19 legendarias sacaban de él 250 minerales cristalinos. Ese logro da 3, una sola vez. Ahora, si hacen falta varios y el logro no se repite, manda la nota.
- **Sin cuenta conectada,** algunas ofertas que cobran con un cofre de elección guardado como texto se colaban. Ahora también cuentan como pago con objetos.
- **La ficha** ya no dice «Lo vende un vendedor» por un cofre de elección.

## Lo que queda

- **Hay intercambios reales que son enormes y siguen en las rutas,** porque son de verdad: refinar 5.000 leños en la heredad, los 7 millones de karma del acólito de la piedra sombría…
- **Los objetos que solo vienen en cofres de elección** y no tienen nota dirán «Consulta la wiki». Hoy son contenedores ligados que no usa ninguna receta.
- **La wiki no se reconsulta para cosas ya guardadas** hasta que caducan (30 días).

## Pruebas

- **798 pruebas, todas pasan. 3 son nuevas:**
  - un cofre de elección no es un vendedor (con nota y sin ella);
  - un logro que da 3 no da 250, y el coste en texto cuenta como objeto;
  - las seis notas nuevas.
- **Medido con las 205 legendarias, con la wiki consultada:** ya no hay ningún paso que pida 30 o más cosas de un cofre diario. Tu archivo de vendedores de la wiki se restauró después.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
