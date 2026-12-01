<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.5.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.5

### Buscar, más rápido y en todo

La primera de las versiones camino de la 2.0: búsquedas, planes, seguimiento e interfaz.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 🔎 Buscar en todo, sin cambiar de pestaña

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.5.0/docs/capturas/buscar-en-todo.png" width="720" alt="Buscar en todo">

**Antes:** escribir en la caja de arriba te llevaba siempre a la Enciclopedia, aunque estuvieras en Logros o en tus objetivos.

**Ahora:**
- **en la Enciclopedia**, la caja de arriba busca objetos, como siempre;
- **en cualquier otra pestaña**, abre la búsqueda en todo: objetos, logros, mapas, eventos, tus personajes y tu cartera. Te quedas donde estabas;
- los objetos dicen **cuántos tienes**.

## 🧪 Filtros escritos en la Enciclopedia

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.5.0/docs/capturas/enciclopedia-filtros.png" width="720" alt="Filtros escritos">

Escríbelos junto a lo que buscas, en cualquier orden, sin tildes y con las primeras letras:

| Filtro | Qué hace |
|---|---|
| `r:exótico`, `r:leg` | rareza |
| `t:arma`, `t:mat` | tipo |
| `n:80`, `n:>=60`, `n:70-80` | nivel |
| `#tengo` | lo que tienes |
| `#fab` | lo que puedes fabricar |
| `#fav` | tus favoritos |
| `#bazar` | lo que se vende en el Bazar |

- El recuento dice **qué filtros entendió**, y lo que no entiende te lo dice.
- **Lo tuyo sale antes** cuando dos resultados se parecen igual: tus favoritos, lo que sigues y lo que tienes.
- **Tus búsquedas recientes** salen con la caja vacía, como botones, y se pueden borrar.
- **Si no hay nada:** te propone quitar los filtros, buscar en todo o buscar en la wiki.

## 🏆 Logros y teclado

- **Logros se busca como la Enciclopedia:** palabras en cualquier orden y sin tildes. También busca por lo que pide cada logro (su descripción), y lo que coincide en el nombre sale antes.
- **Teclado:**
  - **Ctrl+F** va a la búsqueda de la pestaña en la que estás (Enciclopedia, Logros o Guías);
  - **Esc** la vacía;
  - en la Enciclopedia, **Intro** abre el primer resultado y **↓** baja a la lista;
  - **Ctrl+AvPág/RePág** en Oro ya pasa también por «Sesión de farmeo».

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **«Quitar los filtros» a veces no hacía nada:** con solo una casilla marcada no se volvía a buscar.
- **Los recientes no salían al abrir la Enciclopedia,** solo después de escribir algo y borrarlo.
- **Intro guardaba dos recientes** (uno con los filtros escritos), y cada flecha guardaba otro y escribía en el disco.
- **↓ no bajaba a la lista** si el resultado elegido no estaba a la vista.
- **Lo escrito arriba en la Enciclopedia se quedaba al cambiar de pestaña,** y la siguiente letra lo buscaba todo junto.
- **Filtros raros:**
  - `t:.` valía como «Armadura»;
  - `n:80-60` (al revés) no daba nada;
  - un nivel enorme se desbordaba.

## Lo que queda

- **Teclados con IME** (chino, japonés, coreano): al escribir en la caja de arriba fuera de la Enciclopedia, la búsqueda en todo se abre con la primera letra. Con teclados latinos no pasa.

## Pruebas

- **740 pruebas, todas pasan. 4 son nuevas:**
  - entiende los filtros escritos en cualquier orden;
  - sin tildes, con prefijos y con rangos de nivel (también al revés y sin desbordar);
  - lo que no entiende lo dice, y lo demás se busca;
  - a igual coincidencia, lo tuyo va antes, y no se queda para la búsqueda siguiente.
- **Capturas de una cuenta real en modo retransmitir:** la Enciclopedia con filtros escritos y la búsqueda en todo desde Hoy.
