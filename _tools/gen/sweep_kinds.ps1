# One client run per summon family, each photographed from the same staged camera.
#
# A seven-wide gallery is too small to judge a rig's face at the distance that fits it in frame,
# so each family is summoned alone and shot up close: first person, behind and in front.
param([int[]]$Kinds = @(1, 2, 3, 4, 5, 6, 7))

foreach ($kind in $Kinds) {
    $log = "kind$kind"
    Write-Output ("[{0}] === kind {1}" -f (Get-Date -Format 'HH:mm:ss'), $kind)
    $args = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', '_tools\gen\summon_shots.ps1',
        '-Log', $log, '-QuickPlay', '-Kind', "$kind", '-InGameShots')
    Start-Process -FilePath 'powershell' -ArgumentList $args -Wait -NoNewWindow `
        -RedirectStandardOutput "_tools\$log.out" -RedirectStandardError "_tools\$log.err" | Out-Null
    Get-Content "_tools\$log.out" -Tail 4 | ForEach-Object { Write-Output "    $_" }
}
Write-Output 'sweep done'
