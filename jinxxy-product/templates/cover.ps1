# cover.ps1 -cfg <config.json>. Photoshop abierto con la plantilla. Trabaja en un duplicado.
param([Parameter(Mandatory)]$cfg)
$json=Get-Content $cfg -Raw -Encoding utf8
$js='var CFG='+$json+";`n"+(Get-Content "$PSScriptRoot\cover.jsx" -Raw -Encoding utf8)
(New-Object -ComObject Photoshop.Application).DoJavaScript($js)
