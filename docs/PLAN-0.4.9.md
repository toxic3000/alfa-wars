# Alfa Wars 0.4.9 · Lo que viene en una caja

Foco: los pasos que aún salían «sin fuente conocida». Tras la 0.4.8, con tu cuenta, las rutas pedían las hojas de receta, y muchas no tenían de dónde salir. Se miraron los 1.125 objetos distintos sin fuente de las 2.280 rutas: la mayoría no se compran ni se fabrican, **vienen dentro de una caja**. Por ejemplo:
- la hoja de la insignia de berserker de Zojja viene en «Receta: Insignia ascendida» (a elegir);
- las armaduras de Thackeray, en sus libros de recetas;
- la Esencia de penumbra, en el Cofre de funebridad de la colección de Crepúsculo.

La wiki oficial guarda qué contiene cada caja. Con eso:
- **935 de los 1.125** objetos tienen caja;
- **75 de esas 80 cajas** tienen de dónde salir (los maestros artesanos venden las «Receta: Arco largo ascendido», el intendente Hitchens los libros de Thackeray…).

**Estado: 4 mejoras, todas hechas.**

## Medido sobre las 2.280 rutas
| | 0.4.8 | 0.4.9 |
|---|---|---|
| Pasos sin fuente, con tu cuenta | 1.884 | **346** (−82 %) |
| Rutas con algún hueco, con tu cuenta | 1.302 | **255** |
| Pasos sin fuente, sin cuenta | 231 | **155** |
| Aurora / Crepúsculo, con tu cuenta | 1 / 1 sin fuente | **0 / 0** |

- Crepúsculo tenía desde la 0.3.6 un único paso en rojo, la Esencia de penumbra. Ya no tiene ninguno.
- Lo que queda son sobre todo objetos de logros con texto propio (los de Ad Infinitum, por ejemplo) y hojas de recetas que no vienen en ninguna caja conocida.

## Mejoras
1. **«Abre la caja para sacar X»**: nueva fuente en las rutas. La caja es un paso más, con su propia fuente: vendedor, Bazar, logro…
   - si el objeto viene en varias cajas, se elige una que se sepa conseguir;
   - nunca una que se está consiguiendo más arriba (sin ciclos).
2. **La wiki dice en qué cajas viene** cada objeto: Alfa Wars lo pregunta a demanda, solo para los objetos de tus rutas que no tienen receta ni vendedor, y lo guarda 30 días con los vendedores. Lo ya guardado se renueva solo.
3. **Cofres de los metaeventos** («Umbral Verdeante: Cofre de elección del héroe»): dicen que se consiguen una vez al día al completar el metaevento de ese mapa.
4. El coste sube un poco en algunas rutas, porque ahora se cuenta lo que cuesta la caja: un 1,6 % en total con tu cuenta.

## Pruebas
- 4 pruebas nuevas (294 en total, todas pasan):
  - lo que viene en una caja sale de abrirla, con la caja que se sabe conseguir;
  - sin ciclos entre cajas;
  - sin caja sigue sin fuente;
  - cofre de metaevento.
- La consulta real a la wiki desde la app: la hoja de Zojja viene en «Receta: Insignia ascendida» y la Esencia de penumbra en el «Cofre de funebridad».
- Las 2.280 rutas con y sin tu cuenta, y la revisión de la ventana de verdad (sin textos rotos).
