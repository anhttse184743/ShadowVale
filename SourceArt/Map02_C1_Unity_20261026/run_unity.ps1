param([string]$Project,[string]$Filter,[string]$Name)
$ErrorActionPreference='Stop'
$review='D:\DO_AN_GAME\ShadowVale\Docs\Reviews\C1_Unity_20261026'
$arguments=@('-batchmode','-projectPath',('"'+$Project+'"'),'-runTests','-testPlatform','EditMode','-assemblyNames','ShadowVale.Map01.Tests','-testFilter',('"'+$Filter+'"'),'-testResults',('"'+(Join-Path $review ($Name+'.xml'))+'"'),'-logFile',('"'+(Join-Path $review ($Name+'.log'))+'"'))
$job=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
@{pid=$job.Id;project=$Project;filter=$Filter} | ConvertTo-Json | Set-Content (Join-Path $review ($Name+'-run.json'))
$job.WaitForExit()
@{exitCode=$job.ExitCode;finished=(Get-Date).ToString('o')} | ConvertTo-Json | Set-Content (Join-Path $review ($Name+'-exit.json'))
Write-Output "Unity test run finished: $Name"
