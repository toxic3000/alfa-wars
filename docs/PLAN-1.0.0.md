<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/marca/logo.png" width="112" alt="Alfa Wars">

# 🐺 Alfa Wars 1.0

### Tu compañero para Guild Wars 2 · La Jauría

**La primera versión estable.** Un panel encima del juego, tus diarios de un vistazo, rutas completas hasta tu próxima legendaria y todo para ganar oro, revisado a fondo en 17 versiones de pulido.

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/inicio.png" width="860" alt="Alfa Wars 1.0">

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** · Windows 10 y 11 · sin permisos de administrador

</div>

---

## ✨ Lo que trae

| | |
|---|---|
| 🐺 **Panel encima del juego**<br>Próximos jefes, tu guía con flecha, tu objetivo, oro y Bóveda del Brujo. Se oculta solo con el mapa, en las cargas o si cambias de ventana. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/panel.png" width="280"> |
| ☀ **Hoy**<br>Reinicios, Bóveda diaria y semanal con «¡Reclámala!», jefes, cofres, mazmorras, incursiones y tus pendientes. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/hoy.png" width="420"> |
| ⏰ **Eventos a tu hora**<br>Metaeventos y jefes del mundo en tu hora local, favoritos con aviso, tren de jefes y punto de ruta para copiar. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/eventos.png" width="420"> |
| 🎯 **Rutas hasta tu legendaria**<br>Recetas, Forja Mística, vendedores, colecciones y Bazar, contando lo que ya tienes. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/ficha-legendaria.png" width="420"> |
| ◉ **Oro que de verdad se paga**<br>Valor de tu cuenta, qué vender, qué fabricar y un plan de reventa, ya sin el 15 % del Bazar. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/oro-resumen.png" width="420"> |
| ⚔ **Personajes y logros**<br>Equipo, atributos, build, qué falta para ascendido, logros casi hechos y colecciones que puedes terminar comprando. | <img src="https://github.com/toxic3000/alfa-wars/raw/v1.0.0/docs/capturas/personajes.png" width="420"> |

> Capturas de una cuenta real con el **modo para retransmitir**: la cuenta y los personajes salen como «cuenta oculta» y «Personaje 1, 2…».

## 📖 Manual en 10 idiomas

Español (México y España), English, Deutsch, Français, Português (Brasil), Русский, 한국어, 简体中文 y 繁體中文. Están en [`docs/manual`](https://github.com/toxic3000/alfa-wars/tree/v1.0.0/docs/manual) y también aquí abajo, en «Assets». La app está en español; el manual te dice el nombre en pantalla de cada botón.

## 🛠 Pulido para la 1.0

Además de lo que trajeron la 0.9.1 a la 0.9.17, esta versión:

- **Instalador:** bienvenida nueva con lo que hace Alfa Wars de un vistazo. Si una página tiene más avisos de la cuenta, se desplaza en vez de cortarse, y cada página empieza arriba.
- **Asistente de bienvenida:** muestra la versión. Sus cuatro pasos explican cómo funciona con el juego.
- **Textos de toda la app revisados uno a uno** (45 cambios):
  - los mismos nombres para lo mismo: «clave de API», «JcJ / McM», «disciplina», «meta-evento», «este equipo»;
  - textos que apuntaban a botones que no existían («Ajustes → Diagnóstico → Abrir el registro»);
  - el glosario: «Arco del León», qué materiales son de 1 al día;
  - el menú del panel con los mismos nombres que Ajustes;
  - atajos escritos igual en todas partes;
  - casillas demasiado largas, acortadas.
- **Oro → Tu valor día a día:** la raya que separa los días contados de otra forma ya no da un motivo de hace varias versiones.
- **Revisión independiente de la 0.9.17 y de la 1.0.** Salieron 6 cosas y una nota. Se arreglaron 5 y la nota; la que no, está en «Lo que queda». Una es la del instalador de arriba (cada página empieza arriba); las demás:
  - F5 ya no dice «✔ actualizada» antes de que empiece la relectura;
  - tu cuenta se vuelve a guardar aunque una parte de la API falle en dos lecturas seguidas, si cada vez es una parte distinta;
  - comparar personajes muestra en el título el mismo «Personaje N» que la lista;
  - un guardado pedido justo al cerrar ya no se pierde;
  - «Alfa Wars sigue abierto» ya no se pierde si el panel está oculto y no hay icono junto al reloj.

## 🔒 Tu cuenta, a salvo

- La clave de API se guarda cifrada con tu usuario de Windows y solo viaja a la API oficial.
- El modo para retransmitir oculta los nombres de tu cuenta, tus personajes y tu gremio en todo lo que se ve.
- Solo lectura: lo que GW2 publica para programas externos (MumbleLink) y la API oficial. No toca el juego ni automatiza nada.

## Lo que queda (y por qué)

- **Si cambiaste de cuenta con la 0.9.16,** los días del historial de oro de antes de esa versión pueden contar como de la cuenta que tienes ahora: no hay forma de saber de cuál eran. A partir de la 0.9.17 cada día lo guarda.
- **Las incursiones se agrupan por zona, no por «Ala 1…8»:** no pude confirmar los nombres oficiales en español de cada ala.
- **La app está solo en español.** El manual, en 10 idiomas (18–20 páginas cada uno). Las traducciones las hizo una IA con los términos oficiales del juego donde existen; aún no las ha revisado nadie nativo. Se regeneran con `python -I tools/manual.py` (ver `docs/manual/LEEME.md`).
- No se probó jugando. Todo lo demás, con 708 pruebas automáticas, revisiones independientes del código, capturas de cada pantalla y sesiones medidas de 10 minutos (sin fugas de memoria).

## Pruebas

- **708 pruebas, todas pasan.** Se ajustaron 2 a los textos nuevos («JcJ», «meta-evento»).
- **Capturas** de todas las pestañas, el instalador (en su modo «/capturas», que no instala nada) y el asistente.
