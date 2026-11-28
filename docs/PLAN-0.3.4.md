# Alfa Wars 0.3.4 · Al instante y sin conexión

Foco: no depender del servidor de GW2 para ver tus cosas. Hasta ahora, al abrir Alfa Wars no veías tu oro, tus objetivos ni tu inventario hasta que la API respondía (3–13 s). Si la API no respondía, como pasa a menudo en los parches, no veías nada.
**Estado: 16 mejoras, todas hechas.**

## Medido con tu cuenta
| | Antes | Ahora |
|---|---|---|
| Tus datos en pantalla al abrir | 5,5 s | **0,7 s** |
| Sin conexión con la API | sin datos | tus últimos datos, con su hora |

## Tus datos de la última vez
1. Cada lectura buena de tu cuenta se guarda en tu PC (`cuenta.json`, ~100 KB, de forma segura con copia `.bak`)
2. Al abrir Alfa Wars se cargan al momento, sin esperar a la enciclopedia ni a la API
3. El oro, el reinicio, la Bóveda y los eventos del panel se pintan en cuanto llegan esos datos
4. En cuanto responde la API se sustituyen por los nuevos
5. Solo se guarda una lectura entera: si alguna parte falló, no se guarda una foto a medias
6. Como mucho se escribe cada 5 minutos (no cada minuto)
7. Los datos guardados no se vuelven a guardar como si fueran nuevos

## Nunca dar por hecho lo que ya caducó
8. Lo de hoy caduca en el reinicio diario (00:00 UTC): jefes del mundo, cofres de meta, mazmorras, artesanía diaria y Bóveda diaria
9. Lo semanal caduca en el reinicio semanal (lunes 07:30 UTC): incursiones y Bóveda semanal
10. El inventario, el oro y los logros no caducan: se ven tal cual estaban hasta que llega la lectura nueva
11. Los avisos de «¡Conseguiste…!», el historial de avance y el oro de la sesión solo se calculan con datos nuevos, nunca con los guardados

## Siempre sabes de cuándo son
12. El panel y la ventana dicen «datos guardados de las 17:35», «de ayer 22:05» o «del 20/11 08:00», en dorado, hasta que llegan los nuevos
13. Sin conexión con la API, el panel dice «API sin respuesta» y el pie de la ventana «mostrando datos de las 17:35», en rojo. Se reintenta cada minuto

## Tu clave y tu privacidad
14. Los datos guardados llevan una huella de tu clave (no la clave). Si cambias de clave o de cuenta, no se mezclan
15. Al borrar la clave en Ajustes se borran también los datos guardados

## Corregido
16. **La Bóveda contaba distinto en el panel y en la ventana** (2/5 frente a 2/4). El panel contaba las tareas visibles y la ventana el avance hacia el premio. Ahora los dos muestran el avance hacia el premio

## Pruebas
- 16 pruebas nuevas (149 en total, todas pasan):
  - se guarda y se recupera todo (inventario, dónde está cada cosa, cartera, logros, personajes);
  - con otra clave no se usan, y la clave no aparece en el archivo;
  - una versión distinta se ignora;
  - caducidad diaria y semanal, con el lunes justo antes y después de las 07:30 UTC y fechas en hora local;
  - una lectura con errores no se guarda;
  - borrar;
  - los textos «de las / de ayer / del»;
  - la Bóveda cuenta como la ventana.
- Con tu cuenta real:
  - primera vez sin datos guardados: 5,5 s;
  - segunda vez: 0,7 s, y al llegar la API pasa a «act.»;
  - con la red cortada: panel y ventana con tus datos y el aviso de sin conexión.
