# Drive a real client run to photograph the seven summon rigs, so the shapes can be judged in game.
#
# The game window swallows keys sent to it as a process, but not keys posted as window messages: the
# GLFW window's message queue is pumped by the game loop, so a posted WM_CHAR lands in chat exactly
# like a typed one. Focus is asserted first and re-checked before every keystroke, because a message
# that lands in another window would type into some unrelated application.
param(
    [string]$Log = 'summon',
    [string]$Out = '_tools/shots',
    # Boots the second copy of the world straight into the game. The save is copied first because a
    # quick-play world is written to: two runs must not fight over one save, and the original stays
    # where the player left it.
    [switch]$QuickPlay,
    # Which summon family to conjure at launch (0 = all seven). Sent by the client itself, because
    # chat keystrokes posted from here do not reach this window.
    [int]$Kind = 0,
    # Take the screenshots from inside the client (Screenshot.grab + camera type), since this
    # window ignores posted keys: every F2/F5 so far was dropped and the same frame came back.
    [switch]$InGameShots
)

$ErrorActionPreference = 'Continue'
$root = 'D:\minecraft-magicraft-1.21.2'
Set-Location $root

Add-Type -AssemblyName System.Windows.Forms
Add-Type -Namespace Mag -Name Win -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
[DllImport("user32.dll", SetLastError=true)] public static extern IntPtr FindWindow(string cls, string name);
[DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
[DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
[DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
[DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
[DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
[DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
'@

$env:JAVA_HOME = 'C:\Users\21515\AppData\Roaming\.minecraft\runtime\java-runtime-delta'
$javaArgs = '-Dorg.gradle.java.installations.paths=' + $env:JAVA_HOME

function Log-It([string]$text) {
    Write-Output ("[{0}] {1}" -f (Get-Date -Format 'HH:mm:ss'), $text)
}

Log-It 'compiling'
& '.\_tools\gradle-8.14\bin\gradle.bat' $javaArgs -I mirror.gradle -I _tools/gen/cp.gradle compileJava --console=plain 2>&1 |
    Select-String -Pattern 'error:|BUILD' | Select-Object -First 4 | ForEach-Object { Log-It $_.ToString() }

Get-Process java -ErrorAction SilentlyContinue |
    Where-Object { $_.WorkingSet64 -gt 500MB } |
    ForEach-Object { Stop-Process -Id $_.Id -Force }
Start-Sleep -Seconds 2

# One save, one client at a time. Duplicated rather than opened in place so an automated run never
# leaves the player's own world modified.
$worldName = ''
if ($QuickPlay) {
    # Never pick up a previous run's copy: it gets deleted below, and copying it onto itself was
    # exactly how a run ended up with no world at all and sat on the title screen.
    $source = (Get-ChildItem "$root\run-client\saves" -Directory |
        Where-Object { $_.Name -ne 'shotrun' } |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1)
    if ($null -eq $source) { Log-It 'FAIL: no world to quick-play'; return }
    $worldName = 'shotrun'
    $target = "$root\run-client\saves\$worldName"
    $staging = "$root\run-client\saves\shotrun.old"
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
    if (Test-Path $target) { Move-Item $target $staging }
    Copy-Item $source.FullName $target -Recurse -Force
    if (Test-Path $staging) { Remove-Item $staging -Recurse -Force }
    if (-not (Test-Path "$target\level.dat")) { Log-It 'FAIL: quick-play copy has no level.dat'; return }
    Log-It "quick play '$worldName' copied from '$($source.Name)'"
}

$shotFlag = if ($InGameShots) { '1' } else { '-1' }
$env:JAVA_TOOL_OPTIONS = "-Dmagicraft.devGiveWand=1 -Dmagicraft.devSummon=$Kind -Dmagicraft.devShot=$shotFlag"
$gradleArgs = [System.Collections.ArrayList]@(
    $javaArgs, '-I', 'mirror.gradle', '-I', '_tools/gen/cp.gradle', 'runClient', '--console=plain')
if ($worldName -ne '') { [void]$gradleArgs.Add("-PmagicraftQuickPlay=$worldName") }
Start-Process -FilePath "$root\_tools\gradle-8.14\bin\gradle.bat" `
    -ArgumentList $gradleArgs.ToArray() `
    -RedirectStandardOutput "$root\_tools\$Log.log" -RedirectStandardError "$root\_tools\$Log.err.log" `
    -WindowStyle Hidden | Out-Null
Log-It "launched, log $Log.log"

# The window only exists once the resource reload has finished. FindWindow matches on both class and
# title: passing a null title with the class returns nothing on this window manager, which used to
# read as "the game never started".
$title = 'Minecraft NeoForge* 1.21.2'
$hwnd = [IntPtr]::Zero
$deadline = (Get-Date).AddMinutes(4)
while ((Get-Date) -lt $deadline -and $hwnd -eq [IntPtr]::Zero) {
    Start-Sleep -Seconds 3
    $hwnd = [Mag.Win]::FindWindow('GLFW30', $title)
}
if ($hwnd -eq [IntPtr]::Zero) { Log-It 'FAIL: no game window'; return }
Log-It ("window {0}" -f $hwnd)

$deadline = (Get-Date).AddMinutes(3)
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Seconds 3
    if ((Test-Path "$root\_tools\$Log.log") -and
        (Select-String -Path "$root\_tools\$Log.log" -Pattern 'dev give sent' -Quiet)) { break }
}
Log-It 'world loaded'

# The client writes its own screenshots into a named folder a few seconds after summoning.
if ($InGameShots) {
    $shotDir = "$root\run-client\screenshots\魔力工艺"
    if (Test-Path $shotDir) { Remove-Item "$shotDir\*.png" -Force -ErrorAction SilentlyContinue }
    $deadline = (Get-Date).AddMinutes(2)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Seconds 3
        if (Select-String -Path "$root\_tools\$Log.log" -Pattern 'dev shots done' -Quiet) { break }
    }
    New-Item -ItemType Directory -Force -Path "$root\$Out" | Out-Null
    Get-ChildItem "$shotDir\*.png" -ErrorAction SilentlyContinue | ForEach-Object {
        Copy-Item $_.FullName "$root\$Out\$($_.Name)" -Force
        Log-It ("shot {0} {1} bytes" -f $_.Name, $_.Length)
    }
    Select-String -Path "$root\_tools\$Log.log" -Pattern 'dev shots|dev summon sent' |
        ForEach-Object { Log-It $_.Line }
    Get-Process java -ErrorAction SilentlyContinue |
        Where-Object { $_.WorkingSet64 -gt 500MB } |
        ForEach-Object { Stop-Process -Id $_.Id -Force }
    Log-It 'done'
    return
}

# Focus, then a click in the middle of the client area so the game grabs the mouse and takes keys.
[Mag.Win]::ShowWindow($hwnd, 9) | Out-Null
[Mag.Win]::BringWindowToTop($hwnd) | Out-Null
[Mag.Win]::SetForegroundWindow($hwnd) | Out-Null
Start-Sleep -Milliseconds 1200

$rect = New-Object Mag.Win+RECT
[Mag.Win]::GetClientRect($hwnd, [ref]$rect) | Out-Null
$cx = [int](($rect.Right - $rect.Left) / 2)
$cy = [int](($rect.Bottom - $rect.Top) / 2)
$lp = [IntPtr](($cy -shl 16) -bor ($cx -band 0xFFFF))
[Mag.Win]::PostMessage($hwnd, 0x0201, [IntPtr]1, $lp) | Out-Null
[Mag.Win]::PostMessage($hwnd, 0x0202, [IntPtr]0, $lp) | Out-Null
Start-Sleep -Milliseconds 800

function Send-Text([string]$text) {
    if ([Mag.Win]::GetForegroundWindow() -ne $hwnd) {
        Log-It 'WARN: game is not foreground, dropping keys'
        return $false
    }
    [System.Windows.Forms.SendKeys]::SendWait($text)
    return $true
}

function Send-Command([string]$command) {
    if (-not (Send-Text 't')) { return }
    Start-Sleep -Milliseconds 600
    if (-not (Send-Text $command)) { return }
    Start-Sleep -Milliseconds 400
    Send-Text '{ENTER}' | Out-Null
    Log-It "sent $command"
}

function Grab-Shot([string]$name) {
    Start-Sleep -Milliseconds 500
    # F2 writes its own timestamped file; the newest png after the key is the one this call wants.
    $before = @(Get-ChildItem "$root\run-client\screenshots\*.png" -ErrorAction SilentlyContinue)
    Send-Text '{F2}' | Out-Null
    $deadline = (Get-Date).AddSeconds(20)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $after = @(Get-ChildItem "$root\run-client\screenshots\*.png" -ErrorAction SilentlyContinue)
        if ($after.Count -gt $before.Count) {
            $newest = $after | Sort-Object LastWriteTime -Descending | Select-Object -First 1
            New-Item -ItemType Directory -Force -Path "$root\$Out" | Out-Null
            Copy-Item $newest.FullName "$root\$Out\$name.png" -Force
            Log-It "shot $name from $($newest.Name)"
            return
        }
    }
    Log-It "FAIL: no screenshot for $name"
}

# F1 first: the HUD and the held wand both sit over the creatures being photographed.
Send-Text '{F1}' | Out-Null
Start-Sleep -Milliseconds 600

# The creatures arrive on their own (see -Dmagicraft.devSummon); the only thing left to do here is
# aim the camera. Pitch is set through the view so the rigs stand in the middle of the frame rather
# than under the crosshair's default horizon line.
$script:shotIndex = 0
function Shoot([string]$name) {
    Start-Sleep -Seconds 2
    Grab-Shot $name
}

Shoot 'summon_all_first_person'

# Third person, from behind: the same creatures seen from the side the player is not looking from.
Send-Text '{F5}' | Out-Null
Start-Sleep -Milliseconds 1200
Shoot 'summon_all_third_person'

# Front view: two more F5 presses cycle past the back view to the front one.
Send-Text '{F5}' | Out-Null
Start-Sleep -Milliseconds 800
Send-Text '{F5}' | Out-Null
Start-Sleep -Milliseconds 1000
Shoot 'summon_all_front'

Send-Text '{F5}' | Out-Null
Send-Text '{F1}' | Out-Null
Log-It 'done'
