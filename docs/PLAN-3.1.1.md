<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v3.1.1/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 3.1.1

### El desinstalador vuelve a funcionar

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

Una versión pequeña, con un solo arreglo. Lo demás es igual que en la [3.1.0](https://github.com/toxic3000/alfa-wars/releases/tag/v3.1.0).

## 🧹 Desinstalar

- **El fallo:** al pulsar «Desinstalar», salía «No se pudo desinstalar: el subproceso que realiza la llamada no puede obtener acceso a este objeto porque el propietario es otro subproceso». No se quitaba nada.
- **Por qué:** la casilla «borrar también mis datos» se leía desde un hilo que no era el de la ventana, y WPF no lo permite. Pasaba en la 3.0 y en la 3.1.
- **Ahora:** la casilla se lee antes, en el hilo de la ventana, y la desinstalación sigue igual:
  - quita el programa, los accesos directos y el arranque con Windows;
  - tus datos se quedan, salvo que marques la casilla.
- **Si tienes la 3.0 o la 3.1 instalada:** el arreglo va en el programa nuevo. Instala esta versión encima (actualiza) y, si quieres desinstalar, hazlo después.

## Lo que queda

- Sigue pendiente validar en el juego lo de la 3.1: el sitio del lobo, si la ruta cuadra en el mapa y el minimapa, y el mensaje del León Negro.

## Pruebas

- **817 pruebas, todas pasan.** La nueva revisa todo el código: ningún trabajo en segundo plano puede leer un control de la ventana (casillas, textos, listas). Falla con el código de la 3.1.0 y pasa con el arreglo.
- **La desinstalación real no se ha probado de punta a punta.** El programa no se desinstala en las pruebas, para no tocar tu instalación. La 3.0 de tu equipo se quitó a mano con los mismos pasos que hace el desinstalador, y tus datos siguen intactos.
