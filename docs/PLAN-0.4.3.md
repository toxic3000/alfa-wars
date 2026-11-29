# Alfa Wars 0.4.3 · Todo lo que es tuyo

Foco: qué objetos cuenta Alfa Wars como tuyos. Lo usan casi todas las pestañas: las rutas (lo que ya tienes no hay que conseguirlo), «¿dónde lo tengo?», el valor de la cuenta y qué vender. Hasta ahora se contaban el banco, el almacén de materiales, el inventario compartido y las bolsas de los personajes. Faltaban tres sitios:
- lo que llevan **puesto** tus personajes (en cualquier plantilla de equipo), y las propias bolsas;
- la **armería legendaria**;
- lo que espera en la **entrega del Bazar** (comprado pero sin recoger).

**Estado: 4 mejoras, todas hechas.**

## Medido con tu cuenta
| | 0.4.2 | 0.4.3 |
|---|---|---|
| Objetos distintos que cuenta como tuyos | 719 | **879** |
| Unidades puestas (equipo y bolsas) | sin contar | **241** |
| Rutas de legendarias y ascendidos que usan algo tuyo más | — | 8 de 2.280 (−60 o en total) |
| Valor de la cuenta y «qué vender» | 727 o / 262 | **igual** (727 o / 262) |

Las rutas que cambian son las de los abalorios ascendidos infundidos: ahora cuentan el anillo que ya llevas puesto (Sello real de Doric, Anillo de dedo entero de Palawa Joko, Sortija de la Niebla). Tu cuenta no tiene nada en la armería legendaria ni en la entrega, pero quien lo tenga lo verá contado.

## Mejoras
1. **Lo que llevas puesto cuenta como tuyo**, en cualquier plantilla de equipo, igual que las bolsas. En «¿dónde lo tengo?» sale como «Tosiic (puesto)». Lo que viene de la armería legendaria se cuenta una sola vez, en la armería.
2. **Armería legendaria**: cada legendaria desbloqueada cuenta como tuya. Una ruta ya no te pide fabricar una legendaria que tienes en la armería.
3. **Entrega del Bazar**: lo comprado que aún no recogiste cuenta como tuyo.
4. **Nunca se sugiere vender lo que llevas puesto ni la armería.** Tampoco suma en «si vendes ya» ni en el valor de la cuenta, que quedan igual que antes. Los huecos que liberarías al vender tampoco cuentan lo que llevas puesto.

## Pruebas
- 7 pruebas nuevas (266 en total, todas pasan):
  - qué lugares no se venden;
  - unidades no vendibles;
  - una ruta que usa lo puesto y lo de la entrega.
- Con tu cuenta leída en vivo:
  - las cifras de arriba;
  - las 2.280 rutas comparadas con la cuenta guardada por la 0.4.2;
  - la pestaña Oro, que queda igual.
