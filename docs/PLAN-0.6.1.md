# Alfa Wars 0.6.1 · Pulido: lo que se veía raro

Foco: recorrer las 11 pestañas con la cuenta real, como las vería alguien que abre la app por primera vez, y arreglar lo que estaba mal, confundía o se cortaba.
**Estado: 14 mejoras, todas hechas.**

## Lo que se encontró
1. **Inicio decía «Aún no sigues ningún objeto»** justo al lado de «Objetivos: 2». Pasaba cuando el objetivo activo ya no estaba entre los que sigues (o no había activo). Al panel del juego le pasaba lo mismo: no enseñaba ningún objetivo.
2. Sin objetivos, Inicio enseñaba un cuadro vacío, una barra a cero y «Ver mi ruta», que no llevaba a nada.
3. **La ruta de Ad Infinitum mandaba comprar 51 Monedas místicas en el Bazar (~113 oro)** teniendo 450 de aclamación astral, que en la tienda de la Bóveda dan 50.
4. En las tarjetas de personaje, las disciplinas inactivas llevaban un «·» suelto que parecía un fallo.
5. «1 infusión(es)».
6. En Eventos, «quedan 1 h 13 min» ocupaba tres líneas.
7. En Logros, seis categorías se veían igual («Recompensas globales de moviliza…») y no había forma de leer el nombre entero.

## Mejoras
1. **Inicio enseña tu objetivo** aunque el activo ya no esté: el primero que sigues.
2. **El panel del juego también.**
3. **Sin objetivos, Inicio no enseña lo que no hay** (ni cuadro vacío, ni barra, ni «Ver mi ruta»); el botón dice «🔍 Buscar un objeto».
4. Al dejar de seguir el último objetivo, el texto de debajo ya no se queda con el del anterior.
5. Sin enciclopedia, Inicio dice «Descarga la enciclopedia para empezar».
6. «1 objeto que sigues» en singular.
7. **Inicio tiene accesos a Oro, Eventos y Guías** (antes solo a 6 de las 10 pestañas).
8. **💡 La lista de compras de cada objetivo dice lo que puedes sacar de la tienda de la Bóveda** con tu aclamación, empezando por lo que más oro ahorra por punto y respetando lo que te queda por comprar de cada oferta. En Ad Infinitum: 50 Monedas místicas por 450 de aclamación, ~110 oro menos.
9. **Disciplinas de cada personaje**: primero las activas; las inactivas dicen «(inactiva)».
10. «1 infusión» / «2 infusiones».
11. En Eventos, la columna de la hora es más ancha: «quedan 1 h 13 min» cabe en dos líneas.
12. En Logros, el número de cada categoría ya no se pega al nombre.
13. **Cualquier texto que se corta con «…» se lee entero al pasar el ratón**, en toda la app (un estilo general, y en las cinco listas con plantilla).
14. Ajustes dice cuántas ofertas de tiendas de monedas vienen con la app.

## Pruebas
- 7 pruebas nuevas (346 en total, todas pasan): la pista de la Bóveda (450 de aclamación → 50 monedas; no pasa de lo que queda ni de lo que falta; primero lo que más ahorra por punto; sin aclamación no hay pista) y el objetivo que se enseña (sin activo, activo que ya no sigues, sin objetivos).
- Las 11 pestañas en la ventana de verdad con la cuenta real: sin textos rotos.
