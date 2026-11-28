# Alfa Wars 0.3.3 · Ligera junto al juego

Foco: que Alfa Wars pese lo mínimo mientras juegas. Primero se midió dónde se iban la memoria y el tiempo, y solo se cambió lo que la medición justificaba.
**Estado: 17 mejoras, todas hechas.**

## Lo que se midió (con tu cuenta)
- Al arrancar, Alfa Wars ocupaba ~280 MB de RAM, pero después del arranque solo usa de verdad unos 45 MB. El resto (descomprimir la enciclopedia, leer tu cuenta, preparar el código) se usa una vez y se quedaba ocupando RAM.
- La enciclopedia ocupaba 79 MB en el montón de .NET. Gran parte eran textos repetidos: 74.500 objetos con solo 22.300 iconos distintos, y los nombres se guardaban otra vez en minúsculas.
- Leer tu cuenta tarda 3–5 s, y el cuello de botella está en el servidor de GW2:
  - personajes: ~4 s y 165 KB;
  - materiales: hasta 3 s.
  La API dice que los personajes solo cambian cada 5 minutos, pero se pedían cada minuto.

## Memoria
1. **Al terminar de arrancar se devuelve a Windows la RAM que solo hacía falta para arrancar**: de ~240 MB a ~45–60 MB mientras juegas (medido con el exe publicado)
2. Lo mismo al cerrar u ocultar la ventana principal (a los 5 s): lo que ocupó la enciclopedia o las imágenes vuelve a Windows
3. Lo mismo tras la actualización semanal de la enciclopedia
4. Si después hace falta algo (abrir la ventana, buscar), Windows lo vuelve a cargar solo
5. **Enciclopedia más ligera: de 79 a 57 MB.** Iconos, nombres, tipos, rarezas y descripciones repetidos se guardan una sola vez
6. El índice por nombre ya no copia los 74.500 nombres en minúsculas: compara sin distinguir mayúsculas
7. Se probaron dos ajustes del recolector de memoria de .NET (sin recolección concurrente y «conservar memoria»): no cambiaban nada medible, así que no se aplicaron

## Red y tiempo
8. **Los personajes se reutilizan 5 minutos**, como indica la propia API: ~165 KB y una petición lenta menos cada minuto mientras juegas
9. «Actualizar» (o F5) lo pide todo de nuevo al momento
10. Los permisos de la clave se comprueban al empezar y cada 30 minutos, no en cada lectura (una petición menos por minuto). Si la API rechaza la clave, se vuelven a comprobar
11. Respuestas de la API comprimidas (gzip/brotli)
12. Las respuestas se interpretan directamente según llegan, sin copiarlas antes enteras a un texto

## Diagnóstico honesto
13. Ajustes → Diagnóstico separa:
    - la RAM en uso (lo que ve el Administrador de tareas);
    - la memoria reservada;
    - el montón de .NET.
14. Muestra cuándo se liberó memoria por última vez y de cuánto a cuánto. La cifra se toma a los 10 s, porque justo después sale engañosamente baja
15. El registro de arranque anota la RAM antes y después de soltar lo del arranque

## Tus datos
16. **Las pruebas automáticas ya no escriben en tu carpeta de datos.** Antes dejaban en tu registro avisos falsos de «ajustes.json dañado». Ahora usan una carpeta temporal que se borra sola
17. Los programas de prueba también respaldan y restauran tu copia `.bak` (antes quedaba ahí un dato del juego simulado; ya se dejó igual que tu archivo real)

## Pruebas
- 9 pruebas nuevas (133 en total, todas pasan):
  - las pruebas no usan tu carpeta y su registro va a la temporal;
  - los textos del catálogo se comparten;
  - buscar por nombre no distingue mayúsculas;
  - los personajes se reutilizan 5 minutos y no valen para otra clave;
  - lo demás se pide siempre;
  - «Actualizar» olvida lo guardado;
  - permisos;
  - el texto de memoria.
- Exe publicado probado con tu cuenta: arranca, lee tus 8 personajes y 719 objetos igual que antes, y pasa de 240 MB a ~45–60 MB de RAM

## Lo que no mejora (y por qué)
- La primera lectura de la cuenta sigue tardando lo que tarde el servidor de GW2 (3–5 s, a veces más). No depende de Alfa Wars.
- La memoria reservada (~170 MB) no baja tanto como la RAM: es memoria que Windows ya no tiene en RAM.
