# Alfa Wars 0.8.6 · Tema claro

Foco: el tema claro que quedó fuera en la 0.8.3, y lo pendiente de la 0.8.5 (guardado, trabajo pesado en el hilo de la ventana, datos sin conexión).
**Estado: 15 mejoras reales, todas hechas.** Se pidieron 1500. Estas son las que existen de verdad, contadas una a una y sin rellenar.

## Lo que se midió antes
- En el código hay unos 170 colores escritos a mano (verde de hecho, dorado del oro, rojo de aviso, rarezas, profesiones, categorías de eventos…). Todos están pensados para fondo oscuro y sobre blanco no se leían: por ejemplo, el verde de «hecho» sobre blanco tiene un contraste de ~1,7.
- En lugar de cambiarlos uno a uno, ahora pasan todos por un único sitio, que los adapta al tema.

## Mejoras

### Tema claro (1–7)
1. **Nuevo tema «Claro»** en Ajustes → Colores: fondo claro y texto casi negro. Cumple el contraste WCAG (texto 16:1, secundario 6:1).
2. **Los colores con significado se oscurecen solos, lo justo para leerse** (contraste ≥ 4,5 sobre los tres fondos del tema). El verde sigue siendo verde, el dorado dorado y lo legendario morado.
3. En el tema claro, **un acento elegido a mano que es demasiado claro** (amarillo, turquesa) se oscurece lo justo para verse.
4. El dorado del oro y el rojo de los avisos son ahora colores del tema, también en el panel del juego.
5. **Cambiar entre claro y oscuro se ve al momento**, también en lo dibujado desde el código.
6. Las listas (rarezas en la Enciclopedia, fuentes en la ruta) también cambian al momento. Al probarlo se vio que se quedaban con el color del tema anterior.
7. **Los reinicios salen a su hora exacta**: «a las 18:00» y no «a las 17:59» (los segundos sobrantes se colaban en la cuenta).

### Ligera y sin tirones (8–12)
8. **Tus ajustes se guardan juntos**, 0,6 s después del último cambio, en vez de reescribir el archivo entero en cada cambio de pestaña, objeto elegido o casilla. Lo pendiente se guarda al cerrar Alfa Wars, al apagar Windows y antes de cada copia de seguridad.
9. Revender: leer y guardar la foto del Bazar (~1 MB) y evaluar ~29.000 precios se hace fuera del hilo de la ventana.
10. Fabricar para ganar: el cálculo de miles de recetas con sus intermedios se hace fuera del hilo de la ventana.
11. **El buscador prepara su vocabulario de erratas al crearse**, en segundo plano. Antes se montaba con la primera errata, congelando la ventana.
12. Cada palabra desconocida se compara solo con las de largo parecido, y los prefijos se buscan en una lista ordenada. Antes se recorrían ~50.000 palabras.

### Tus datos sin conexión (13–15)
13. **Colección: si una categoría falla al leerse, se toma de la copia guardada.** Antes quedaba vacía, «Qué te falta» te proponía comprar aspectos o minis que ya tienes y la copia guardada se pisaba con menos categorías.
14. «Qué me falta que pueda comprar barato» deja fuera las categorías que no se pudieron leer, y lo dice.
15. Nombres e iconos de objetos, rasgos y habilidades: pasados 14 días se vuelven a pedir, pero sin conexión se usan los viejos (antes salían sin nombre).

## Lo que queda
- Cargar los iconos fuera del hilo de la ventana. No se ha medido si se nota; desde esta versión ya salen de la copia del PC y a tamaño reducido.
- Que el panel diga el porcentaje de la actualización semanal de la enciclopedia.
- «Puedes desbloquear ya» con una categoría sin leer.

## Pruebas
- 527 pruebas, todas pasan. 13 son nuevas (`PruebasClaro086`, `PruebasGuardado086`), y la prueba de contraste de cada tema suma el claro:
  - cada color con significado se lee sobre los fondos del tema claro y no pierde su tono;
  - el oro y el rojo del tema claro se leen, y en los oscuros siguen igual;
  - los reinicios caen a su hora exacta.
- La prueba de los acentos ahora mira el acento ya adaptado al tema.
- Arnés `tema086` con tu cuenta real:
  - arranca con el tema claro;
  - recorre Inicio, Hoy, Eventos, Oro, Objetivos, Personajes, Logros, la ficha de un legendario y el panel;
  - cambia en vivo de claro a Jauría y vuelta.
- Arnés `tema084`: todas las pestañas, y el registro queda sin errores.
