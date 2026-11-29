# Alfa Wars 0.4.7 · Sin textos rotos

Foco: revisar la app entera como la ves tú. Se abrieron en la ventana de verdad, con tu cuenta leída en vivo y dos objetivos de ejemplo (Ad Infinitum y Aurora):
- las 11 pestañas;
- 8 fichas de objeto;
- 4 fichas de logro.

En cada una se buscaron textos rotos: «moneda 7», «Objeto 123», «NaN», llaves, «null», dobles espacios… También se revisó el registro de la app (`registro.txt`).
**Estado: 2 arreglos y 2 revisiones, todo hecho.**

## Lo que se encontró
| | Dónde | Qué |
|---|---|---|
| ✗ | Inicio y Mis objetivos | «3.355 **moneda 7** · tienes 501»: el coste en monedas sin el nombre de la moneda |
| ✗ | Cuenta → maestrías | «Tyria central  · 1 sin gastar» (doble espacio) |
| ✓ | Registro: «ajustes.json estaba dañado» (15 veces) y «Gaeting Crystal» (3) | Son de versiones antiguas (27 y 28 de noviembre): no han vuelto a salir |
| ✓ | Registro: leer la cuenta tarda 5–14 s al arrancar | Medido: casi todo es una sola consulta de la API, la de los personajes (3–6 s). Pedirla por partes es peor (8–18 s, la API frena tantas consultas). Como Alfa Wars enseña al momento lo último guardado (0,6 s, desde la 0.3.4), no se cambia |

## Arreglos
1. **Nombres de las monedas siempre a mano.** Solo se pedían a la API después de la primera lectura buena de la cuenta (7–10 s al arrancar) y se guardaban solo en memoria. Hasta entonces, y siempre que arrancabas sin conexión, el coste en vendedores salía como «moneda 7», y las rutas se quedaban con ese texto. Ahora se guardan en tu PC (`monedas-es.json`, 79 monedas): están desde el arranque y sin conexión, y se renuevan en cada sesión.
2. **Doble espacio** en las maestrías de la pestaña Cuenta.

Después de los arreglos, la misma revisión no encuentra ningún texto roto (las 🐾 de la barra de avance de un objetivo son a propósito).

## Pruebas
- 1 prueba nueva (282 en total, todas pasan): los nombres de las monedas se leen del PC sin haber leído la API.
- La revisión entera repetida en la ventana de verdad tras los arreglos.
