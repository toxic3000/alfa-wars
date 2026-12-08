# Construye Alfa Wars: paquetes\Instalar-AlfaWars.exe
# El instalador ES la propia app: al llamarse «Instalar-…» se abre como asistente y se copia a sí misma.
# Así .NET va dentro una sola vez (antes iba dos: una para la app y otra para el instalador).
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }

$app       = Join-Path $raiz 'src\AlfaWars\AlfaWars.csproj'
$salidaApp = Join-Path $raiz 'dist\app'
$paquetes  = Join-Path $raiz 'paquetes'

Remove-Item $salidaApp -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $paquetes | Out-Null

# 3.4: la enciclopedia va dentro del instalador
$enc = Join-Path $raiz 'src\AlfaWars\contenido\catalogo-es.json.gz'
if (-not (Test-Path $enc)) { throw 'Falta la enciclopedia: dotnet run --project tools\enciclopedia' }
$dias = ((Get-Date) - (Get-Item $enc).LastWriteTime).TotalDays
if ($dias -gt 7) { Write-Warning ("La enciclopedia incluida tiene {0:0} días: dotnet run --project tools\enciclopedia" -f $dias) }

Write-Host '0/2 Pasando las pruebas automáticas...'
& $dotnet test (Join-Path $raiz 'pruebas\AlfaWars.Pruebas') -c Release --nologo -v q
if ($LASTEXITCODE) { throw 'Hay pruebas que fallan: no se genera el instalador' }

# Sin comprimir a propósito: comprimido pesa 69 MB pero usa ~90 MB más de memoria al estar abierto junto al juego.
Write-Host '1/2 Publicando la aplicación (un solo archivo, sin comprimir para usar menos memoria)...'
& $dotnet publish $app -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true "-p:PathMap=$raiz=C:\AlfaWars" -o $salidaApp
if ($LASTEXITCODE) { throw 'Falló la publicación de la app' }
# PathMap: las rutas de compilación que quedan dentro del .exe no llevan tu usuario de Windows (3.2)
Get-ChildItem $salidaApp -Filter *.pdb | Remove-Item

Write-Host '2/2 Preparando el instalador...'
Copy-Item (Join-Path $salidaApp 'AlfaWars.exe') (Join-Path $paquetes 'Instalar-AlfaWars.exe') -Force

Write-Host "Listo: $(Join-Path $paquetes 'Instalar-AlfaWars.exe')"
