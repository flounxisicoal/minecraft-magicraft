# Launch a client build and grab a filmstrip of the held wand, for iterating on grip().
param(
    [string]$Log = 'clientX',
    [string]$Tint = 'FF00CC',
    [string[]]$Shots = @(),
    [string]$Extra = '',
    [switch]$NoLaunch
)

$ErrorActionPreference = 'Continue'
Set-Location 'D:\minecraft-magicraft-1.21.2'

$env:JAVA_HOME = 'C:\Users\21515\AppData\Roaming\.minecraft\runtime\java-runtime-delta'
$javaArgs = '-Dorg.gradle.java.installations.paths=' + $env:JAVA_HOME

& '.\_tools\gradle-8.14\bin\gradle.bat' $javaArgs -I mirror.gradle -I _tools/gen/cp.gradle compileJava --console=plain 2>&1 |
    Select-String -Pattern 'error:|错误|BUILD' | Select-Object -First 8 | ForEach-Object { $_.ToString() }

if ($NoLaunch) { return }

Get-Process java -ErrorAction SilentlyContinue |
    Where-Object { $_.WorkingSet64 -gt 500MB } |
    ForEach-Object { Stop-Process -Id $_.Id -Force }
Start-Sleep -Seconds 3

$env:JAVA_TOOL_OPTIONS = "-Dmagicraft.devGiveWand=3 -Dmagicraft.debugWandTint=$Tint $Extra"
Start-Process -FilePath "$PWD\_tools\gradle-8.14\bin\gradle.bat" `
    -ArgumentList $javaArgs, '-I', 'mirror.gradle', '-I', '_tools/gen/cp.gradle', 'runClient', '--console=plain' `
    -RedirectStandardOutput "$PWD\_tools\$Log.log" -RedirectStandardError "$PWD\_tools\$Log.err.log" `
    -WindowStyle Hidden | Out-Null

Write-Output "launched, log $Log.log"
