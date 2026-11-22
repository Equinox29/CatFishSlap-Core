param([int]$TimeoutSeconds = 45, [string]$JoinAddress = '127.0.0.1')

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $project
$exe = Join-Path $workspace 'Builds\Windows\Probes\Match\CatFishSlapProbe.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Test player not found: $exe" }
$run = Join-Path $workspace ('TestResults\Multiplayer\Match\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$null = New-Item -ItemType Directory -Path $run -Force
$processes = @{}
$sequences = @{}
$results = [ordered]@{
    TwoPlayersConnect = 'NOT TESTED'
    SameRoundAndScore = 'NOT TESTED'
    RpsAndFishSynchronize = 'NOT TESTED'
    InkPenaltyConsumed = 'NOT TESTED'
    SlapThresholdAndRoles = 'NOT TESTED'
    InvalidAndStalePatternRejected = 'NOT TESTED'
    PrivateUntilBothLocked = 'NOT TESTED'
    DuplicatePatternRejected = 'NOT TESTED'
    BlockedSlapNoDamage = 'NOT TESTED'
    BothClientsSameSlapResult = 'NOT TESTED'
    AttackerOnlyReset = 'NOT TESTED'
    DefenderWeightPreserved = 'NOT TESTED'
    RpsResumesAfterSlap = 'NOT TESTED'
    ThreeHitsClampHp = 'NOT TESTED'
    RoundVictoryAndScore = 'NOT TESTED'
    RoundResetAndScorePersistence = 'NOT TESTED'
    FreshRoundClearsFishEvent = 'NOT TESTED'
    BestOfThreeMatchComplete = 'NOT TESTED'
    ActionsBlockedAfterMatch = 'NOT TESTED'
    NewMatchResetsState = 'NOT TESTED'
    NewMatchClearsFishEvent = 'NOT TESTED'
    DisconnectDuringSlap = 'NOT TESTED'
    ReconnectFreshMatch = 'NOT TESTED'
    PufferfishRoundDefeat = 'NOT TESTED'
    NoExtraFishAfterKnockout = 'NOT TESTED'
    DisconnectDuringRoundTransition = 'NOT TESTED'
    TimeoutAutoPattern = 'NOT TESTED'
    FullMatchEndToEnd = 'NOT TESTED'
    BothQualifyPlayer1First = 'NOT TESTED'
    ImmediatePlayer2Slap = 'NOT TESTED'
    BothResetsPlayer1First = 'NOT TESTED'
    BothQualifyPlayer2First = 'NOT TESTED'
    ImmediatePlayer1Slap = 'NOT TESTED'
    BothResetsPlayer2First = 'NOT TESTED'
    RpsOnlyAfterConsecutiveSlaps = 'NOT TESTED'
    KnockoutPreventsQueuedSlap = 'NOT TESTED'
}
$failure = $null

function Start-Game([string]$role) {
    $command = Join-Path $run "$role.command"
    $snapshot = Join-Path $run "$role.snapshot.json"
    $log = Join-Path $run "$role.log"
    [System.IO.File]::WriteAllText($command, '')
    $args = @('-batchmode','-nographics','-logFile',('"'+$log+'"'),'-cfs-fish-probe',
        '-cfs-role',$role,'-cfs-command-file',('"'+$command+'"'),'-cfs-snapshot-file',('"'+$snapshot+'"'),
        '-cfs-fish-seed','314159')
    $processes[$role] = Start-Process -FilePath $exe -ArgumentList $args -PassThru -WindowStyle Hidden
    $sequences[$role] = 0
}

function Send-Command([string]$role, [string]$action) {
    $sequences[$role] = [int]$sequences[$role] + 1
    for($attempt=0; $attempt -lt 20; $attempt++) {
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
        $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
        if (& $condition $h $c) { return }
        Start-Sleep -Milliseconds 120
    } while ((Get-Date) -lt $deadline)
    throw "Timeout: host=$($h | ConvertTo-Json -Compress -Depth 8) client=$($c | ConvertTo-Json -Compress -Depth 8)"
}

function Check([string]$name, [scriptblock]$condition, [int]$seconds = $TimeoutSeconds) {
    try { Wait-For $condition $seconds; $results[$name] = 'PASS'; Write-Output "PASS $name" }
    catch { $results[$name] = 'FAIL'; throw }
}

function Send-Ack([string]$role, [string]$action) {
    Send-Command $role $action
    Wait-For { param($h,$c) (Get-Snapshot $role).lastCommandId -ge $sequences[$role] }
}

function Compare-Cards($a,$b) {
    if($a.Symbol -eq $b.Symbol) { return [Math]::Sign([int]$a.Material - [int]$b.Material) }
    if(($a.Symbol -eq 0 -and $b.Symbol -eq 2) -or
        ($a.Symbol -eq 1 -and $b.Symbol -eq 0) -or
        ($a.Symbol -eq 2 -and $b.Symbol -eq 1)) { return 1 }
    return -1
}

function Play-FishTurn([int]$winner,[string]$fish1,[string]$fish2) {
    $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
    if($h.phase -ne 1 -or $c.phase -ne 1) { throw 'RPS turn unavailable' }
    Send-Ack 'host' "force-rps:$winner"
    $expectedHost = if($winner -eq 1){0}else{2}
    $expectedClient = if($winner -eq 1){2}else{0}
    Wait-For { param($hs,$cs) $hs -and $cs -and $hs.turnId -eq $cs.turnId -and
        $hs.hand[0].Symbol -eq $expectedHost -and $cs.hand[0].Symbol -eq $expectedClient }
    $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
    Send-Ack 'host' "force:$fish1"
    Send-Ack 'host' "force:$fish2"
    $choice = $null
    for($i=0;$i -lt 3;$i++) {
        for($j=0;$j -lt 3;$j++) {
            $compare = Compare-Cards $h.hand[$i] $c.hand[$j]
            if(($winner -eq 1 -and $compare -gt 0) -or ($winner -eq 2 -and $compare -lt 0)) {
                $choice = @{ host=$i; client=$j }; break
            }
        }
        if($choice) { break }
    }
    if(-not $choice) { throw 'No winning RPS pair found' }
    $turn = $h.turnId
    Send-Ack 'host' "select-slot:$($choice.host)"
    Send-Ack 'client' "select-slot:$($choice.client)"
    Wait-For { param($hs,$cs) $hs.phase -eq 3 -and $cs.phase -eq 3 -and
        $hs.result.Winner -eq $winner -and $cs.result.Winner -eq $winner }
    Send-Ack 'host' 'continue'
    Send-Ack 'client' 'continue'
    Wait-For { param($hs,$cs) $hs.phase -eq 5 -and $cs.phase -eq 5 }
    Send-Ack $(if($winner -eq 1){'host'}else{'client'}) 'boost'
    Wait-For { param($hs,$cs) $hs.phase -in @(1,7,13,17,18) -and $cs.phase -eq $hs.phase }
    for($pending=0;$pending -lt 2;$pending++) {
        $current = Get-Snapshot 'host'
        if($current.phase -ne 7 -or $current.fish.PendingPufferOwner -eq 0) { break }
        $owner = if($current.fish.PendingPufferOwner -eq 1){'host'}else{'client'}
        Send-Ack $owner 'puffer-self'
        Wait-For { param($hs,$cs) $hs.phase -ne 7 -or
            $hs.fish.PendingPufferInstanceId -ne $current.fish.PendingPufferInstanceId }
    }
    Wait-For { param($hs,$cs) $hs.phase -in @(1,13,17,18) -and $cs.phase -eq $hs.phase }
    return $turn
}

function Reach-Slap([int]$winner,[string]$fish1,[string]$fish2) {
    for($i=0;$i -lt 5;$i++) {
        if((Get-Snapshot 'host').phase -eq 13) { return }
        $null = Play-FishTurn $winner $fish1 $fish2
    }
    throw 'Slap threshold was not reached in five Fish turns'
}

function Exercise-ConsecutiveSlaps([int]$first) {
    $second = 3 - $first
    for($i=0;$i -lt 3;$i++) {
        $attackerFish = if($i -lt 2){'Mackerel'}else{'Squid'}
        $hostFish = if($first -eq 1){$attackerFish}else{'Tuna'}
        $clientFish = if($first -eq 2){$attackerFish}else{'Tuna'}
        $null = Play-FishTurn $first $hostFish $clientFish
    }
    $qualifyName = if($first -eq 1){'BothQualifyPlayer1First'}else{'BothQualifyPlayer2First'}
    Check $qualifyName { param($h,$c) $h.phase -eq 13 -and $c.phase -eq 13 -and
        $h.match.Attacker -eq $first -and $c.match.Attacker -eq $first -and
        $(if($first -eq 1){$h.fish.Player1WeightKg}else{$h.fish.Player2WeightKg}) -gt 15 -and
        $(if($second -eq 1){$h.fish.Player1WeightKg}else{$h.fish.Player2WeightKg}) -eq 15 }
    $turn = (Get-Snapshot 'host').turnId
    $slapId = (Get-Snapshot 'host').match.SlapId
    Send-Ack 'host' 'lock-slap'
    Send-Ack 'client' 'lock-slap'
    Wait-For { param($h,$c) $h.phase -eq 15 -and $c.phase -eq 15 -and
        $h.match.Slap.Damage -eq 0 -and $c.match.Slap.Damage -eq 0 }
    Check $(if($first -eq 1){'BothResetsPlayer1First'}else{'BothResetsPlayer2First'}) {
        param($h,$c) $h.fish.Player1Hp -eq 3 -and $h.fish.Player2Hp -eq 3 -and
        $(if($first -eq 1){$h.fish.Player1WeightKg}else{$h.fish.Player2WeightKg}) -eq 0 -and
        $(if($second -eq 1){$h.fish.Player1WeightKg}else{$h.fish.Player2WeightKg}) -eq 15 -and
        $h.fish.Player1WeightKg -eq $c.fish.Player1WeightKg -and
        $h.fish.Player2WeightKg -eq $c.fish.Player2WeightKg }
    Send-Ack 'host' 'continue-slap'
    Send-Ack 'client' 'continue-slap'
    Check $(if($second -eq 1){'ImmediatePlayer1Slap'}else{'ImmediatePlayer2Slap'}) {
        param($h,$c) $h.phase -eq 13 -and $c.phase -eq 13 -and
        $h.match.Attacker -eq $second -and $c.match.Attacker -eq $second -and
        $h.match.SlapId -eq $slapId + 1 -and $c.match.SlapId -eq $slapId + 1 -and
        $h.turnId -eq $turn -and $c.turnId -eq $turn -and
        $h.fish.Player1WeightKg -eq $c.fish.Player1WeightKg -and
        $h.fish.Player2WeightKg -eq $c.fish.Player2WeightKg } 8
    Send-Ack 'host' 'lock-slap'
    Send-Ack 'client' 'lock-slap'
    Wait-For { param($h,$c) $h.phase -eq 15 -and $c.phase -eq 15 -and
        $h.match.Slap.Damage -eq 0 -and $c.match.Slap.Damage -eq 0 -and
        $h.fish.Player1WeightKg -eq 0 -and $h.fish.Player2WeightKg -eq 0 -and
        $c.fish.Player1WeightKg -eq 0 -and $c.fish.Player2WeightKg -eq 0 }
    Send-Ack 'host' 'continue-slap'
    Send-Ack 'client' 'continue-slap'
    Check 'RpsOnlyAfterConsecutiveSlaps' { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.turnId -gt $turn -and $c.turnId -gt $turn -and $h.match.Round -eq 1 -and
        $h.fish.Player1Hp -eq 3 -and $h.fish.Player2Hp -eq 3 }
}

try {
    Start-Game 'host'
    Wait-For { param($h,$c) $null -ne $h }
    Send-Ack 'host' 'host'
    Wait-For { param($h,$c) $h.host -and $h.players -eq 1 }
    Start-Game 'client'
    Wait-For { param($h,$c) $null -ne $c }
    Send-Ack 'client' "address:$JoinAddress"
    Send-Ack 'client' 'join'
    Check 'TwoPlayersConnect' { param($h,$c) $h.players -eq 2 -and $c.players -eq 2 -and
        $h.phase -eq 1 -and $c.phase -eq 1 }
    Check 'SameRoundAndScore' { param($h,$c) $h.match.Round -eq 1 -and $c.match.Round -eq 1 -and
        $h.match.Player1Wins -eq 0 -and $c.match.Player2Wins -eq 0 }

    $null = Play-FishTurn 1 'InkSquid' 'Tilapia'
    Check 'RpsAndFishSynchronize' { param($h,$c) $h.result.Resolved -and $c.result.Resolved -and
        $h.fish.Player1WeightKg -eq $c.fish.Player1WeightKg -and $h.privateFish.Cards.Count -eq 1 -and
        $c.privateFish.Cards.Count -eq 1 -and $h.privateFish.Cards[0].Type -eq 6 -and
        $c.privateFish.Cards[0].Type -eq 0 }
    Reach-Slap 1 'Tuna' 'Tilapia'
    Check 'SlapThresholdAndRoles' { param($h,$c) $h.phase -eq 13 -and $c.phase -eq 13 -and
        $h.match.Attacker -eq 1 -and $c.match.Attacker -eq 1 -and $h.slapOverlayVisible -and
        $c.slapOverlayVisible -and $h.slapHeading -match 'ATTACKER' -and $c.slapHeading -match 'DEFENDER' }
    Check 'InkPenaltyConsumed' { param($h,$c) $h.match.Player1Seconds -le 10 -and
        $c.match.Player2Seconds -le 7 -and $h.fish.Player2InkPenaltySeconds -eq 0 -and
        $c.fish.Player2InkPenaltySeconds -eq 0 }
    $slapId = (Get-Snapshot 'host').match.SlapId
    Send-Ack 'client' "slap-raw:$($slapId - 1):0:0:0"
    Send-Ack 'client' "slap-raw:${slapId}:2:0:0"
    Check 'InvalidAndStalePatternRejected' { param($h,$c) $c.rejection -eq 'Slap pattern unavailable or invalid' -and
        $h.phase -eq 13 -and -not $c.match.Player2Locked }
    Send-Ack 'host' 'lock-slap'
    Check 'PrivateUntilBothLocked' { param($h,$c) $h.match.Player1Locked -and $c.match.Player1Locked -and
        -not $c.match.Player2Locked -and -not $c.match.Slap.Resolved -and $c.slapResult -eq '' }
    Send-Ack 'host' "slap-raw:${slapId}:1:1:1"
    Check 'DuplicatePatternRejected' { param($h,$c) $h.rejection -eq 'Slap pattern unavailable or invalid' -and
        $h.phase -eq 13 }
    Send-Ack 'client' 'lock-slap'
    Check 'BlockedSlapNoDamage' { param($h,$c) $h.phase -eq 15 -and $c.phase -eq 15 -and
        $h.match.Slap.Damage -eq 0 -and $h.fish.Player2Hp -eq 3 -and $c.fish.Player2Hp -eq 3 }
    Check 'BothClientsSameSlapResult' { param($h,$c) $h.match.Slap.SlapId -eq $c.match.Slap.SlapId -and
        $h.match.Slap.HitMask -eq $c.match.Slap.HitMask -and $h.slapResult -match 'BLOCKED' -and
        $c.slapResult -match 'BLOCKED' }
    Check 'AttackerOnlyReset' { param($h,$c) $h.fish.Player1WeightKg -eq 0 -and
        $c.fish.Player1WeightKg -eq 0 -and $h.privateFish.Cards.Count -eq 0 }
    $defenderWeight = (Get-Snapshot 'host').fish.Player2WeightKg
    Check 'DefenderWeightPreserved' { param($h,$c) $defenderWeight -gt 0 -and
        $h.fish.Player2WeightKg -eq $defenderWeight -and $c.fish.Player2WeightKg -eq $defenderWeight }
    Send-Ack 'host' 'continue-slap'
    Send-Ack 'client' 'continue-slap'
    Check 'RpsResumesAfterSlap' { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.match.Round -eq 1 -and $h.match.Player1Wins -eq 0 }

    Reach-Slap 2 'Tilapia' 'Tuna'
    $firstRoundSlap = (Get-Snapshot 'host').match.SlapId
    Send-Ack 'host' 'lock-slap'
    foreach($slot in 1..3) { Send-Ack 'client' "slap-right:$slot" }
    Send-Ack 'client' 'lock-slap'
    Check 'ThreeHitsClampHp' { param($h,$c) $h.match.Slap.SlapId -eq $firstRoundSlap -and
        $h.match.Slap.Damage -eq 3 -and $h.fish.Player1Hp -eq 0 -and $c.fish.Player1Hp -eq 0 }
    Check 'RoundVictoryAndScore' { param($h,$c) $h.phase -eq 17 -and $c.phase -eq 17 -and
        $h.match.RoundWinner -eq 2 -and $h.match.Player2Wins -eq 1 -and $c.match.Player2Wins -eq 1 }
    Send-Ack 'host' 'continue-round'
    Send-Ack 'client' 'continue-round'
    Check 'RoundResetAndScorePersistence' { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.match.Round -eq 2 -and $c.match.Round -eq 2 -and $h.match.Player2Wins -eq 1 -and
        $h.fish.Player1Hp -eq 3 -and $h.fish.Player2Hp -eq 3 -and
        $h.fish.Player1WeightKg -eq 0 -and $h.fish.Player2WeightKg -eq 0 -and
        $h.privateFish.Cards.Count -eq 0 -and $c.privateFish.Cards.Count -eq 0 }
    Check 'FreshRoundClearsFishEvent' { param($h,$c) $h.fishEvent -eq '' -and $c.fishEvent -eq '' } 5

    Reach-Slap 2 'Tilapia' 'Tuna'
    Send-Ack 'host' 'lock-slap'
    foreach($slot in 1..3) { Send-Ack 'client' "slap-right:$slot" }
    Send-Ack 'client' 'lock-slap'
    Check 'BestOfThreeMatchComplete' { param($h,$c) $h.phase -eq 18 -and $c.phase -eq 18 -and
        $h.match.Player2Wins -eq 2 -and $c.match.Player2Wins -eq 2 -and
        $h.match.MatchWinner -eq 2 -and $c.match.MatchWinner -eq 2 }
    $card = (Get-Snapshot 'host').hand[0].Id
    $turn = (Get-Snapshot 'host').turnId
    Send-Ack 'host' "select-id:$($card):$turn"
    Check 'ActionsBlockedAfterMatch' { param($h,$c) $h.rejection -eq 'Wrong phase or stale turn' -and
        $h.phase -eq 18 -and $c.phase -eq 18 }
    Send-Ack 'host' 'new-match'
    Check 'NewMatchResetsState' { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.match.Round -eq 1 -and $h.match.Player1Wins -eq 0 -and $h.match.Player2Wins -eq 0 -and
        $h.fish.Player1Hp -eq 3 -and $h.fish.Player2Hp -eq 3 }
    Check 'NewMatchClearsFishEvent' { param($h,$c) $h.fishEvent -eq '' -and $c.fishEvent -eq '' } 5
    $results.FullMatchEndToEnd = 'PASS'; Write-Output 'PASS FullMatchEndToEnd'

    Exercise-ConsecutiveSlaps 1
    Exercise-ConsecutiveSlaps 2

    for($i=0;$i -lt 3;$i++) {
        $attackerFish = if($i -lt 2){'Mackerel'}else{'Squid'}
        $null = Play-FishTurn 1 $attackerFish 'Tuna'
    }
    $knockoutSlap = (Get-Snapshot 'host').match.SlapId
    Send-Ack 'host' 'lock-slap'
    foreach($slot in 1..3) { Send-Ack 'client' "slap-right:$slot" }
    Send-Ack 'client' 'lock-slap'
    Wait-For { param($h,$c) $h.phase -eq 17 -and $c.phase -eq 17 }
    Start-Sleep -Milliseconds 700
    Check 'KnockoutPreventsQueuedSlap' { param($h,$c) $h.phase -eq 17 -and $c.phase -eq 17 -and
        $h.match.SlapId -eq $knockoutSlap -and $c.match.SlapId -eq $knockoutSlap -and
        $h.match.RoundWinner -eq 1 -and $c.match.RoundWinner -eq 1 -and
        $h.match.Player1Wins -eq 1 -and $c.match.Player1Wins -eq 1 -and
        $h.fish.Player2Hp -eq 0 -and $c.fish.Player2Hp -eq 0 }
    Send-Ack 'host' 'continue-round'
    Send-Ack 'client' 'continue-round'
    Wait-For { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $h.match.Round -eq 2 -and $h.fish.Player1WeightKg -eq 0 -and
        $h.fish.Player2WeightKg -eq 0 }

    Reach-Slap 1 'Tuna' 'Tilapia'
    Send-Ack 'client' 'disconnect'
    Check 'DisconnectDuringSlap' { param($h,$c) $h.players -eq 1 -and $h.phase -eq 0 -and
        $h.match.Round -eq 0 -and -not $c.connected }
    Send-Ack 'client' 'join'
    Check 'ReconnectFreshMatch' { param($h,$c) $h.players -eq 2 -and $c.players -eq 2 -and
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.match.Round -eq 1 -and
        $h.match.Player2Wins -eq 0 -and $h.fish.Player1WeightKg -eq 0 }

    for($i=0;$i -lt 3;$i++) { $null = Play-FishTurn 1 'Pufferfish' 'Tilapia' }
    Check 'PufferfishRoundDefeat' { param($h,$c) $h.phase -eq 17 -and $c.phase -eq 17 -and
        $h.fish.Player1Hp -eq 0 -and $c.fish.Player1Hp -eq 0 -and
        $h.match.RoundWinner -eq 2 -and $h.match.Player2Wins -eq 1 }
    Check 'NoExtraFishAfterKnockout' { param($h,$c) $h.fish.Player2FishCount -eq 2 -and
        $c.fish.Player2FishCount -eq 2 }
    Send-Ack 'client' 'disconnect'
    Check 'DisconnectDuringRoundTransition' { param($h,$c) $h.phase -eq 0 -and
        $h.match.Round -eq 0 -and -not $c.connected }
    Send-Ack 'client' 'join'
    Wait-For { param($h,$c) $h.phase -eq 1 -and $c.phase -eq 1 -and $h.match.Round -eq 1 }
    Reach-Slap 1 'Tuna' 'Tilapia'
    Check 'TimeoutAutoPattern' { param($h,$c) $h.phase -in @(14,15,17,18) -and
        $c.phase -eq $h.phase -and $h.match.Player1Locked -and $h.match.Player2Locked -and
        $h.match.Slap.Resolved -and $h.match.Slap.SlapId -eq $c.match.Slap.SlapId }
} catch {
    $failure = $_.Exception.Message
    Write-Output "FAIL $failure"
} finally {
    $snapshots = @{}; $ids = @{}
    foreach($role in @('host','client')) {
        $snapshots[$role] = Get-Snapshot $role
        if($processes.ContainsKey($role)) {
            $ids[$role] = $processes[$role].Id
            $processes[$role].Refresh()
            if(-not $processes[$role].HasExited) { Send-Command $role 'exit' }
        }
    }
    Start-Sleep -Seconds 2
    foreach($role in @('host','client')) {
        if($processes.ContainsKey($role)) {
            $processes[$role].Refresh()
            if(-not $processes[$role].HasExited) { Stop-Process -Id $processes[$role].Id -Force }
        }
    }
    $report = [ordered]@{ results=$results; failure=$failure; processIds=$ids;
        joinAddress=$JoinAddress; snapshots=$snapshots; logDirectory=$run }
    $path = Join-Path $run 'report.json'
    $report | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $path -Encoding UTF8
    Write-Output "Report: $path"
}
if($failure) { exit 1 }
