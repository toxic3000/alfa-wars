# Alfa Wars 0.3.6 · Rutas sin huecos

Foco: las rutas automáticas, que son el corazón de Alfa Wars. Antes de cambiar nada se generó la ruta de **todas** las legendarias y armas, armaduras y abalorios ascendidos con receta (2.280), con precios reales del Bazar, y se contó cada paso que salía en rojo como «sin fuente conocida».
**Estado: 14 mejoras, todas hechas.**

## Medido sobre las 2.280 rutas
| | Antes | Ahora |
|---|---|---|
| Pasos «sin fuente conocida» | 7.386 | **561** (−92 %) |
| Rutas con algún hueco | 2.099 de 2.280 | **271** |
| Aurora (con tu cuenta) | 53 sin fuente | **0** |
| Crepúsculo (con tu cuenta) | 16 sin fuente | **1** («Esencia de penumbra») |
| Tiempo en generar las 2.280 | ~0,4 s | ~0,3 s |

Lo que queda son sobre todo dones cuya descripción solo dice para qué sirven. Ahí no se inventa nada: siguen en rojo, con el enlace a la wiki (clic derecho en el paso).

## Elecciones absurdas que se corrigen
1. **Mineral de dragonita.** Lo piden todos los Cristales de visión, es decir, todas las armas y armaduras ascendidas. La ruta lo «compraba» al historiador de batalla de McM con tiques de torneo: 12.500 tiques por cada 500 minerales, y los tiques salían sin fuente. Solo eso dejaba 3.325 pasos en rojo. Ahora dice de dónde sale: jefes del mundo, metaeventos y McM.
2. **Materiales de la temporada 3 del mundo viviente** (rubí de sangre, esquirla de jade, madera petrificada, baya de invierno, orquídea de fuego, perla orriana). Aurora los compraba al vendedor semanal del festival a 500 vales cada uno: **597.500 vales**. Ahora dice en qué mapa se recolectan.
3. Un vendedor que cobra con objetos, o con monedas que no te alcanzan, pierde ante una nota propia. Los que cobran en monedas que sí tienes (karma, laurel, emblemas…) se quedan, con su coste.
4. Los vendedores semanales de los festivales quedan al final. Si se sabe de dónde sale el objeto, se dice eso.
5. **Ciclos entre vendedores.** El Don de los Yermos de Pavesas de Niebla se paga con esquirlas curiosas, y las esquirlas se compraban con el don: la ruta pedía 1.875 de cada uno. Ya no se elige una oferta que cobra con algo que se está consiguiendo más arriba.
6. **Armas de colección.** En las precursoras, el experimento se registra en la colección al conseguirlo (sin gastarse) y luego se recicla para sacar su espíritu. La ruta pedía fabricar dos; ahora es uno solo. El avance no cuenta esa unidad dos veces.

## Pasos que ya no salen «sin fuente»
7. **Lo que se vende en el Bazar** ya no queda sin fuente aunque la ruta llegue a su tope de profundidad (mineral y lingote de mithril, pegote de ectoplasma, reactivo termocatalítico…).
8. **Ciclos de recetas.** No se eligen las promociones que van y vuelven (vial ↔ pegote de esencia de la Niebla).
9. **El texto de cada paso de colección** cuenta como fuente («Purifica la Catedral de los Céfiros… y saquea esto del cofre»), en vez de salir en rojo con ese mismo texto.
10. Un objeto de colección que aparece fuera de su colección dice cómo se consigue y de qué colección es.
11. **La descripción del juego**, cuando dice de dónde sale el objeto:
    - por ejemplo «Se consigue jugando en los Fractales…», «Lo dejan los fantasmas en el Pantano…», «Completa el desafío contrarreloj de Mai Trin…»;
    - se toma frase a frase;
    - se descarta lo que habla de para qué sirve («Combínalo en la Forja…», «En la Forja Mística, combina…»).
12. **Reciclar.** También entiende «Se recicla del experimento de Anochecer» y «Se recicla a partir de…», y encuentra el «Experimento "Anochecer"».
13. Notas propias nuevas para los materiales que más se repiten:
    - mineral de dragonita;
    - polvo de hematites;
    - fragmento empíreo;
    - los seis materiales de la temporada 3.

## Corregido
14. Un texto salía repetido («X · X (colección…)»). Además, los pasos de colección sin texto ahora dicen dónde mirarlos.

## Ojo con el coste
Algunas rutas cuestan ahora algo más de oro. No es que se haya encarecido nada: lo que antes salía «sin fuente» no sumaba, y ahora sí. En Crepúsculo, por ejemplo, entran 3.000 minerales de mithril que antes quedaban en el tope de profundidad: pasa de 559 a 580 de oro.

## Pruebas
- 23 pruebas nuevas (197 en total, todas pasan):
  - ciclo de promociones;
  - Bazar en el tope de profundidad;
  - texto de colección sin repetir;
  - objeto de colección suelto;
  - reciclar un experimento;
  - nota contra vendedor que cobra con objetos;
  - vendedor en monedas que te alcanzan y que no;
  - arma registrada y reciclada (una sola);
  - 14 descripciones que sí o no dicen de dónde sale algo.
- Con tu cuenta, tus precios del Bazar y tu enciclopedia real:
  - las 2.280 rutas de la tabla;
  - Aurora y Crepúsculo en la ventana de verdad.
- El ejecutable publicado arranca bien: 64 MB de RAM.
