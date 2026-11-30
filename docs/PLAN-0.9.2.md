# Alfa Wars 0.9.2 · Encuentra cualquier cosa

Foco: llegar a cualquier cosa escribiendo su nombre (sobre todo para quien juega mucho) y poder retransmitir sin enseñar tu cuenta. También se cerraron dos pendientes de la 0.9.1.

**Estado: 12 mejoras reales, todas hechas.** Se cuentan una a una, sin rellenar. Lo que no se hizo está al final.

## Medido primero (0.9.1, con tus datos, 3 arranques de 30 s)
| | 0.9.0 | 0.9.1 |
|---|---|---|
| Panel visible | 565–610 ms | 541–591 ms |
| RAM | 64–75 MB | 62–71 MB |
| Memoria privada | 183–196 MB | 180–186 MB |

«Tu plan de hoy», la paleta y las explicaciones no hacen más lento el arranque. La lectura de la cuenta depende de la API: de 3,6 s a 6,7 s.

## Mejoras

### Ctrl+K encuentra cualquier cosa (1–6)
1. **Objetos por su nombre:** los 3 mejores, y al elegir uno se abre su ficha en la Enciclopedia.
2. **Logros y colecciones por su nombre:** se abre su ficha en Logros.
3. **Mapas por su nombre:** abre Guías con ese mapa elegido. Si tus filtros lo escondían, se quitan.
4. **Eventos y jefes por su nombre**, en español o en inglés («triple» encuentra «Problema x3»). Abre Eventos ya filtrado.
5. El nombre exacto sale primero y los nombres repetidos salen una sola vez.
6. **«Recientes»:** al abrir la paleta, lo último que usaste sale arriba (hasta 5). Las búsquedas y las palabras del glosario no se guardan ahí.

Con tu cuenta, «reina» encuentra objetos, logros, el mapa Valle de la Reina y el evento Reina karka. «tequatl» encuentra su evento y su logro.

### Tu plan de hoy (7)
7. **El próximo jefe sale con su mapa aunque no hayas abierto Eventos.** Pendiente de la 0.9.1: «Problema x3» salía sin mapa. Ahora el plan carga solo los nombres de los puntos de ruta.

### Modo para retransmitir (8–12)
Se activa en Ajustes → Cuenta. Pendiente de la 0.9.0.

8. **Tu cuenta sale como «cuenta oculta»** en la ventana: cabecera, barra de abajo y asistente.
9. **Lo mismo en el panel del juego.**
10. **La clave se pega en una caja de puntos**, con los colores del tema.
11. La ventana de la clave ya no enseña sus 4 últimos caracteres.
12. Al guardar la clave, el aviso no dice el nombre de la cuenta.

Si ya usabas Alfa Wars, el modo empieza apagado y todo se ve como antes.

## Lo que queda
- Los nombres de tus personajes se siguen viendo en el modo para retransmitir. Ya salen encima de su cabeza en el juego, pero se puede añadir.
- La paleta no encuentra recetas, monedas de la cartera ni tus personajes.
- Explicaciones por sección (por ejemplo, cada parte de Oro), no solo por pestaña.
- Lo que queda de la 0.9.0: desafíos de héroe por id, favoritos si la wiki renombra, y que el instalador espere a versiones muy viejas.

## Pruebas
- **608 pruebas, todas pasan. 9 son nuevas:**
  - buscar por nombre: lo mejor primero, el nombre exacto, sin repetir, sinónimos en inglés, «qué es» no busca en tus datos;
  - recientes: como mucho 5, sin repetir, sin glosario ni búsquedas;
  - el modo para retransmitir y los recientes se guardan, y una versión anterior lo trae apagado.
- **Arnés `plan092` con tu cuenta** (tus archivos se restauran después):
  - el plan con el mapa del jefe;
  - la paleta con «reina», «mithril», «tequatl» y «sierpes»;
  - elegir un mapa, un evento, un logro y un objeto lleva a su pestaña y a su ficha;
  - los recientes;
  - el modo para retransmitir en la cabecera y en la barra de abajo;
  - la ventana de la clave con la caja de puntos y sin los 4 últimos caracteres.

  El registro quedó sin errores.
- La ventana de la clave solo se abrió en el arnés: no se probó ni se guardó ninguna clave.
