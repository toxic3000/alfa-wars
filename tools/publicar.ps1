# publicar.ps1 -V 3.2.0 -Msg <archivo con el mensaje del commit>
# Construye (con las pruebas), hace la prueba de humo, comprueba que no se sube nada privado, y hace commit, etiqueta, push y la
# versión de GitHub con el instalador y los manuales. La nota de la versión es docs/PLAN-<versión>.md.
#
# Lo privado: tools/privado.txt (no se sube; está en .gitignore), un texto por línea que NUNCA puede aparecer en el repositorio
# ni en lo que se sube (el principio de tu clave de API, tu usuario de Windows, tu correo…). Sin ese archivo, o vacío, no se publica.
# Ante cualquier duda (un comando que falla, algo que no se puede leer) se para: mejor no publicar que publicar algo privado.
param([Parameter(Mandatory)][string]$V, [Parameter(Mandatory)][string]$Msg)
$ErrorActionPreference = 'Continue'
$raiz = Split-Path $PSScriptRoot -Parent
Set-Location $raiz
$privado = Join-Path $PSScriptRoot 'privado.txt'
if (-not (Test-Path $privado)) { throw "Falta tools/privado.txt (lo que no se puede subir, un texto por línea)" }
$prohibido = @(Get-Content $privado -Encoding UTF8 | ForEach-Object { $_.Trim() } | Where-Object { $_ -and -not $_.StartsWith('#') })
if ($prohibido.Count -eq 0) { throw "tools/privado.txt no tiene nada que comprobar" }
if ($prohibido | Where-Object { $_.Length -lt 4 }) { throw "tools/privado.txt tiene textos de menos de 4 letras (darían falsos avisos)" }
if (-not (Test-Path $Msg)) { throw "No está el mensaje del commit: $Msg" }
if (-not (Select-String src\AlfaWars\AlfaWars.csproj -Pattern "<Version>$([regex]::Escape($V))</Version>" -Quiet)) { throw "El .csproj no dice la versión $V" }
if (-not (Test-Path "docs\PLAN-$V.md")) { throw "Falta docs\PLAN-$V.md (la nota de la versión)" }
if (git tag -l "v$V") { throw "La etiqueta v$V ya existe" }

# ¿Aparece algo privado en estos bytes? Se mira como UTF-8 y como UTF-16 (las cadenas de .NET dentro de un .exe van en UTF-16)
#   Latin-1 pasa cada byte a una letra, así que en una sola lectura se buscan «texto» (UTF-8) y «t\0e\0x\0t\0o\0» (UTF-16)
function Test-Privado([byte[]]$b) {
    $lat = [Text.Encoding]::GetEncoding(28591).GetString($b)
    foreach ($t in $prohibido) {
        $u16 = -join ($t.ToCharArray() | ForEach-Object { "$_`0" })
        if ($lat.IndexOf($t, [StringComparison]::OrdinalIgnoreCase) -ge 0 -or $lat.IndexOf($u16.TrimEnd("`0"), [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $true }
    }
    return $false
}

if (Test-Privado ([IO.File]::ReadAllBytes((Resolve-Path $Msg)))) { throw "El mensaje del commit tiene algo privado" }
if (Test-Privado ([IO.File]::ReadAllBytes((Resolve-Path "docs\PLAN-$V.md")))) { throw "La nota de la versión tiene algo privado" }

$log = Join-Path ([IO.Path]::GetTempPath()) "alfawars-construir-$V.log"
.\construir.ps1 *> $log
if ($LASTEXITCODE -ne 0 -or -not (Select-String $log -Pattern '^Listo:' -Quiet)) { Get-Content $log -Tail 20; throw "construir falló (detalle en $log)" }
Get-Content $log | Select-String "Correctas|Listo:" | ForEach-Object { $_.Line }

$humo = & (Join-Path $PSScriptRoot 'humo.ps1') 2>&1 | Out-String
$humo.Trim()
if ($humo -notmatch 'vivo: True') { throw "la prueba de humo falló" }
if ($humo -match 'REGISTRO:') { throw "la prueba de humo dejó errores en el registro" }

# Lo que se sube a la versión: el instalador y los manuales
$subir = @((Resolve-Path paquetes\Instalar-AlfaWars.exe).Path) + @((Get-ChildItem docs\manual\AlfaWars-Manual-*.pdf).FullName)
if ($subir.Count -lt 11) { throw "Faltan manuales: hay $($subir.Count - 1) PDF" }
foreach ($f in $subir) { if (Test-Privado ([IO.File]::ReadAllBytes($f))) { throw "Algo privado aparece en $(Split-Path $f -Leaf)" } }
# (Los PDF van comprimidos por dentro: esto mira sus metadatos y nombres; el texto lo genera tools/manual.py desde textos sin datos tuyos)

git -c core.safecrlf=false add -A 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { throw "git add falló" }
foreach ($t in $prohibido) {
    $hay = git grep -n --cached -i -F -e $t -- . ':!*.pdf' ':!*.png'
    $codigo = $LASTEXITCODE   # 0 = lo encontró, 1 = no está, otro = git falló
    if ($codigo -ne 1) { git reset -q; if ($codigo -eq 0) { throw "Algo privado aparece en el repositorio (una línea de tools/privado.txt)" } else { throw "git grep falló ($codigo): no se puede comprobar" } }
}
foreach ($f in git diff --cached --name-only -- '*.pdf' '*.png') {
    if (Test-Privado ([IO.File]::ReadAllBytes((Join-Path $raiz $f)))) { git reset -q; throw "Algo privado aparece en $f" }
}

git commit -q -F $Msg
if ($LASTEXITCODE -ne 0) { throw "el commit falló" }
git tag "v$V"
if ($LASTEXITCODE -ne 0) { throw "no se pudo poner la etiqueta v$V" }
git push -q origin main "v$V"
if ($LASTEXITCODE -ne 0) { throw "el push falló: la versión NO se ha publicado (el commit y la etiqueta están en local)" }
git log -1 --oneline
gh release create "v$V" @subir --verify-tag --title "Alfa Wars $V" --notes-file "docs/PLAN-$V.md" --latest
if ($LASTEXITCODE -ne 0) { throw "gh release create falló: el código está subido, falta la versión en GitHub" }
