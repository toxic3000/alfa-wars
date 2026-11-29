# Alfa Wars 0.6.4 · Sin conexión, de verdad

Foco: el plan B de la 0.5.6 se probó pieza a pieza. Aquí se prueba la app entera sin red: un proxy que no existe hace fallar todas las conexiones del proceso, y se recorren las 11 pestañas, las 7 secciones de Oro y dos fichas, buscando errores, mensajes técnicos y datos inventados. También el instalador de verdad, 40 s sin red.
**Estado: 11 mejoras, todas hechas.**

## Lo que se encontró
1. **Revender, sin conexión, marcaba las 5.000 reventas como «⚠ no se vendió ninguno».** Comparaba los precios guardados (que no cambian) con la foto anterior: un dato inventado.
2. **Leer el Bazar entero sin red intentaba las 145 consultas una tras otra**: a los 15 s seguía en «16 %». Si la API se cuelga en vez de rechazar, con 30 s de espera por consulta serían varios minutos.
3. **Tus órdenes y Revender enseñaban el error de Windows tal cual**: «No se puede establecer una conexión ya que el equipo de destino denegó expresamente dicha conexión. (127.0.0.1:9)».
4. Sin conexión, Revender se cortaba entero al no poder leer tu historial.
5. La primera vez sin red y sin datos guardados, el panel del juego enseñaba también el mensaje técnico.
6. Lo que ya estaba bien: Inicio, Cuenta y Personajes avisan de que son datos guardados y de cuándo; el exe aguanta sin red (no se cierra, 2,5 s de CPU en 40 s) y arranca con tus datos al momento.

## Mejoras
1. **Sin conexión no se mide lo vendido**: Revender lo dice y no marca nada como «no se vendió».
2. **Lo vendido se mide solo con precios leídos después de la foto anterior** (también con conexión: un precio que viene del disco no dice nada de lo que pasó después).
3. **Cortocircuito del Bazar**: si una consulta de precios falla por la red, no se vuelve a intentar durante 1 minuto y se usan los precios guardados. Sin red, Revender pasa de 145 intentos a 1.
4. La lista de objetos del Bazar tampoco se pide en ese minuto: se usan los que hay guardados.
5. **Oro dice «⚠ Sin conexión con la API de GW2: se enseña lo que hay guardado»** en vez del mensaje técnico (que va al registro).
6. **Revender sin conexión sigue funcionando**: solo la tarjeta de tus reventas dice que no se puede leer el historial.
7. **Tus órdenes sin conexión**: un aviso claro.
8. **Tus órdenes e historial de la última lectura buena** se siguen enseñando si se cae la conexión, con su hora.
9. **El panel del juego sin datos guardados y sin red** dice «API sin respuesta: revisa tu conexión (se reintenta cada minuto)».
10. El registro anota el fallo del Bazar una vez, no 145.
11. El cálculo de lo vendido es una función aparte, con pruebas.

## Pruebas
- 4 pruebas nuevas (353 en total, todas pasan): con precios nuevos se mide lo vendido; sin conexión no; con precios de antes de la foto no; una foto de menos de 10 minutos o de más de un día no vale.
- La app entera sin red (proxy inexistente), con tu cuenta guardada: 11 pestañas, 7 secciones de Oro y 2 fichas. Solo quedan avisos claros de «datos guardados» o «sin conexión».
- El exe sin red durante 40 s: no se cierra, arranca con tus datos guardados, 2,5 s de CPU.
- Las secciones de Oro con red: igual que antes.
