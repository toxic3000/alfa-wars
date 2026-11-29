# Alfa Wars 0.6.5 · Revender sin perder el hilo

Foco: cerrar el círculo de la reventa (0.5.7). Pones las órdenes de compra y vuelves al juego; lo que falta es que el panel te diga cuándo se llenaron, a cuánto venderlo y cuándo has vendido.
**Estado: 9 mejoras, todas hechas.**

## Lo que se encontró
1. **Nadie te avisaba cuando se llenaba una orden de compra**, que es justo cuando toca ponerlo a la venta. Había que abrir Oro → Tus órdenes para enterarse.
2. **Tampoco cuando vendías algo.**
3. El aviso «⚠ Te superaron la orden de compra» no decía si merecía la pena subirla, ni a cuánto.
4. **Sin conexión, el aviso de órdenes escribía un error en el registro cada minuto.**
5. En Revender no se veía si ya tenías una orden de compra de ese objeto: era fácil duplicarla.
6. En Revender, «se pide X, pero casi nadie lo paga» salía aunque el precio propuesto ya fuera X − 1 c.

## Mejoras
1. **Aviso en el panel «✔ Se llenó tu orden de compra: 8 × Lingote (80 p 8 c). Para revenderlo, ponlo a la venta a 12 p 49 c»**, con el precio de venta de Revender.
2. **Aviso «💰 Vendiste 2 × … : cobras 34 p (ya sin el 15 %). Recógelo en el Bazar».**
3. Se juntan por objeto: un aviso por objeto, no uno por cada compra parcial.
4. Solo avisa de lo nuevo desde que abriste la app (nada de avisos viejos al arrancar).
5. **«Te superaron la orden de compra»** dice a cuánto subirla y lo que aún deja al revender, o que subirla ya no compensa.
6. «Alguien vende más barato que tú» dice los dos precios.
7. Sin conexión, los avisos del Bazar esperan al siguiente intento sin llenar el registro de errores.
8. **Revender marca «✔ ya tienes una orden de compra de N a P»** (y si te superaron) en los objetos que ya estás comprando.
9. «Se pide X, pero casi nadie lo paga» solo sale cuando el precio de venta se recortó de verdad.

## Pruebas
- 4 pruebas nuevas (357 en total, todas pasan): orden superada con a cuánto subirla, orden superada que ya no compensa, venta superada con los dos precios, y avisos solo de lo nuevo y juntados por objeto (con el precio de reventa y lo cobrado sin el 15 %).
- Oro → Revender en la ventana de verdad, con el Bazar real y lo vendido medido entre dos lecturas.
