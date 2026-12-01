<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.8.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.8

### La legendaria que más te sirve

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.8.0/docs/capturas/cuenta-armeria.png" width="820" alt="Lo que más te sirve, en la Armería legendaria">

</div>

---

## 🎯 Lo que más te sirve

La armería legendaria (2.2) decía qué huecos te faltan y cuál tienes más cerca, pero no a cuántos de tus personajes les vendría bien cada uno. Ahora cruza la armería con **tus personajes de nivel 80**:
- **La armadura, por su peso:** guerreros, guardianes y retornados llevan pesada; ingenieros, guardabosques y ladrones, media; elementalistas, hipnotizadores y nigromantes, ligera.
- **Las armas, por las que llevan en sus plantillas de equipo.**
- **Los abalorios, las runas, los sellos y la reliquia** sirven a todos.

La lista nueva **«Lo que más te sirve»** ordena lo que te falta por cuántos lo usarían. Con tu cuenta (7 personajes de nivel 80):
- **armadura ligera y pesada**, 3 personajes cada una;
- **mandoble**, 3 personajes;
- **escudo**, 2 personajes.

Al pasar el ratón por una fila salen las legendarias de ese hueco.

## 🏹 Las que tienes más cerca, para tus personajes

- **Cada una dice cuántos de tus personajes de nivel 80 la usarían.**
- **De cada tipo, sale primero la que alguno usaría.** Con tu cuenta, el arma más cercana era Chuka y Champawat, un arco corto que no lleva ninguno de tus personajes. Ahora es Mordisco de Aurene, un mandoble que usarían 3.

## 🔍 Revisión

Una revisión aparte no encontró nada grave. Lo que encontró está arreglado:
- **Con una clave sin el permiso «builds»**, cada arma decía «no la usaría ninguno», y no era verdad: es que no se puede saber. Ahora las armas no llevan cifra y la nota explica qué permiso falta.
- **«Las que tienes más cerca» esperaba a leer tus personajes** antes de salir. Ahora sale enseguida y se completa al llegar.
- **Un fallo al leer tus personajes** se guardaba 10 minutos. Ya no se guarda.
- **Textos:**
  - «lo usarían» para las armas;
  - «de nivel 80» siempre;
  - «tu personaje» cuando solo tienes uno.

## Lo que queda

- **Se cuenta qué armas llevan tus personajes, no cuáles deberían llevar** para su build. Para eso está «Comparar con la build de una guía» (1.4).
- **Los personajes de menos de nivel 80 no cuentan:** las legendarias son de nivel 80.
- **Lo de bajo el agua** (arpón, tridente, casco acuático) no entra en la lista.

## Pruebas

- **806 pruebas, todas pasan. 4 son nuevas:**
  - cuántos personajes usarían cada hueco (también la lanza de tierra, que la API llama «Harpoon»);
  - lo que más te sirve;
  - de cada tipo, primero la que usarían;
  - el texto de las más cercanas.
- **Con una cuenta real:** las armas de las plantillas de tus 8 personajes coinciden con su equipo.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
