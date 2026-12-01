<div align="center">

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.7.0/marca/logo.png" width="96" alt="Alfa Wars">

# 🐺 Alfa Wars 1.7

### Seguimiento: cuánto avanzas y a qué ritmo

Camino de la 2.0: después de las búsquedas y los planes, el seguimiento.

**⬇ Descarga `Instalar-AlfaWars.exe` aquí abajo, en «Assets»** (con el manual en 10 idiomas)

</div>

---

## 📈 Tu valor día a día (Oro → Resumen)

<img src="https://github.com/toxic3000/alfa-wars/raw/v1.7.0/docs/capturas/oro-resumen.png" width="720" alt="Tu valor día a día">

**Antes:** una lista con los últimos 10 días.

**Ahora:**
- **una gráfica de 7, 30, 90 días o un año**, con tu mejor y tu peor día y el total del periodo. Al pasar el ratón ves el valor de cada día;
- una raya marca los días en que cambió la forma de contar (o de cuenta), porque esa diferencia no es oro ganado ni perdido;
- debajo siguen los últimos 7 días.

## 🧭 Tu progreso (Cuenta)

La API solo dice cómo está tu cuenta ahora. Desde la 1.7, **Alfa Wars guarda una foto al día** en tu PC.

**Tu progreso** te dice cuánto has avanzado **en 7, 30 o 90 días**:
- puntos de logro y logros hechos;
- oro, karma, laureles y aclamación astral;
- rango de McM, nivel de fractales y horas jugadas.

Pulsa una cifra para ver su gráfica. Si cambias de clave, cada cuenta va por su lado.

**Conseguidos:** lo que lograste siguiéndolo con Alfa Wars, con la fecha y cuántos días tardaste. Se queda aunque lo dejes de seguir.

## 🎯 Tus objetivos (Mis objetivos)

- **La gráfica del avance** de cada objetivo.
- **«A este ritmo, lo tendrías en ~N semanas»**: sale de tu ritmo de los últimos 30 días.
- **El historial guarda un año**, cada día los últimos 60 y después uno por semana. Antes guardaba 60 días, y una legendaria tarda meses.
- **Arreglado:** el avance de la semana decía «sin avance esta semana» si solo habías abierto Alfa Wars hoy y hace 10 días.
- **Arreglado:** dejar de seguir un objetivo ya no lo deja para siempre como «conseguido».

## ⏱ Por farmeo (Oro → Sesión de farmeo)

Las sesiones con el mismo nombre se juntan. Ves **el oro por hora de media de cada farmeo** (el total entre las horas, no la media de las medias), la mejor sesión y las horas en total. Así sabes qué te rinde de verdad, no qué tuvo suerte una vez.

## 🔍 Revisión independiente

Una revisión aparte del código nuevo encontró estos fallos antes de publicar. Ya están arreglados:
- **Las fotos de dos cuentas se mezclaban** si cambiabas de clave.
- **La gráfica colocaba los puntos por orden, no por fecha:** los meses guardados por semanas se apretaban y los días sin abrir desaparecían.
- **«Esta semana»** salía aunque la referencia fuera de hace 40 días.
- **El mejor y el peor día** contaban 5 días sin abrir Alfa Wars como si fueran uno.
- **Con Windows en un idioma de otro calendario** (tailandés, persa…) las fechas se guardaban en ese calendario y el historial se rompía.
- **Sin el permiso «wallet» no se guardaba ninguna foto.** Ahora se guarda todo lo demás.
- **La foto se escribía en el disco con cada lectura:** ahora, como mucho cada 10 minutos.
- **La gráfica se redibujaba con cada píxel** que movías el ratón.

## Lo que queda

- **Tu progreso empieza hoy:** las fotos de tu cuenta se guardan desde la 1.7, así que mañana verás el primer cambio. El valor en oro sí tiene historia de antes.
- **La fecha de «Conseguidos»** es el día en que Alfa Wars lo vio, que puede ser después de que lo consiguieras si tenías la app cerrada.

## Pruebas

- **750 pruebas, todas pasan. 7 son nuevas:**
  - el avance de la semana ya no compara hoy con hoy;
  - a este ritmo dice cuándo terminas, y no se inventa una fecha si vas para atrás;
  - el historial guarda un año, cada día lo reciente y una vez por semana lo antiguo;
  - las fotos de tu cuenta se comparan con las de hace N días;
  - el mejor y el peor día, solo entre días seguidos contados igual;
  - las fechas no dependen del idioma de Windows;
  - los farmeos se juntan por nombre con su media real.
- **Capturas de una cuenta real en modo retransmitir:** Oro con la gráfica de tu valor.
