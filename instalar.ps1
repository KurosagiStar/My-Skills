# Copia las skills a ~/.claude/skills. Claude Code no mira dentro de las carpetas de categoria, por eso se copian sueltas.
# .\instalar.ps1               instala las que falten
# .\instalar.ps1 -Actualizar   pisa tambien las que ya estan (local.md se conserva)
# .\instalar.ps1 modelar-3d    solo esa
param([string[]]$Nombres, [switch]$Actualizar, [string]$Destino = "$HOME/.claude/skills")
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force $Destino | Out-Null
$skills = Get-ChildItem $PSScriptRoot -Recurse -Filter SKILL.md | ForEach-Object Directory
foreach ($n in $Nombres) { if ($n -notin $skills.Name) { throw "No existe la skill '$n'" } }
foreach ($s in $skills) {
    if ($Nombres -and $s.Name -notin $Nombres) { continue }
    $d = Join-Path $Destino $s.Name
    if ((Test-Path $d) -and -not $Actualizar) { "ya estaba   $($s.Name)"; continue }
    New-Item -ItemType Directory -Force $d | Out-Null
    Copy-Item "$($s.FullName)/*" $d -Recurse -Force -Exclude local.md
    "instalada   $($s.Name)"
}
