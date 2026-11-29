# Alfa Wars 0.5.6 · Sin dependencias y con plan B

Foco: que la app no dependa de nada que no sea obligatorio, y que siga funcionando cuando falla una conexión.
**Estado: 14 mejoras, todas hechas.**

## Lo que se encontró
1. **Un solo paquete de terceros** (System.Security.Cryptography.ProtectedData), usado solo para cifrar la clave. Ningún add-on del juego.
2. **Si el Bazar fallaba** (500, 503, sin red), todos los precios del lote se ponían a 0, como si nada se vendiera: las rutas y el oro se veían mal.
3. **Los precios del Bazar vivían solo en memoria**: al abrir la app había que esperar a la API, y sin red no había ninguno.
4. **Dos clientes de precios distintos** (Bazar y Catálogo) pedían los mismos objetos dos veces y cada uno guardaba los suyos.
5. **Los iconos se bajaban de render.guildwars2.com cada vez**: sin conexión, todo sin imágenes.
6. **Tu colección y tus personajes** no tenían copia: sin API, la pestaña quedaba vacía.
7. **Personajes volvía a pedir characters?ids=all** aunque la cuenta lo acababa de leer (3–6 s de espera).

## Mejoras
1. **Fuera ProtectedData**: la clave se cifra con DPAPI de Windows directamente (crypt32). La clave que ya tenías se sigue leyendo igual.
2. **Un fallo del Bazar ya no pone los precios a 0**: se siguen usando los que había.
3. **Sin red** (excepción), igual: se marca y se siguen usando los guardados.
4. **Precios guardados en el PC** (`precios-bazar.json`, últimos 7 días, como mucho una escritura por minuto).
5. **Las rutas arrancan con esos precios**, sin esperar a la API.
6. **Un solo cliente de precios** para rutas, Oro y fichas.
7. **Los precios que fallan se reintentan** en la siguiente consulta, en vez de quedarse a 0.
8. **Oro avisa** «⚠ El Bazar no responde: precios guardados del …».
9. **Iconos guardados en el PC** (`iconos\`): se bajan una vez y sirven sin conexión.
10. **Tope de 60 MB** para esa carpeta (se vacía al arrancar si lo pasa).
11. **Copia de tu colección** (`coleccion.json`) y aviso en la tarjeta si se usa.
12. **Personajes reutiliza la lectura de la cuenta** (ahorra 3–6 s al abrir la pestaña).
13. **Copia de tus personajes** (`personajes.json`) y aviso en el resumen si se usa.
14. **La hora de los precios se lee sin riesgo** desde varios hilos a la vez.

## Pruebas
- 4 pruebas nuevas (317 en total, todas pasan): DPAPI ida y vuelta, un blob manipulado falla, rutas de iconos, el proyecto no tiene paquetes de terceros.
- La clave real guardada se descifra con el nuevo código.
- Las 11 pestañas en la ventana de verdad: sin errores ni textos rotos; se crean las 4 copias en el PC.
