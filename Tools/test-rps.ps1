param([int]$TimeoutSeconds = 30, [switch]$GraphicalCapture, [string]$JoinAddress = '127.0.0.1')

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $project
$exe = Join-Path $workspace 'Builds\Windows\Probes\RPS\CatFishSlapProbe.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Test player not found: $exe" }
$run = Join-Path $workspace ('TestResults\Multiplayer\RPS\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$null = New-Item -ItemType Directory -Path $run -Force
$processes = @{}
$sequences = @{}
$results = [ordered]@{
    TwoPlayersConnect = 'NOT TESTED'
    InvalidAddressRejected = 'NOT TESTED'
    SelectionUiState = 'NOT TESTED'
    CounterControlHidden = 'NOT TESTED'
    ThirdPlayerRejected = 'NOT TESTED'
    StartingHands = 'NOT TESTED'
    PrivateHands = 'NOT TESTED'
    OpponentCardRejected = 'NOT TESTED'
    InventedCardRejected = 'NOT TESTED'
    FirstSelectionLocks = 'NOT TESTED'
    LockedUiState = 'NOT TESTED'
    DuplicateSelectionRejected = 'NOT TESTED'
    StaleTurnRejected = 'NOT TESTED'
    SelectionHiddenBeforeResolution = 'NOT TESTED'
    ResultAgrees = 'NOT TESTED'
    ResultUiState = 'NOT TESTED'
    RulesAndModifier = 'NOT TESTED'
    UsedCardsReplaced = 'NOT TESTED'
    EarlyContinueWaits = 'NOT TESTED'
    DuplicateContinueDoesNotAdvance = 'NOT TESTED'
    RepeatedTurn = 'NOT TESTED'
    ExactTie = 'NOT TESTED'
    TieCardsReplacedAndContinues = 'NOT TESTED'
    DisconnectResetsMatch = 'NOT TESTED'
    PendingSelectionDisconnect = 'NOT TESTED'
    ReconnectStartsFreshMatch = 'NOT TESTED'
    ResultAcknowledgmentDisconnect = 'NOT TESTED'
    ReconnectAfterResultDisconnect = 'NOT TESTED'
    HostDisconnectHandled = 'NOT TESTED'
    HostRestartResetsMatch = 'NOT TESTED'
}
$failure = $null

function Start-Game([string]$role) {
    $command = Join-Path $run "$role.command"
    $snapshot = Join-Path $run "$role.snapshot.json"
    $log = Join-Path $run "$role.log"
    [System.IO.File]::WriteAllText($command, '')
    $graphics = if($GraphicalCapture){@('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-force-d3d11')}else{@('-batchmode','-nographics')}
    $args = @($graphics + @('-logFile',('"'+$log+'"'),'-cfs-rps-probe',
        '-cfs-role',$role,'-cfs-command-file',('"'+$command+'"'),'-cfs-snapshot-file',('"'+$snapshot+'"')))
    $processes[$role] = Start-Process -FilePath $exe -ArgumentList $args -PassThru -WindowStyle Hidden
    $sequences[$role] = 0
}

function Send-Command([string]$role, [string]$action) {
    $sequences[$role] = [int]$sequences[$role] + 1
    for($attempt = 0; $attempt -lt 20; $attempt++) {
        try { [System.IO.File]::WriteAllText((Join-Path $run "$role.command"), "$($sequences[$role]) $action"); return }
        catch { if($attempt -eq 19) { throw }; Start-Sleep -Milliseconds 50 }
    }
}

function Get-Snapshot([string]$role) {
    $path = Join-Path $run "$role.snapshot.json"
    if (-not (Test-Path -LiteralPath $path)) { return $null }
    try { return ([System.IO.File]::ReadAllText($path) | ConvertFrom-Json) } catch { return $null }
}

function Wait-For([scriptblock]$condition, [int]$seconds = $TimeoutSeconds) {
    $deadline = (Get-Date).AddSeconds($seconds)
    do {
        $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'; $t = Get-Snapshot 'third'
        if (& $condition $h $c $t) { return }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $deadline)
    throw "Timeout: host=$($h | ConvertTo-Json -Compress -Depth 5) client=$($c | ConvertTo-Json -Compress -Depth 5) third=$($t | ConvertTo-Json -Compress -Depth 5)"
}

function Check([string]$name, [scriptblock]$condition) {
    try { Wait-For $condition; $results[$name] = 'PASS'; Write-Output "PASS $name" }
    catch { $results[$name] = 'FAIL'; throw }
}

function Capture-Screen([string]$role, [string]$name) {
    if(-not $GraphicalCapture) { return }
    $path = Join-Path $run "$role-$name.png"
    Send-Command $role "screenshot:$name"
    Wait-For { param($h,$c,$t) Test-Path -LiteralPath $path }
    Write-Output "SCREENSHOT $path"
}

function Compare-Cards($a, $b) {
    if ($a.Symbol -eq $b.Symbol) { return [Math]::Sign([int]$a.Material - [int]$b.Material) }
    if (($a.Symbol -eq 0 -and $b.Symbol -eq 2) -or
        ($a.Symbol -eq 1 -and $b.Symbol -eq 0) -or
        ($a.Symbol -eq 2 -and $b.Symbol -eq 1)) { return 1 }
    return -1
}

try {
    Start-Game 'host'
    Wait-For { param($h,$c,$t) $null -ne $h }
    Capture-Screen 'host' 'menu'
    Send-Command 'host' 'host'
    Wait-For { param($h,$c,$t) $h.host -and $h.connected -and $h.players -eq 1 }
    Start-Game 'client'
    Wait-For { param($h,$c,$t) $null -ne $c }
    Send-Command 'client' 'address:not-an-address'
    Wait-For { param($h,$c,$t) $c.addressText -eq 'not-an-address' }
    Send-Command 'client' 'join'
    Check 'InvalidAddressRejected' { param($h,$c,$t)
        $c.menuError -eq 'Enter localhost or a valid IPv4 address.' -and -not $c.connected -and $c.menuVisible
    }
    Send-Command 'client' "address:$JoinAddress"
    Wait-For { param($h,$c,$t) $c.addressText -eq $JoinAddress }
    Send-Command 'client' 'join'
    Check 'TwoPlayersConnect' { param($h,$c,$t)
        $h.players -eq 2 -and $c.players -eq 2 -and $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.turnId -eq $c.turnId -and $h.turnId -gt 0 -and
        $c.addressText -eq $JoinAddress -and -not $h.menuVisible -and -not $c.menuVisible
    }
    Check 'CounterControlHidden' { param($h,$c,$t) -not $h.counterVisible -and -not $c.counterVisible }
    Start-Game 'third'
    Wait-For { param($h,$c,$t) $null -ne $t }
    Send-Command 'third' 'join'
    Check 'ThirdPlayerRejected' { param($h,$c,$t)
        $t.menuError -match 'Session is full' -and -not $t.connected -and $h.players -eq 2 -and $c.players -eq 2
    }
    Check 'StartingHands' { param($h,$c,$t)
        $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        $h.handTurnId -eq $h.turnId -and $c.handTurnId -eq $c.turnId -and
        (@($h.hand | ForEach-Object Symbol | Sort-Object -Unique).Count -eq 3) -and
        (@($c.hand | ForEach-Object Symbol | Sort-Object -Unique).Count -eq 3)
    }
    Check 'SelectionUiState' { param($h,$c,$t)
        $h.statusText -eq 'Select an RPS card' -and $c.statusText -eq 'Select an RPS card' -and
        $h.phaseText -eq 'Phase: RPSSelection' -and $c.phaseText -eq 'Phase: RPSSelection' -and
        @($h.cardsInteractable | Where-Object { $_ }).Count -eq 3 -and
        @($c.cardsInteractable | Where-Object { $_ }).Count -eq 3 -and
        -not $h.continueVisible -and -not $c.continueVisible -and
        $h.disconnectInteractable -and $c.disconnectInteractable
    }
    Capture-Screen 'host' 'selection'
    Capture-Screen 'client' 'selection'
    Check 'PrivateHands' { param($h,$c,$t)
        (@($h.hand | ForEach-Object Id | Where-Object { $_ -in @($c.hand | ForEach-Object Id) }).Count -eq 0) -and
        (-not $c.result.Resolved) -and (-not $h.result.Resolved)
    }

    $firstHostId = (Get-Snapshot 'host').hand[0].Id
    $firstClientId = (Get-Snapshot 'client').hand[0].Id
    $firstTurnId = (Get-Snapshot 'host').turnId
    Send-Command 'client' "select-id:$($firstHostId):$firstTurnId"
    Check 'OpponentCardRejected' { param($h,$c,$t)
        $c.rejection -eq 'Card is not in your hand' -and -not $h.clientLocked -and -not $c.clientLocked
    }
    Send-Command 'client' "select-id:999999:$firstTurnId"
    Wait-For { param($h,$c,$t) $c.lastCommandId -ge $sequences['client'] }
    Check 'InventedCardRejected' { param($h,$c,$t)
        $c.rejection -eq 'Card is not in your hand' -and -not $h.clientLocked -and -not $c.clientLocked
    }
    Send-Command 'host' 'select-slot:0'
    Check 'FirstSelectionLocks' { param($h,$c,$t) $h.hostLocked -and $c.hostLocked -and -not $h.clientLocked }
    Check 'LockedUiState' { param($h,$c,$t)
        $h.statusText -eq 'Selection locked - waiting for opponent' -and
        @($h.cardsInteractable | Where-Object { $_ }).Count -eq 0 -and
        @($c.cardsInteractable | Where-Object { $_ }).Count -eq 3 -and
        -not $h.resultVisible -and -not $c.resultVisible
    }
    Send-Command 'host' "select-id:$($firstHostId):$firstTurnId"
    Check 'DuplicateSelectionRejected' { param($h,$c,$t)
        $h.rejection -eq 'Selection already locked' -and $h.hostLocked -and -not $h.clientLocked
    }
    Send-Command 'client' "select-id:$($firstClientId):$($firstTurnId - 1)"
    Check 'StaleTurnRejected' { param($h,$c,$t)
        $c.rejection -eq 'Wrong phase or stale turn' -and -not $h.clientLocked
    }
    Check 'SelectionHiddenBeforeResolution' { param($h,$c,$t)
        $h.phase -eq 1 -and $c.phase -eq 1 -and -not $h.result.Resolved -and -not $c.result.Resolved -and
        -not $c.resultVisible -and -not $h.resultVisible
    }
    Send-Command 'client' 'select-slot:0'
    Check 'ResultAgrees' { param($h,$c,$t)
        $h.phase -eq 3 -and $c.phase -eq 3 -and $h.result.Resolved -and $c.result.Resolved -and
        ($h.result | ConvertTo-Json -Compress -Depth 5) -eq ($c.result | ConvertTo-Json -Compress -Depth 5) -and
        $h.resultText -match 'Player 1:' -and $c.resultText -match 'Player 1:'
    }
    Check 'ResultUiState' { param($h,$c,$t)
        $h.resultVisible -and $c.resultVisible -and $h.continueVisible -and $c.continueVisible -and
        $h.continueInteractable -and $c.continueInteractable -and
        @($h.cardsInteractable | Where-Object { $_ }).Count -eq 0 -and
        @($c.cardsInteractable | Where-Object { $_ }).Count -eq 0
    }
    Capture-Screen 'host' 'result'
    Capture-Screen 'client' 'result'
    Check 'RulesAndModifier' { param($h,$c,$t)
        $comparison = Compare-Cards $h.result.Player1Card $h.result.Player2Card
        $expectedWinner = if($comparison -gt 0){1}elseif($comparison -lt 0){2}else{0}
        $expectedModifier = if($expectedWinner -eq 0){0}else{3 - [int]$(if($expectedWinner -eq 1){$h.result.Player1Card.Material}else{$h.result.Player2Card.Material})}
        $h.result.Winner -eq $expectedWinner -and $h.result.ModifierMagnitudeKg -eq $expectedModifier
    }
    Check 'UsedCardsReplaced' { param($h,$c,$t)
        $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        $firstHostId -notin @($h.hand | ForEach-Object Id) -and
        $firstClientId -notin @($c.hand | ForEach-Object Id) -and
        @($h.hand | ForEach-Object Id | Sort-Object -Unique).Count -eq 3 -and
        @($c.hand | ForEach-Object Id | Sort-Object -Unique).Count -eq 3
    }
    Send-Command 'host' 'continue'
    Check 'EarlyContinueWaits' { param($h,$c,$t)
        $h.phase -eq 3 -and $c.phase -eq 3 -and $h.turnId -eq $firstTurnId -and
        -not $h.continueInteractable -and $c.continueInteractable
    }
    Send-Command 'host' "continue-id:$firstTurnId"
    Wait-For { param($h,$c,$t) $h.lastCommandId -ge $sequences['host'] }
    Check 'DuplicateContinueDoesNotAdvance' { param($h,$c,$t)
        $h.phase -eq 3 -and $c.phase -eq 3 -and $h.turnId -eq $firstTurnId -and $c.turnId -eq $firstTurnId
    }
    Send-Command 'client' 'continue'
    Check 'RepeatedTurn' { param($h,$c,$t)
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.turnId -gt $firstTurnId -and
        $h.turnId -eq $c.turnId -and $h.turnNumber -eq 2 -and $h.hand.Count -eq 3 -and $c.hand.Count -eq 3
    }

    $tied = $false
    $tieHostId = 0; $tieClientId = 0
    for($attempt = 0; $attempt -lt 25 -and -not $tied; $attempt++) {
        $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
        $hIndex = 0; $cIndex = 0
        for($i = 0; $i -lt 3; $i++) {
            for($j = 0; $j -lt 3; $j++) {
                if($h.hand[$i].Symbol -eq $c.hand[$j].Symbol -and $h.hand[$i].Material -eq $c.hand[$j].Material) {
                    $hIndex = $i; $cIndex = $j; break
                }
            }
            if($h.hand[$hIndex].Symbol -eq $c.hand[$cIndex].Symbol -and $h.hand[$hIndex].Material -eq $c.hand[$cIndex].Material) { break }
        }
        $expectTie = $h.hand[$hIndex].Symbol -eq $c.hand[$cIndex].Symbol -and $h.hand[$hIndex].Material -eq $c.hand[$cIndex].Material
        if($expectTie) { $tieHostId = $h.hand[$hIndex].Id; $tieClientId = $c.hand[$cIndex].Id }
        $turn = $h.turnId
        Send-Command 'host' "select-slot:$hIndex"; Send-Command 'client' "select-slot:$cIndex"
        Wait-For { param($hs,$cs,$ts) $hs.phase -eq 3 -and $cs.phase -eq 3 -and $hs.result.TurnId -eq $turn -and $cs.result.TurnId -eq $turn }
        $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
        if($expectTie) { $tied = $h.result.Winner -eq 0 -and $c.result.Winner -eq 0 -and $h.result.ModifierMagnitudeKg -eq 0 -and $c.result.ModifierMagnitudeKg -eq 0 }
        if(-not $tied) {
            Send-Command 'host' 'continue'; Send-Command 'client' 'continue'
            Wait-For { param($hs,$cs,$ts) $hs.phase -eq 1 -and $cs.phase -eq 1 -and $hs.turnId -gt $turn -and $hs.handTurnId -eq $hs.turnId -and $cs.handTurnId -eq $cs.turnId }
        }
    }
    if($tied) { $results.ExactTie = 'PASS'; Write-Output 'PASS ExactTie' }
    else { $results.ExactTie = 'FAIL'; throw 'No exact-tie result within 25 turns' }

    $tieTurn = (Get-Snapshot 'host').turnId
    Send-Command 'host' 'continue'; Send-Command 'client' 'continue'
    Check 'TieCardsReplacedAndContinues' { param($h,$c,$t)
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.turnId -gt $tieTurn -and
        $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        $tieHostId -notin @($h.hand | ForEach-Object Id) -and
        $tieClientId -notin @($c.hand | ForEach-Object Id)
    }

    Send-Command 'host' 'select-slot:0'
    Check 'PendingSelectionDisconnect' { param($h,$c,$t)
        $h.hostLocked -and $c.hostLocked -and -not $h.clientLocked -and $h.phase -eq 1
    }
    Send-Command 'client' 'disconnect'
    Check 'DisconnectResetsMatch' { param($h,$c,$t)
        $h.players -eq 1 -and $h.phase -eq 0 -and $h.hand.Count -eq 0 -and -not $c.connected
    }
    Send-Command 'client' 'join'
    Check 'ReconnectStartsFreshMatch' { param($h,$c,$t)
        $h.players -eq 2 -and $c.players -eq 2 -and $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.turnNumber -eq 1 -and $c.turnNumber -eq 1 -and $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        @($h.cardsInteractable | Where-Object { $_ }).Count -eq 3 -and
        @($c.cardsInteractable | Where-Object { $_ }).Count -eq 3
    }
    $resultDisconnectTurn = (Get-Snapshot 'host').turnId
    Send-Command 'host' 'select-slot:0'; Send-Command 'client' 'select-slot:0'
    Wait-For { param($h,$c,$t) $h.phase -eq 3 -and $c.phase -eq 3 -and $h.result.TurnId -eq $resultDisconnectTurn }
    Send-Command 'host' 'continue'
    Check 'ResultAcknowledgmentDisconnect' { param($h,$c,$t)
        $h.phase -eq 3 -and $c.phase -eq 3 -and -not $h.continueInteractable -and $c.continueInteractable
    }
    Send-Command 'client' 'disconnect'
    Wait-For { param($h,$c,$t) $h.players -eq 1 -and $h.phase -eq 0 -and -not $h.result.Resolved -and -not $c.connected }
    Send-Command 'client' 'join'
    Check 'ReconnectAfterResultDisconnect' { param($h,$c,$t)
        $h.players -eq 2 -and $c.players -eq 2 -and $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.turnNumber -eq 1 -and $c.turnNumber -eq 1 -and -not $h.result.Resolved -and -not $c.result.Resolved -and
        -not $h.continueVisible -and -not $c.continueVisible
    }
    Send-Command 'host' 'disconnect'
    Check 'HostDisconnectHandled' { param($h,$c,$t) -not $h.listening -and -not $c.connected }
    Send-Command 'host' 'host'
    Wait-For { param($h,$c,$t) $h.host -and $h.players -eq 1 -and $h.phase -eq 0 -and $h.turnNumber -eq 0 }
    Send-Command 'client' 'join'
    Check 'HostRestartResetsMatch' { param($h,$c,$t)
        $h.players -eq 2 -and $c.players -eq 2 -and $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.turnNumber -eq 1 -and $c.turnNumber -eq 1 -and $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        -not $h.result.Resolved -and -not $c.result.Resolved
    }
} catch {
    $failure = $_.Exception.Message
    Write-Output "FAIL $failure"
} finally {
    $snapshots = @{}
    foreach($role in @('host','client','third')) {
        $snapshots[$role] = Get-Snapshot $role
        if($processes.ContainsKey($role)) {
            $processes[$role].Refresh()
            if(-not $processes[$role].HasExited) { Send-Command $role 'exit' }
        }
    }
    Start-Sleep -Seconds 2
    foreach($role in @('host','client','third')) {
        if($processes.ContainsKey($role)) {
            $processes[$role].Refresh()
            if(-not $processes[$role].HasExited) { Stop-Process -Id $processes[$role].Id -Force }
        }
    }
    $report = [ordered]@{ results=$results; failure=$failure; joinAddress=$JoinAddress; graphicalCapture=[bool]$GraphicalCapture; snapshots=$snapshots; logDirectory=$run }
    $path = Join-Path $run 'report.json'
    $report | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $path -Encoding UTF8
    Write-Output "Report: $path"
}
if($failure) { exit 1 }
