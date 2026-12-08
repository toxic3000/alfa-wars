# humo.ps1: prueba de humo de dist\app\AlfaWars.exe con una carpeta de datos aparte (ALFAWARS_DATOS).
# No toca tus datos de verdad y, desde la 3.2, funciona aunque tengas Alfa Wars abierto (otra carpeta de datos = otra instancia).
# Arranca la app, espera, mira que siga viva y que no haya errores en su registro, y la cierra.
param([int]$Segundos = 25)
$raiz = Split-Path $PSScriptRoot -Parent
$exe = Join-Path $raiz 'dist\app\AlfaWars.exe'
if (-not (Test-Path $exe)) { throw "No está ${exe}: ejecuta antes construir.ps1" }
$datos = Join-Path ([IO.Path]::GetTempPath()) ("alfawars-humo-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
New-Item -ItemType Directory $datos | Out-Null
# 3.4: la enciclopedia va dentro del .exe, así que la carpeta de datos empieza vacía, como en un PC nuevo
# La ventana, en el monitor de más a la derecha: el de la izquierda es el de jugar
Add-Type -AssemblyName System.Windows.Forms
$der = [Windows.Forms.Screen]::AllScreens | Sort-Object { $_.WorkingArea.X } | Select-Object -Last 1
[IO.File]::WriteAllText((Join-Path $datos 'progreso.json'), (@{ VentanaX = $der.WorkingArea.X + 40; VentanaY = $der.WorkingArea.Y + 40; AsistenteVisto = $true; BuscarActualizaciones = $false } | ConvertTo-Json))
$antes = $env:ALFAWARS_DATOS
try {
    $env:ALFAWARS_DATOS = $datos
    $p = Start-Process $exe -PassThru
    Start-Sleep -Seconds $Segundos
    $vivo = -not $p.HasExited
    "vivo: $vivo  RAM MB: $(if ($vivo) { [math]::Round($p.WorkingSet64 / 1MB) } else { 0 })"
    $reg = Join-Path $datos 'registro.txt'
    # Solo los errores de verdad (la línea empieza por «Error» o «Tarea:» tras la fecha). Un aviso como «No se pudo mirar si hay
    # versión nueva» (sin conexión) no cuenta: antes, su «An error occurred» hacía fallar la publicación.
    if (Test-Path $reg) { Get-Content $reg -Encoding UTF8 | Where-Object { $_ -cmatch '^\d{4}-\d\d-\d\d \d\d:\d\d:\d\d\s+(Error|Tarea:)' } | ForEach-Object { "REGISTRO: $_" } }
}
finally {
    $env:ALFAWARS_DATOS = $antes
    if ($p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force; $p.WaitForExit() }
    Remove-Item $datos -Recurse -Force -ErrorAction SilentlyContinue
}
