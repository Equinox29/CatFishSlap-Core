param([switch]$Build, [switch]$NoArrange, [switch]$Wait)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $project
$exe = Join-Path $workspace 'Builds\Windows\CatFishSlap.exe'
$data = Join-Path $workspace 'Builds\Windows\CatFishSlap_Data'

function Invoke-UnityMethod([string]$method) {
    $versionLine = Get-Content (Join-Path $project 'ProjectSettings\ProjectVersion.txt') |
        Where-Object { $_ -match '^m_EditorVersion:\s*(\S+)' } | Select-Object -First 1
    if (-not $versionLine -or $versionLine -notmatch '^m_EditorVersion:\s*(\S+)')
    { throw 'Could not read the required Unity Editor version.' }
    $editor = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$($Matches[1])\Editor\Unity.exe"
    if (-not (Test-Path -LiteralPath $editor))
    { throw "Unity Editor is not installed at $editor. Build from Unity: CatFishSlap > Playtest > Build Playable Windows Game." }
    if (Get-Process Unity -ErrorAction SilentlyContinue)
    { throw 'Close the Unity Editor before using -Build, then retry.' }
    $log = Join-Path $workspace 'Logs\Builds\playtest-launcher-build.log'
    $null = New-Item -ItemType Directory -Path (Split-Path -Parent $log) -Force
    Write-Host "Running Unity $method (this can take a few minutes)..."
    $arguments = @('-batchmode','-nographics','-quit','-projectPath',('"'+$project+'"'),
        '-logFile',('"'+$log+'"'),'-executeMethod',$method)
    $process = Start-Process -FilePath $editor -ArgumentList $arguments -PassThru -WindowStyle Hidden
    Wait-Process -Id $process.Id -Timeout 900
    $process.Refresh()
    if ($process.ExitCode -ne 0) { throw "Unity $method failed. See $log" }
}

if ($Build) {
    if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets\Scenes\MultiplayerGame.unity')))
    { Invoke-UnityMethod 'CatFishSlap.Phase5.Editor.MultiplayerSceneBuilder.CreateScene' }
    Invoke-UnityMethod 'CatFishSlap.Phase5.Editor.WindowsBuild.BuildWindowsPlayer'
}
if (-not (Test-Path -LiteralPath $exe) -or -not (Test-Path -LiteralPath $data)) {
    throw "Playable build is missing. In Unity choose CatFishSlap > Playtest > Build Playable Windows Game, or rerun this script with -Build. Expected: $exe"
}

Add-Type -AssemblyName System.Windows.Forms
$screen = [System.Windows.Forms.Screen]::AllScreens |
    Sort-Object { $_.WorkingArea.Width } -Descending | Select-Object -First 1
$area = $screen.WorkingArea
$gap = 20
$pairWidth = [int][Math]::Floor(($area.Width - $gap - 16) / 2)
$sideBySide = -not $NoArrange -and $pairWidth -ge 760
$width = if ($sideBySide) { [Math]::Min(940, $pairWidth) }
    else { [Math]::Min(1000, $area.Width - 24) }
$height = [Math]::Min(800, $area.Height - 24)
if ($width -lt 640 -or $height -lt 560)
{ throw "Usable display area is too small for the current UI: $($area.Width)x$($area.Height)." }

$run = Join-Path $workspace ('Logs\Playtests\Current\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$null = New-Item -ItemType Directory -Path $run -Force
$common = @('-screen-fullscreen','0','-screen-width',"$width",'-screen-height',"$height")
$hostLog = Join-Path $run 'player1-host.log'
$clientLog = Join-Path $run 'player2-client.log'
$hostProcess = Start-Process -FilePath $exe -ArgumentList ($common + @('-logFile',('"'+$hostLog+'"'))) -PassThru -WindowStyle Normal
$clientProcess = Start-Process -FilePath $exe -ArgumentList ($common + @('-logFile',('"'+$clientLog+'"'))) -PassThru -WindowStyle Normal

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class CfsWindow {
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool MoveWindow(IntPtr handle, int x, int y, int width, int height, bool repaint);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    public static extern bool SetWindowText(IntPtr handle, string text);
}
'@

function Wait-ForWindow([System.Diagnostics.Process]$process) {
    for ($attempt = 0; $attempt -lt 80; $attempt++) {
        $process.Refresh()
        if ($process.HasExited) { return [IntPtr]::Zero }
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) { return $process.MainWindowHandle }
        Start-Sleep -Milliseconds 250
    }
    return [IntPtr]::Zero
}

$hostWindow = Wait-ForWindow $hostProcess
$clientWindow = Wait-ForWindow $clientProcess
if ($hostWindow -ne [IntPtr]::Zero) { [void][CfsWindow]::SetWindowText($hostWindow, 'CatFishSlap - Player 1 HOST') }
if ($clientWindow -ne [IntPtr]::Zero) { [void][CfsWindow]::SetWindowText($clientWindow, 'CatFishSlap - Player 2 CLIENT') }
if ($sideBySide -and $hostWindow -ne [IntPtr]::Zero -and $clientWindow -ne [IntPtr]::Zero) {
    $left = $area.X + [int][Math]::Floor(($area.Width - ($width * 2 + $gap)) / 2)
    $top = $area.Y + [int][Math]::Floor(($area.Height - $height) / 2)
    $placedHost = [CfsWindow]::MoveWindow($hostWindow, $left, $top, $width, $height, $true)
    $placedClient = [CfsWindow]::MoveWindow($clientWindow, $left + $width + $gap, $top, $width, $height, $true)
    if (-not ($placedHost -and $placedClient))
    { Write-Warning 'Window positioning failed. Use Windows Snap (Win+Left / Win+Right) to arrange them.' }
} else {
    Write-Warning 'Side-by-side positioning was unavailable. Use Windows Snap or move the windows manually.'
}

@{ hostPid=$hostProcess.Id; clientPid=$clientProcess.Id; executable=$exe;
    hostLog=$hostLog; clientLog=$clientLog } | ConvertTo-Json |
    Set-Content -LiteralPath (Join-Path $run 'processes.json') -Encoding UTF8
Write-Host "Player 1 HOST: PID $($hostProcess.Id)"
Write-Host "Player 2 CLIENT: PID $($clientProcess.Id)"
Write-Host "Window size: ${width}x${height}. Logs: $run"
Write-Host 'In the left window click Host Game. In the right window leave Server IP at 127.0.0.1 and click Join Game.'
Write-Host 'Switch between windows with Alt+Tab or by clicking them. Close each with Exit Game on its menu or the window X.'
if ($Wait) { Wait-Process -Id @($hostProcess.Id, $clientProcess.Id) }
