param(
    [int]$TimeoutSeconds = 30
)

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $project
$exe = Join-Path $workspace 'Builds\Windows\Probes\Networking\CatFishSlapProbe.exe'
if (-not (Test-Path -LiteralPath $exe)) {
    throw "Test player not found: $exe"
}

$run = Join-Path $workspace ('TestResults\Multiplayer\Networking\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$null = New-Item -ItemType Directory -Path $run -Force
$processes = @{}
$processIds = @{}
$commands = @{}
$sequence = @{}
$results = [ordered]@{
    HostStarts = 'NOT TESTED'
    ClientJoins = 'NOT TESTED'
    BothSeeTwoPlayers = 'NOT TESTED'
    CounterStartsAtZero = 'NOT TESTED'
    HostCounterSynchronizes = 'NOT TESTED'
    ClientCannotIncrease = 'NOT TESTED'
    ThirdPlayerRejected = 'NOT TESTED'
    ClientDisconnectUpdatesHost = 'NOT TESTED'
    ClientReconnects = 'NOT TESTED'
    HostDisconnectUpdatesClient = 'NOT TESTED'
    NewSessionResetsCounter = 'NOT TESTED'
}
$failure = $null

function Start-Game([string]$role) {
    $command = Join-Path $run "$role.command"
    $log = Join-Path $run "$role.log"
    [System.IO.File]::WriteAllText($command, '')
    $snapshot = Join-Path $run "$role.snapshot.json"
    $args = @('-batchmode', '-nographics', '-logFile', ('"' + $log + '"'),
        '-cfs-probe', '-cfs-role', $role, '-cfs-command-file', ('"' + $command + '"'),
        '-cfs-snapshot-file', ('"' + $snapshot + '"'))
    $processes[$role] = Start-Process -FilePath $exe -ArgumentList $args -PassThru -WindowStyle Hidden
    $processIds[$role] = $processes[$role].Id
    $commands[$role] = $command
    $sequence[$role] = 0
}

function Send-Command([string]$role, [string]$action) {
    $sequence[$role] = [int]$sequence[$role] + 1
    for($attempt = 0; $attempt -lt 20; $attempt++) {
        try { [System.IO.File]::WriteAllText($commands[$role], "$($sequence[$role]) $action"); return }
        catch { if($attempt -eq 19) { throw }; Start-Sleep -Milliseconds 50 }
    }
}

function Get-Snapshot([string]$role) {
    if (-not $processes.ContainsKey($role)) { return $null }
    $snapshot = Join-Path $run "$role.snapshot.json"
    if (-not (Test-Path -LiteralPath $snapshot)) { return $null }
    try {
        return ([System.IO.File]::ReadAllText($snapshot) | ConvertFrom-Json)
    } catch {
        return $null
    }
}

function Wait-For([scriptblock]$condition, [int]$seconds = $TimeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($seconds)
    do {
        $hostState = Get-Snapshot 'host'
        $clientState = Get-Snapshot 'client'
        $thirdState = Get-Snapshot 'third'
        if (& $condition $hostState $clientState $thirdState) { return }
        Start-Sleep -Milliseconds 250
    } while ((Get-Date) -lt $deadline)
    throw "Timed out after $seconds seconds. Host=$($hostState | ConvertTo-Json -Compress) Client=$($clientState | ConvertTo-Json -Compress) Third=$($thirdState | ConvertTo-Json -Compress)"
}

function Check([string]$name, [scriptblock]$condition) {
    try {
        Wait-For $condition
        $results[$name] = 'PASS'
        Write-Output "PASS $name"
    } catch {
        $results[$name] = 'FAIL'
        throw
    }
}

try {
    Start-Game 'host'
    Wait-For { param($h, $c, $t) $null -ne $h }
    Send-Command 'host' 'host'
    Check 'HostStarts' {
        param($h, $c, $t)
        $null -ne $h -and $h.host -and $h.clientConnected -and $h.stateSpawned -and
        $h.players -eq 1 -and $h.sessionVisible -and $h.identity -eq 'Player 1' -and
        $h.roleText -eq 'Host' -and $h.playersText -eq 'Connected Players: 1/2' -and $h.increaseVisible
    }

    Start-Game 'client'
    Wait-For { param($h, $c, $t) $null -ne $c }
    Send-Command 'client' 'join'
    Check 'ClientJoins' {
        param($h, $c, $t)
        $null -ne $c -and $c.clientConnected -and $c.sessionVisible -and
        $c.identity -eq 'Player 2' -and $c.roleText -eq 'Client' -and -not $c.increaseVisible
    }
    Check 'BothSeeTwoPlayers' {
        param($h, $c, $t)
        $h.players -eq 2 -and $c.players -eq 2 -and
        $h.playersText -eq 'Connected Players: 2/2' -and
        $c.playersText -eq 'Connected Players: 2/2'
    }
    Check 'CounterStartsAtZero' {
        param($h, $c, $t)
        $h.counter -eq 0 -and $c.counter -eq 0 -and
        $h.counterText -eq 'Test Counter: 0' -and $c.counterText -eq 'Test Counter: 0'
    }

    Send-Command 'host' 'increase'
    Check 'HostCounterSynchronizes' {
        param($h, $c, $t)
        $h.counter -eq 1 -and $c.counter -eq 1 -and
        $h.counterText -eq 'Test Counter: 1' -and $c.counterText -eq 'Test Counter: 1'
    }

    Send-Command 'client' 'attempt-client-increase'
    $clientCommand = $sequence['client']
    Wait-For { param($h, $c, $t)
        $null -ne $c -and $c.lastCommandId -ge $clientCommand
    }
    Start-Sleep -Seconds 1
    Check 'ClientCannotIncrease' {
        param($h, $c, $t)
        $h.counter -eq 1 -and $c.counter -eq 1 -and -not $c.increaseVisible
    }

    Start-Game 'third'
    Wait-For { param($h, $c, $t) $null -ne $t }
    Send-Command 'third' 'join'
    Check 'ThirdPlayerRejected' {
        param($h, $c, $t)
        $null -ne $t -and -not $t.clientConnected -and -not $t.sessionVisible -and
        $t.menuError -match 'Session is full' -and $h.players -eq 2 -and $c.players -eq 2
    }

    Send-Command 'client' 'disconnect'
    Check 'ClientDisconnectUpdatesHost' {
        param($h, $c, $t)
        $h.players -eq 1 -and $h.playersText -eq 'Connected Players: 1/2' -and
        -not $c.clientConnected -and -not $c.sessionVisible -and $c.menuStatus -eq 'Disconnected'
    }

    Send-Command 'client' 'join'
    Check 'ClientReconnects' {
        param($h, $c, $t)
        $h.players -eq 2 -and $c.players -eq 2 -and $c.clientConnected -and
        $h.counter -eq 1 -and $c.counter -eq 1
    }

    Send-Command 'host' 'disconnect'
    Check 'HostDisconnectUpdatesClient' {
        param($h, $c, $t)
        -not $h.listening -and -not $h.sessionVisible -and $h.menuStatus -eq 'Disconnected' -and
        -not $c.clientConnected -and -not $c.sessionVisible -and $c.menuStatus -eq 'Not connected'
    }

    Send-Command 'host' 'host'
    Wait-For { param($h, $c, $t) $h.host -and $h.players -eq 1 -and $h.counter -eq 0 }
    Send-Command 'client' 'join'
    Check 'NewSessionResetsCounter' {
        param($h, $c, $t)
        $h.players -eq 2 -and $c.players -eq 2 -and
        $h.counter -eq 0 -and $c.counter -eq 0 -and
        $h.counterText -eq 'Test Counter: 0' -and $c.counterText -eq 'Test Counter: 0'
    }
} catch {
    $failure = $_.Exception.Message
    Write-Output "FAIL $failure"
} finally {
    $snapshots = @{}
    foreach ($role in @('host', 'client', 'third')) {
        $snapshots[$role] = Get-Snapshot $role
        if ($processes.ContainsKey($role)) {
            $processes[$role].Refresh()
            if (-not $processes[$role].HasExited) { Send-Command $role 'exit' }
        }
    }
    Start-Sleep -Seconds 2
    foreach ($role in @('host', 'client', 'third')) {
        if ($processes.ContainsKey($role)) {
            $processes[$role].Refresh()
            if (-not $processes[$role].HasExited) {
                Stop-Process -Id $processes[$role].Id -Force
            }
        }
    }
    $report = [ordered]@{
        results = $results
        failure = $failure
        processIds = $processIds
        snapshots = $snapshots
        logDirectory = $run
    }
    $reportPath = Join-Path $run 'report.json'
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $reportPath -Encoding UTF8
    Write-Output "Report: $reportPath"
}

if ($failure) { exit 1 }
