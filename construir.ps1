# Construye Alfa Wars y su instalador: paquetes\Instalar-AlfaWars.exe
$ErrorActionPreference = 'Stop'
$raiz = $PSScriptRoot
$dotnet = 'C:\Program Files\dotnet\dotnet.exe'
if (-not (Test-Path $dotnet)) { $dotnet = 'dotnet' }

$app      = Join-Path $raiz 'src\AlfaWars\AlfaWars.csproj'
$inst     = Join-Path $raiz 'instalador\AlfaWars.Instalador\AlfaWars.Instalador.csproj'
$salidaApp = Join-Path $raiz 'dist\app'
$carga    = Join-Path $raiz 'instalador\AlfaWars.Instalador\carga.zip'
$paquetes = Join-Path $raiz 'paquetes'

Remove-Item $salidaApp, $carga -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $paquetes | Out-Null

Write-Host '1/3 Publicando la aplicación...'
& $dotnet publish $app -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $salidaApp
if ($LASTEXITCODE) { throw 'Falló la publicación de la app' }
Get-ChildItem $salidaApp -Filter *.pdb | Remove-Item

Write-Host '2/3 Empaquetando...'
Compress-Archive -Path (Join-Path $salidaApp '*') -DestinationPath $carga

Write-Host '3/3 Construyendo el instalador...'
& $dotnet publish $inst -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o (Join-Path $raiz 'dist\instalador')
if ($LASTEXITCODE) { throw 'Falló el instalador' }
Copy-Item (Join-Path $raiz 'dist\instalador\Instalar-AlfaWars.exe') $paquetes -Force
Remove-Item $carga -Force

Write-Host "Listo: $(Join-Path $paquetes 'Instalar-AlfaWars.exe')"

