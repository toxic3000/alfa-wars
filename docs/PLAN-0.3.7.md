# Alfa Wars 0.3.7 · Vendedores bien leídos

Foco: los vendedores de las rutas. Como en la 0.3.6, se generó la ruta de las 2.280 legendarias y piezas ascendidas con receta, con precios reales del Bazar. Esta vez se miró, además de los pasos «sin fuente conocida», qué ofertas de vendedor elegía la ruta y cuánto cobraban. Aparecieron fallos en los propios datos de la wiki.
**Estado: 9 mejoras, todas hechas.**

## Medido sobre las 2.280 rutas
| | 0.3.6 | 0.3.7 |
|---|---|---|
| Pasos «sin fuente conocida» | 561 | **191** (−66 %) |
| Rutas con algún hueco | 271 | **155** |
| Pasos que se pagan con otro objeto | 686 | **519** |
| Ofertas de vendedor en la app | 9.706 objetos | 7.774 (sin las retiradas) |
| Ofertas «N por 1» bien contadas | 0 | **403** |
| Tiempo en generar las 2.280 | ~0,4 s | ~0,4 s |

Desde la 0.3.4 (tabla de la 0.3.6), los pasos sin fuente pasan de 7.386 a 191.

## Datos de la wiki
1. **«10 por 1».** Muchas ofertas dan varias unidades por compra: una caja de marcas de gran maestro da 10 esquirlas, un núcleo de niebla perfecto da 4 fragmentos y una esquirla de espíritu da 10 piedras filosofales. Antes se contaba 1 por compra, así que la ruta pedía 10 cajas donde basta una. Ahora se lee la cantidad y el paso dice «da 10 por compra». Son 403 ofertas.
2. **Ofertas retiradas.** La wiki marca como históricas las ofertas que ya no existen: vendedores de Gloria, la tienda del León Negro de hace años, pieles antiguas de McM… Antes se usaban; ahora se descartan, 2.390 objetos en total. Se comprobaron muestras a mano en la wiki.
3. **Ofertas repetidas.** Se guardaban 4 ofertas por objeto. Una repetida (el mismo precio en otro vendedor) podía dejar fuera una distinta y mejor: la esquirla inscrita perdía su opción en magia volátil. Ahora se guardan hasta 6 ofertas distintas.
4. **Pagos con objetos en la consulta a demanda.** Lo que la app pregunta a la wiki por su cuenta («4 × Engranaje conmemorativo») ahora se entiende como un objeto, que entra en la ruta. Antes era solo texto. Lo ya guardado se renueva solo, poco a poco, al abrir rutas.

## Elegir mejor entre vendedores
5. **Mejor monedas que objetos de origen desconocido.** El Don de la ascensión se compraba con 4 engranajes conmemorativos del León Negro, que no se sabe de dónde sacar. Ahora se compra con 25 reliquias fractales. Si nada se paga en oro, las ofertas con objetos sin fuente conocida quedan al final. Entre las demás, las monedas de la cartera van antes que los objetos.
6. **De lo que puedes pagar, lo más simple y barato.** Con tu cuenta se elegía la primera oferta que podías pagar (500 reliquias y plata) en vez de la más barata (25 reliquias).

## Notas propias nuevas
7. **Dones de mapa** de Heart of Thorns y End of Dragons:
   - flota, Tarir, chak, selva;
   - Seitung, Nueva Kaineng, Echovald y Muerte del Dragón.

   Salen al completar el mapa al 100 %, algo que la API no publica. Eran 144 pasos sin fuente.
8. **PvP y McM:**
   - núcleo de niebla perfecto y sus fragmentos;
   - caja de marcas de gran maestro;
   - esquirla de marca de gran maestro.
9. **Engranaje conmemorativo del León Negro:** de las cajas de recuerdos de la temporada 1.

## Lo que queda
Las 191 que quedan son sobre todo:
- anillos y espaldas de los Fractales que ningún vendedor actual vende;
- ingredientes de cocina de vendedores retirados;
- dones cuya descripción solo dice para qué sirven.

No se inventa nada: siguen en rojo, con el enlace a la wiki.

Algunos vendedores de Secretos de la Oscuridad piden cifras enormes (5.000 savias a 5 monedas cada una). Así lo dice la wiki y no hay otra oferta, así que se dejan como están.

## Coste
- Las monedas de vendedor suben un 2 % en total (de 99,3 a 101,6 millones en las 2.280 rutas), porque se pagan con monedas cosas que antes se pagaban con objetos sin fuente.
- El oro sube un 0,1 %.
- Con tu cuenta, Crepúsculo baja de 574 a 563 de oro y Ad Infinitum de 512 a 501.

## Pruebas
- 13 pruebas nuevas (210 en total, todas pasan):
  - «10 por 1» en la ruta y en el oro por unidad;
  - moneda contra objeto de origen desconocido, y contra pago con objetos;
  - pago con un objeto que sí se consigue;
  - la oferta pagable más barata;
  - lectura de la wiki: cantidad, objeto con que se paga, oferta retirada, moneda desconocida;
  - notas de dones de mapa y McM.
- Con tu cuenta:
  - las 2.280 rutas de la tabla;
  - Aurora, Crepúsculo y Ad Infinitum en la ventana de verdad (y la app renovó 40 vendedores desde la wiki con el formato nuevo);
  - el ejecutable publicado arranca bien (74 MB de RAM a los 25 s).
