<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.9.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 2.9

### El metaevento que te hace falta

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

<img src="https://github.com/toxic3000/alfa-wars/raw/v2.9.0/docs/capturas/inicio-meta.png" width="820" alt="El plan de hoy avisa de un metaevento que da lo que le falta a tu objetivo">

</div>

---

## 🗺 Rutas y metaeventos, juntos

Desde la 2.6, las rutas dicen que las monedas de mapa de Heart of Thorns se consiguen jugando sus mapas. La pestaña Eventos ya sabía a qué hora es cada metaevento. La 2.9 los junta:
- **Botella de aceite de aeronave:** la noche del Umbral Verdeante («Noche: la noche y el enemigo»).
- **Montón de polvo áurico:** la batalla de Tarir en el Valle Áurico (Octovine).
- **Chispa de línea ley:** el Rey de la selva en las Profundidades Enredadas (Chak Gerent).
- **Cofres de elección del héroe:** el metaevento de su mapa.

Así lo ves:
- **Tu plan de hoy** te avisa cuando uno de esos metaeventos empieza en la próxima hora, o ya está en marcha, y algún objetivo tuyo necesita lo que da. Por ejemplo: «Noche: la noche y el enemigo empieza en 51 min · Umbral Verdeante · para «Chuka y Champawat» te faltan 179 × Botella de aceite de aeronave». **Ir →** lo abre en Eventos.
- **«Las que tienes más cerca»** (Armería legendaria) dice en cada legendaria el próximo metaevento, en las próximas 24 horas, que da algo que le falta. Un clic lo abre en Eventos.

## 🔍 Revisión

Una revisión aparte comprobó en la wiki que esos metaeventos son los que dan esas monedas. No encontró nada grave. Lo que encontró ya está arreglado:
- **Un metaevento que ya hiciste hoy tapaba al siguiente:** se miraba después de elegir. Ahora se mira antes, y solo para los cofres del héroe, que se dan una vez al día. Las monedas de mapa se siguen consiguiendo después del cofre.
- **La armería no miraba lo hecho hoy.** Ahora sí.
- **«Está en marcha» salía unos segundos antes de empezar.** Ahora cuenta como los favoritos: nunca «en 0 min».
- **La armería pedía el calendario una vez por legendaria.** Ahora lo pide una vez.

## Lo que queda

- **Solo están los metaeventos de Heart of Thorns** (y los cofres del héroe). Otras monedas de mapa salen de varios sitios, o sus mapas no tienen un metaevento en el calendario.
- **En la armería, «empieza en N min» se calcula al pintar la tarjeta.** Cuenta se repinta en cada lectura de la cuenta, más o menos cada minuto.
- **La Defensa del Dragón también da esas monedas en sus cofres**, pero se propone el metaevento de cada mapa.

## Pruebas

- **810 pruebas, todas pasan. 4 son nuevas:**
  - reconoce lo que sale de un metaevento;
  - suma lo que falta de la ruta y elige el próximo;
  - lo hecho hoy solo quita los cofres y no tapa al siguiente;
  - el aviso del plan.
- **Con una cuenta real:** siguiendo Chuka y Champawat, el plan avisó de la noche del Umbral Verdeante 51 minutos antes. Fue solo para la captura; tus objetivos se restauraron después.
- **Capturas de una cuenta real en modo retransmitir.** El instalador, en su modo de capturas, que no instala nada.
