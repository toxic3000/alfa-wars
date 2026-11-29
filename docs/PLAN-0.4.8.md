# Alfa Wars 0.4.8 · Recetas que hay que aprender

Foco: las rutas daban por hecho que sabes fabricar todas las recetas. Muchas recetas de ascendidos y legendarias hay que **aprenderlas antes**, con una hoja de receta («Receta: Don de sangre») o descubriéndolas en la estación de artesanía. Las rutas no lo decían: el paso «Fabrica Don de sangre» no avisaba de que antes hay que comprarle la hoja a Miyani por 10 o.
**Estado: 5 mejoras, todas hechas.**

## Medido con tu cuenta (conoce 242 recetas)
| Ruta | Recetas que no conoces | Hojas que ahora pide la ruta |
|---|---|---|
| Aurora | 11 (9 con hoja) | **9** (Miyani, 10 o cada una: 90 o) |
| Crepúsculo | 26 (15 con hoja, 1 por descubrir) | **8** (cajas de recetas de las precursoras, Hobbs, Miyani) |
| Ad Infinitum | 11 (4 con hoja) | **2** (la misma hoja enseña varias recetas) |

En las 2.280 rutas de legendarias y ascendidos, con tu cuenta:
- 1.883 rutas piden aprender alguna receta: 5.430 hojas en total;
- 3.766 de esas hojas tienen de dónde salir (vendedor, Bazar, colección…);
- 1.664 no, sobre todo hojas de insignias e inscripciones ascendidas que vienen en cajas «a elegir». Salen como paso «sin fuente conocida», con su enlace a la wiki: no se inventa de dónde salen.

## Mejoras
1. **Qué hoja enseña cada receta.** La API dice en cada receta si se aprende sola, con hoja o descubriéndola, pero qué hoja enseña cada receta solo lo dice en cada objeto. Se recorrieron todos los objetos y recetas de la API una vez (`tools/extraer_recetas.py`), y viene incluido en la app:
   - 4.420 recetas con hoja;
   - 6.542 por descubrir.
2. **Las recetas que conoce tu cuenta** se leen con el resto de tus datos (permiso «unlocks»).
3. **La ruta pide la hoja** cuando no conoces la receta: «Fabrica Don de sangre · antes aprende la receta con «Receta: Don de sangre»», y la hoja es un paso más de la ruta, con su vendedor y su coste. Detalles:
   - si ya tienes la hoja sin usar, dice que la uses (doble clic);
   - cada hoja se pide una vez aunque enseñe varias recetas o se fabrique varias veces;
   - las recetas por descubrir lo dicen («pon sus ingredientes en la estación de artesanía»);
   - sin el permiso «unlocks» no se supone nada: la ruta queda como antes.
4. **Cajas de recetas de las precursoras** («Caja de recetas: Anochecer»): dicen que vienen en el cofre de premio de las colecciones de la precursora.
5. **Los vendedores de las hojas** se piden a la wiki a demanda, como los demás (Miyani, Hobbs, BUY-4373…).

## Coste
Las rutas pueden costar algo más de oro, porque ahora cuentan las hojas. En Aurora son 90 o (9 hojas de 10 o).

## Pruebas
- 8 pruebas nuevas (290 en total, todas pasan):
  - la hoja se pide si no conoces la receta, y no si la conoces;
  - sin permiso, nada;
  - si ya tienes la hoja, solo usarla;
  - una vez aunque se fabrique varias veces o enseñe varias recetas;
  - recetas por descubrir;
  - cajas de precursora.
- Con tu cuenta leída en vivo:
  - las cifras de arriba;
  - Aurora y Ad Infinitum en la ventana de verdad;
  - la revisión de textos rotos de la 0.4.7, sin nada roto.
