<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.8.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.8

### Más cómoda: tarjetas plegables y deshacer

Camino de la 2.0: después de las búsquedas, los planes y el seguimiento, la interfaz.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 🧩 Tarjetas plegables

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.8.0/docs/capturas/hoy-plegadas.png" width="720" alt="Tarjetas plegadas en Hoy">

**Antes:** Hoy era una pared de tarjetas, y no todas le sirven a todo el mundo. A quien solo juega McM no le hacen falta las incursiones, y al revés.

**Ahora:**
- **un clic en el título de cualquier tarjeta la pliega** o la despliega (o Intro/Espacio con el teclado). Vale en Hoy, Cuenta, Oro, Personajes…;
- **se queda como la dejaste**, aunque cierres Alfa Wars;
- **una tarjeta plegada no ocupa el alto de la de al lado**;
- **en Hoy, un botón despliega todas** las que plegaste allí;
- si el plan te lleva a una tarjeta plegada («Ir →»), **se despliega sola**.

## ↶ Deshacer (Ctrl+Z)

Lo que quitas sin querer **se puede recuperar durante 10 segundos** con el botón «Deshacer» de la barra de abajo o con **Ctrl+Z**:
- un pendiente, o «quitar los hechos»;
- algo de tu rutina diaria;
- una sesión de farmeo del historial;
- algo que quitaste del plan con ✕.

Vuelve a su sitio sin pisar lo que hayas añadido mientras tanto.

## ⌨ Más claro

- **F1** te lleva a los atajos de teclado, que ya incluyen Ctrl+K, la búsqueda de cada pestaña y Ctrl+Z.
- **Cada pestaña dice para qué sirve** al pasar el ratón, además de su atajo.
- **Inicio → Objetivos** cuenta los que tienes en marcha (antes contaba también los conseguidos y decía «objetos»).
- **Logros:** sin resultados, te dice qué probar; y «Los que sigues», vacío, cómo seguir uno.
- **Arreglado:** un objetivo cuyo logro ya no está en la enciclopedia nueva podía romper la lista de tus objetivos.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **Las tres Bóvedas (diaria, semanal y especial) se plegaban juntas.**
- **Deshacer «quitar los hechos» borraba un pendiente** que hubieras añadido justo después.
- **«Desplegar» en Hoy desplegaba también tarjetas de otras pestañas.**
- **El lector de pantalla no se enteraba** de que una tarjeta se había plegado.
- **El texto de atajos de la Ayuda** no hablaba de F1 ni de Ctrl+Z.

## Lo que queda

- **Las tarjetas cuyo título cambia de nombre** (por ejemplo «Plantilla 2 «nombre»») se recuerdan por su título entero: si cambias el nombre de la plantilla, vuelve a salir desplegada.

## Pruebas

- **758 pruebas, todas pasan. 8 son nuevas:** una tarjeta plegada se reconoce aunque cambien sus cifras, y las tres Bóvedas son tarjetas distintas.
- **Captura de una cuenta real en modo retransmitir:** Hoy con dos tarjetas plegadas.
