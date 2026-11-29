# Alfa Wars 0.6.3 · Teclado y accesibilidad

Foco: usar la ventana sin ratón y con lector de pantalla.
**Estado: 15 mejoras, todas hechas.**

## Lo que se encontró
1. **Con Tab no se veía dónde estaba el foco.** Las plantillas propias de botones, pestañas y casillas no lo marcaban, y el recuadro de Windows es negro punteado: invisible sobre el fondo oscuro.
2. **Las teselas de Inicio no se podían usar con teclado**: no recibían el foco ni respondían a Enter.
3. **Ctrl + 1…9 solo llegaba a 9 de las 11 pestañas** (Guías y Ajustes no tenían atajo), y no había forma de ir a la pestaña siguiente ni de recorrer las 7 secciones de Oro.
4. **Ningún botón de solo icono (⧉, 👁, 🎯, ✕…) tenía nombre** para un lector de pantalla: leía el símbolo.
5. El deslizador de opacidad no decía su valor, y al arrastrar un deslizador los ajustes se guardaban en el disco en cada paso.

## Mejoras
1. **Foco visible**: recuadro verde discontinuo en botones, pestañas y casillas.
2. Los botones con borde lo ponen verde al tener el foco.
3. Las pestañas se iluminan al tener el foco.
4. **Teselas de Inicio con teclado**: se llega con Tab, se marcan y se abren con Enter o Espacio.
5. Las teselas tienen nombre para lectores de pantalla (su título).
6. **Los botones de solo icono se llaman como su ayuda** («Copiar el nombre para buscarlo en el Bazar»). En Oro → Revender: 0 de 146 botones sin nombre.
7. Los deslizadores de opacidad y tamaño del texto tienen nombre.
8. **Ctrl + 0 abre Guías y Ctrl + , abre Ajustes**: todas las pestañas tienen atajo.
9. **Ctrl + Tab y Ctrl + Mayús + Tab**: pestaña siguiente o anterior.
10. **Ctrl + AvPág / RePág**: sección siguiente o anterior de Oro.
11. **Esc vacía el buscador.**
12. El deslizador de opacidad dice su valor (p. ej. «85 %»).
13. Con las flechas, la opacidad cambia de 5 en 5 % (de 10 en 10 con AvPág/RePág).
14. **Los ajustes se guardan al soltar el deslizador** (0,4 s sin cambios), no en cada paso.
15. La lista de atajos de Ajustes incluye los nuevos.

## Pruebas
- En la ventana de verdad: las 9 teselas reciben el foco, la de Oro se marca en verde y Enter abre Oro; el botón ⧉ se llama «Copiar el nombre para buscarlo en el Bazar»; 0 botones visibles sin nombre.
- Las 11 pestañas con la cuenta real: sin textos rotos.
- 349 pruebas, todas pasan.
