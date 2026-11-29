# Alfa Wars 0.7.8 · Un instalador más seguro

Foco: lo primero que ve quien descarga Alfa Wars, el instalador, y lo último, el desinstalador. Se revisaron con su modo de capturas (`/capturas`), que enseña las páginas sin instalar ni desinstalar nada.
**Estado: 8 mejoras, todas hechas.**

## Lo que se encontró
1. **Fallo real: «Atrás» y luego «Siguiente» rompía la página de Opciones.** Las casillas se crean una vez y se reutilizan, y WPF no deja poner un control en dos sitios: al volver a Opciones saltaba un error y la página quedaba mal. Salió porque el propio modo de capturas fallaba al pasar dos veces por la misma página.
2. **Riesgo: instalar en una carpeta que ya existía y no era de Alfa Wars** (con «Cambiar…») la apartaba y, si la instalación iba bien, la borraba con lo que tuviera dentro.
3. **Riesgo: el desinstalador borraba la carpeta que dijera el registro** sin comprobar que fuera la de Alfa Wars.
4. No se comprobaba si había sitio en el disco (el programa ocupa ~158 MB) ni se decía cuánto ocupa.
5. Instalar una versión más vieja encima de una más nueva no avisaba.
6. «Borrar también mis ajustes…» al desinstalar también borra la API key guardada, y no lo decía.
7. El modo de capturas enseñaba los botones equivocados en la última página y no fotografiaba el desinstalador.

## Mejoras
1. **Arreglado el ida y vuelta por Opciones**: los controles reutilizados se sueltan de la página anterior antes de ponerlos en la nueva (también la barra de progreso, «Abrir Alfa Wars ahora» y la casilla del desinstalador).
2. **No se instala en una carpeta ajena**: si existe, tiene cosas y no es una instalación de Alfa Wars, se dice y no se toca.
3. **El desinstalador solo borra la carpeta si tiene AlfaWars.exe.**
4. **Se comprueba el espacio libre** antes de instalar, con un mensaje claro si falta.
5. Opciones dice cuánto ocupa y cuánto queda libre en ese disco, y que tus ajustes van aparte.
6. **Aviso al instalar una versión más vieja** que la que tienes (tus ajustes se conservan).
7. La casilla del desinstalador menciona la API key.
8. El modo de capturas recorre Atrás → Siguiente, enseña los botones de verdad en «Listo» y fotografía también el desinstalador; y novedades de esta versión en Inicio.

## Pruebas
- 8 pruebas nuevas (446 en total, todas pasan): versión más nueva o no, carpeta ajena (vacía, con cosas, con una instalación anterior, que no existe) y espacio en disco (incluido no poder saberlo).
- Capturas del instalador (4 páginas, con la ida y vuelta) y del desinstalador (2), sin errores en el registro y sin tocar la instalación ni el registro de Windows.
- No se probó una instalación real (habría creado accesos directos y entradas en el registro de este PC).
