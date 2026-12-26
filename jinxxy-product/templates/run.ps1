# Graba una toma: run.ps1 -s <carpeta de trabajo> -out full [-extra '-fast'] [-t segundos]. El proyecto Unity es <s>\proj.
param([Parameter(Mandatory)]$s,[Parameter(Mandatory)]$out,[string]$extra='',[int]$t=110,[string]$unity='C:\Program Files\Unity\Hub\Editor\2022.3.22f1\Editor\Unity.exe')
$p=Start-Process $unity -ArgumentList "-batchmode -projectPath `"$s\proj`" -executeMethod Setup.Play -logFile `"$s\play.log`" -out `"$s\$out`" $extra" -PassThru; $null=$p.Handle
if(-not $p.WaitForExit($t*1000)){ $p.Kill($true); 'TIMEOUT killed' }
"exit $($p.ExitCode)"; Get-Content "$s\$out\events.txt" -ErrorAction SilentlyContinue
Select-String -Path "$s\play.log" -Pattern 'error CS|Halted|^PROGRAM|heap|\[UdonSharp\]' | Select-Object -First 12 -Expand Line
