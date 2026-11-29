# Alfa Wars 0.4.6 · La tienda de la Bóveda y todo tu Bazar

Foco: dos cosas que la API de GW2 da y Alfa Wars no usaba bien.

1. **La tienda de la Bóveda del Brujo.** La pestaña Hoy enseñaba las tareas diarias y semanales, pero no en qué gastar la aclamación astral. La API da la tienda en vivo: 97 ofertas en tu cuenta (6 destacadas de la temporada, 26 normales y 65 de temporadas anteriores), con coste, lo que ya compraste y el límite.
2. **Todas las páginas del Bazar.** La API da las órdenes y el historial de 50 en 50 si no se pide otra cosa. Alfa Wars pedía una sola página: 50 órdenes activas como mucho y 200 transacciones de historial. Quien comercia mucho veía las cifras de «90 días» y el número de órdenes cortados. Tu cuenta no tiene historial ni órdenes, así que se probó con datos de prueba.

**Estado: 4 mejoras, todas hechas.**

## Mejoras
1. **Tienda de la Bóveda en Hoy**:
   - tu aclamación astral;
   - cuántas ofertas te quedan de esta temporada (y de las anteriores);
   - las destacadas, con lo que ya compraste.
2. **Qué da más oro por cada punto de aclamación**: lo que se vende en el Bazar (a la mejor oferta de compra, ya sin el 15 %) y los sacos de monedas, con cuántos quedan y cuánto oro sacarías con tu aclamación. Con tu cuenta de hoy:

   | Oferta | Coste | Oro por punto de aclamación |
   |---|---|---|
   | Moneda mística | 9 | **20 p 2 c** |
   | Saco de monedas (1 de oro) | 8 | 12 p 50 c |

   Con tus 450 de aclamación: 50 monedas místicas ≈ 90 o.
3. **Órdenes e historial del Bazar completos**: todas las páginas, de 200 en 200.
4. **El número de órdenes de la pestaña Cuenta** cuenta hasta 200 por tipo (antes 50).

Las ofertas sin límite (la API no da «comprado» ni «límite») se tratan como ilimitadas.

## Pruebas
- 9 pruebas nuevas (281 en total, todas pasan):
  - lectura de la tienda y lo que queda, también sin límite;
  - oro de los sacos;
  - orden por oro por aclamación (lo ligado sin oro no sale);
  - todas las páginas del Bazar, y una página exacta sin quedarse colgado.
- La tienda en la pestaña Hoy, en la ventana de verdad, con tu cuenta leída en vivo.
