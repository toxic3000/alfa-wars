# Alfa Wars 0.7.7 · Menos datos, mismas cosas

Foco: cómo habla la app con la API de GW2. Tras la 0.7.6, lo que queda del arranque es la propia red, así que se midió la conexión.
**Estado: 4 mejoras, todas hechas.**

## Lo que se encontró
1. **Siete clientes HTTP distintos** para la misma API (cuenta, enciclopedia, Bazar, Revender, mapas, fichas de personaje, colección), cada uno con sus propias conexiones y su propio saludo TLS.
2. **Cinco de ellos pedían las respuestas sin comprimir.** Medido: leer el Bazar entero (Revender, 28.009 precios) son ~5 MB sin comprimir y ~460 KB comprimidos (11 veces menos).
3. Se probó HTTP/2 (la API lo acepta), en ocho rondas en frío y alternando:

| | Cuenta (21 consultas) | 2.000 precios |
|---|---|---|
| HTTP/1.1 sin comprimir | 7,1 s (mediana) | 1,5 s |
| HTTP/1.1 comprimido | 6,0 s | 1,4 s |
| HTTP/2 comprimido | 5,8 s | 3,1 s |

HTTP/2 hace el doble de lentos los precios del Bazar (todo va por una sola conexión), así que no se usa.

## Mejoras
1. **Una conexión compartida para toda la app** (`Api/HttpApi.cs`): cada parte conserva su tiempo de espera, pero reutilizan las mismas conexiones.
2. **Todas las respuestas, comprimidas**: Revender gasta ~460 KB en vez de ~5 MB; también los precios de las rutas, los mapas y las fichas.
3. Una prueba falla si alguien vuelve a crear un cliente de la API por su cuenta (sin compresión).
4. Novedades de esta versión en Inicio.

## Resultados (mismas condiciones, cinco arranques cada una)
| | Panel visible | Datos al día |
|---|---|---|
| 0.7.6 | 0,66–1,35 s | 4,8–9,8 s (mediana 7,6) |
| 0.7.7 | 0,69–0,80 s | 4,2–8,2 s (mediana 5,7) |

Unos 2 s antes de mediana, sobre todo en los avisos del Bazar, que ya encuentran la conexión abierta. La variación entre un arranque y otro es grande (depende del servidor de GW2), así que la cifra es orientativa.

## Pruebas
- 3 pruebas nuevas (438 en total, todas pasan): los clientes apuntan a la API con su tiempo de espera, tirar uno no cierra la conexión compartida y ningún archivo crea un cliente de la API por su cuenta.
- Arnés de Oro con la cuenta real: Revender leyó el Bazar entero por la conexión compartida y armó su plan (8 órdenes, con lo vendido desde la lectura anterior).
