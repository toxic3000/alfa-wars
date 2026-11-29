# Alfa Wars 0.3.5 · Un buscador que entiende lo que escribes

Foco: el buscador de la Enciclopedia, que es la puerta de entrada a las rutas y los objetivos. Antes de cambiar nada se probó con búsquedas reales sobre los 74.527 objetos.
**Estado: 15 mejoras, todas hechas.**

## Medido con tu enciclopedia
| Búsqueda | Antes | Ahora |
|---|---|---|
| «Glob of Ectoplasm» (como en la wiki o en los vídeos) | 0 resultados | **Pegote de ectoplasma** y los 3 parecidos |
| «mystic coin», «Gift of Mastery» | 0 | Moneda mística, Don del dominio |
| «amaneser» (errata) | 0 | «Nada con amaneser: mostrando amanecer», 14 resultados |
| «piedra filozofal» | 0 | Piedra filosofal |
| «[&AgH1WQAA]» (código de chat pegado del juego) | 0 | el objeto exacto |
| «19721» (número de objeto) | 0 | Pegote de ectoplasma |
| Tiempo por búsqueda | 50–70 ms | **~2,5 ms** |

## El buscador
1. **Nombres en inglés.** Se busca también por el nombre en inglés, y el resultado lo muestra junto al español («Pegote de ectoplasma · Glob of Ectoplasm»)
2. La ficha del objeto enseña también su nombre en inglés
3. **Palabras en cualquier orden.** «ectoplasma pegote» encuentra «Pegote de ectoplasma»
4. **Erratas.** Si no hay nada, se corrige cada palabra por la más parecida (1 letra; 2 en palabras largas) y se avisa de qué se buscó. No inventa: si no hay nada parecido, no muestra nada
5. Las palabras a medio escribir («ectopl») no se «corrigen»
6. **Códigos de chat.** Pega un objeto enlazado del chat del juego y sale ese objeto
7. **Número de objeto.** El de la wiki o la API, primero de la lista
8. Mejor orden:
   - nombre exacto;
   - empieza igual;
   - todas las palabras al principio de una palabra;
   - las palabras dentro del nombre.
   A igualdad, primero la rareza más alta y el nombre más corto; en español antes que en inglés
9. Sin tildes, mayúsculas ni signos, como antes, pero ahora con un índice ya preparado: **20 veces más rápido**

## Sin pesar mientras juegas
10. El índice (~20 MB) se prepara en segundo plano al abrir la Enciclopedia: la ventana no se congela
11. Se suelta al ocultar o cerrar la ventana (medido: de 75 a 54 MB). El panel del juego nunca lo carga
12. Los nombres en inglés se descargan una sola vez en segundo plano, despacio a propósito (~4 min, 560 KB en tu PC). Se renuevan con la enciclopedia cada semana
13. Mientras no estén, el buscador funciona igual en español y avisa de que se están descargando

## Corregido
14. Las búsquedas recientes guardan el nombre en español, sin el inglés añadido
15. La ficha muestra el nombre limpio aunque el resultado viniera del inglés

## Pruebas
- 25 pruebas nuevas (174 en total, todas pasan):
  - normalizar;
  - sin tildes;
  - palabras en cualquier orden;
  - inglés;
  - lo exacto primero;
  - español antes que inglés;
  - código de chat y número;
  - códigos que no son de objeto;
  - erratas en español e inglés;
  - no inventar;
  - palabras a medio escribir;
  - filtros;
  - sin nombres en inglés;
  - distancia de edición.
- Con tu cuenta y tu enciclopedia real: las búsquedas de la tabla, en la ventana de verdad (con tu ×215 de pegotes)
