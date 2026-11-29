# Alfa Wars 0.7.6 · Tus datos, antes

Foco: el arranque. Guías y Eventos se revisaron con la cuenta real y solo tenían un detalle; el registro de arranque, en cambio, mostraba que tus datos al día tardaban 7–12 s en llegar aunque leer la API «solo» cuesta 1–2 s en caliente.
**Estado: 5 mejoras, todas hechas.**

## Cómo se midió
- Marcas nuevas en el registro de arranque (mapas, cuenta, monedas, precios, vendedores, avisos del Bazar).
- Las 21 consultas de la cuenta, en paralelo y en frío: **`characters?ids=all` tardó 11 s**; las demás, entre 0,5 y 5 s. La lectura entera esperaba por la más lenta.
- Cinco arranques del exe nuevo y cinco de la 0.7.5 publicada, seguidos y en las mismas condiciones.

## Lo que se encontró
1. La lectura de la cuenta esperaba a los personajes (lo más lento de la API) para darte también el oro, el banco y la Bóveda.
2. Además no empezaba hasta que se cargaban la enciclopedia y los mapas (~1,8 s después de abrir).
3. Probar a empezarla en el arranque mismo retrasaba el panel (le quitaba tiempo de CPU): se descartó.
4. Eventos: «Selvas Brisbanas · Selvas Brisbanas · Punto de Ruta…» cuando el evento se llama como su mapa.

## Mejoras
1. **Si hay una copia de tus personajes (en memoria o en el PC), la lectura la usa al momento y pide la nueva aparte**; cuando llega, se vuelve a leer la cuenta con ella (en la prueba, a los 8 s).
2. La copia en el PC lleva una huella de la clave en el nombre (nunca la clave): otra clave, otra copia. Al borrar la clave se borran también.
3. **La primera lectura empieza en cuanto se ve el panel**, mientras se cargan la enciclopedia y los mapas.
4. Eventos: el mapa no se repite cuando el evento se llama igual.
5. Novedades de esta versión en Inicio.

## Resultados (mismas condiciones, cinco arranques cada una)
| | Panel visible | Datos al día |
|---|---|---|
| 0.7.5 | 1,4–1,8 s | 7,7–14,4 s (media ~11,2) |
| 0.7.6 | 1,3–2,0 s | 5,9–8,3 s (media ~7,1) |

El panel aparece igual de rápido. Los datos al día llegan unos 4 s antes de media. Lo que queda es lo que tarda la propia API en frío: la cartera, los materiales o las órdenes del Bazar tardan 4–5 s la primera vez.

## Pruebas
- 5 pruebas nuevas (435 en total, todas pasan): la copia no lleva la clave en el nombre y cambia con la clave, una respuesta vieja sirve como copia pero no como fresca, y el mapa no se repite en Eventos.
- Arnés `lect070`: en el primer minuto, lectura al arrancar y otra a los 8 s, cuando llegan los personajes.
