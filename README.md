# Alfa Wars

Guía paso a paso para **Guild Wars 2**, hecha desde cero por La Jauría.

Alfa Wars es un panel que flota sobre el juego: te dice qué hacer, te apunta con una flecha hacia el siguiente objetivo y avanza solo cuando llegas. **Solo lee** la posición que GW2 publica para programas externos (MumbleLink); nunca toca el juego ni automatiza nada, así que cumple las reglas de ArenaNet para herramientas de terceros.

## Instalar

1. Descarga `Instalar-AlfaWars.exe` desde **Releases**.
2. Ábrelo. Se instala en tu usuario (no pide administrador) y crea accesos directos en el escritorio y el menú Inicio.
3. Para desinstalar: *Configuración de Windows → Aplicaciones → Alfa Wars*.

> GW2 debe estar en **modo ventana** o **ventana sin bordes** para que el panel se vea encima.

## Crear guías

Las guías son archivos `.json`. Pon las tuyas en `%APPDATA%\AlfaWars\guias`.

1. Dentro del juego, camina hasta el punto y pulsa **📍 Grabar punto**: se copia un paso al portapapeles.
2. Pégalo en tu guía y escribe el texto.

```json
{
  "id": "mi-guia",
  "titulo": "Mi primera guía",
  "pasos": [
    { "texto": "Habla con el explorador.", "mapa": 15, "destino": [120.4, 30.1, -88.2], "radio": 8 },
    { "texto": "Lee el cartel y pulsa Siguiente.", "tipo": "manual" }
  ]
}
```

| Campo | Qué hace |
|---|---|
| `mapa` | Id del mapa de GW2. Si no estás en ese mapa, el panel te lo dice. |
| `destino` | Posición `[x, y, z]` en metros (la da *Grabar punto*). |
| `radio` | A cuántos metros el paso se da por cumplido (8 por defecto). |
| `tipo` | `llegar` (avanza solo) o `manual` (botón Siguiente). |

## Construir

Requiere el SDK de .NET 8.

```powershell
.\construir.ps1
```

Deja el instalador en `paquetes\Instalar-AlfaWars.exe`.

## Estructura

| Carpeta | Para qué |
|---|---|
| `src/AlfaWars/Juego` | Lector propio de MumbleLink |
| `src/AlfaWars/Guias` | Formato de guías, motor de pasos y progreso por personaje |
| `src/AlfaWars/Interfaz` | Panel flotante |
| `src/AlfaWars/contenido` | Guías que vienen incluidas |
| `instalador/` | Instalador propio (`Instalar-AlfaWars.exe`) |

---
Guild Wars 2 es una marca de ArenaNet / NCSOFT. Alfa Wars es un proyecto de fans sin relación oficial con ellos.
