param([int]$TimeoutSeconds = 35, [string]$JoinAddress = '127.0.0.1')

$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$workspace = Split-Path -Parent $project
$exe = Join-Path $workspace 'Builds\Windows\Probes\Fish\CatFishSlapProbe.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "Test player not found: $exe" }
$run = Join-Path $workspace ('TestResults\Multiplayer\Fish\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$null = New-Item -ItemType Directory -Path $run -Force
$processes = @{}
$sequences = @{}
$results = [ordered]@{
    TwoPlayersConnect = 'NOT TESTED'
    ThirdPlayerRejected = 'NOT TESTED'
    RpsResultAndPrivateHands = 'NOT TESTED'
    WinnerOnlyBuff = 'NOT TESTED'
    StaleAndInvalidBuffRejected = 'NOT TESTED'
    DebuffBlockedAtZero = 'NOT TESTED'
    BuffUiState = 'NOT TESTED'
    CommonFishDrawAndModifier = 'NOT TESTED'
    PrivateFishCollections = 'NOT TESTED'
    PublicTotalsSynchronize = 'NOT TESTED'
    RepeatedTurnAndDebuff = 'NOT TESTED'
    GoldenTilapiaBonus = 'NOT TESTED'
    PufferRecipientValidation = 'NOT TESTED'
    PufferTransferAndHp = 'NOT TESTED'
    InkStatusSynchronizes = 'NOT TESTED'
    WhaleProgressDoubling = 'NOT TESTED'
    WildSnakeTheft = 'NOT TESTED'
    WildSnakePrivacy = 'NOT TESTED'
    WildSnakeEmptyCollection = 'NOT TESTED'
    SlapPendingBlocksCards = 'NOT TESTED'
    InvalidSlapCompletionRejected = 'NOT TESTED'
    AttackerOnlyReset = 'NOT TESTED'
    DefenderPreserved = 'NOT TESTED'
    DisconnectDuringFishResolution = 'NOT TESTED'
    ReconnectClearsState = 'NOT TESTED'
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
        Start-Sleep -Milliseconds 150
    } while ((Get-Date) -lt $deadline)
    throw "Timeout: host=$($h | ConvertTo-Json -Compress -Depth 6) client=$($c | ConvertTo-Json -Compress -Depth 6)"
}

function Check([string]$name, [scriptblock]$condition) {
    try { Wait-For $condition; $results[$name] = 'PASS'; Write-Output "PASS $name" }
    catch { $results[$name] = 'FAIL'; throw }
}

function Send-Ack([string]$role, [string]$action) {
    Send-Command $role $action
    Wait-For { param($h,$c,$t) (Get-Snapshot $role).lastCommandId -ge $sequences[$role] }
}

function Reset-Session {
    Send-Ack 'client' 'disconnect'
    Wait-For { param($h,$c,$t) $h.players -eq 1 -and $h.phase -eq 0 -and -not $c.connected }
    Send-Ack 'client' 'join'
    Wait-For { param($h,$c,$t) $h.players -eq 2 -and $c.players -eq 2 -and
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.turnNumber -eq 1 -and $c.turnNumber -eq 1 }
}

function Force-Draws([string]$first, [string]$second) {
    Send-Ack 'host' "force:$first"
    Send-Ack 'host' "force:$second"
}

function Compare-Cards($a, $b) {
    if ($a.Symbol -eq $b.Symbol) { return [Math]::Sign([int]$a.Material - [int]$b.Material) }
    if (($a.Symbol -eq 0 -and $b.Symbol -eq 2) -or
        ($a.Symbol -eq 1 -and $b.Symbol -eq 0) -or
        ($a.Symbol -eq 2 -and $b.Symbol -eq 1)) { return 1 }
    return -1
}

function Begin-RpsTurn {
    $h = Get-Snapshot 'host'; $c = Get-Snapshot 'client'
    if ($h.phase -ne 1 -or $c.phase -ne 1) { throw 'RPS selection was not available' }
    $choice = $null
    for ($i = 0; $i -lt 3; $i++) {
        for ($j = 0; $j -lt 3; $j++) {
            $compare = Compare-Cards $h.hand[$i] $c.hand[$j]
            if ($compare -gt 0) { $choice = @{ host=$i; client=$j }; break }
            if ($compare -lt 0 -and $null -eq $choice) { $choice = @{ host=$i; client=$j } }
        }
        if ($null -ne $choice -and (Compare-Cards $h.hand[$choice.host] $c.hand[$choice.client]) -gt 0) { break }
    }
    if ($null -eq $choice) { throw 'Could not find a non-tie RPS pair' }
    $turn = $h.turnId
    Send-Ack 'host' "select-slot:$($choice.host)"
    Send-Ack 'client' "select-slot:$($choice.client)"
    Wait-For { param($hs,$cs,$ts) $hs.phase -eq 3 -and $cs.phase -eq 3 -and
        $hs.result.TurnId -eq $turn -and $cs.result.TurnId -eq $turn }
    $result = (Get-Snapshot 'host').result
    Send-Ack 'host' 'continue'
    Send-Ack 'client' 'continue'
    Wait-For { param($hs,$cs,$ts) $hs.phase -eq 5 -and $cs.phase -eq 5 }
    return [pscustomobject]@{ turn=$turn; winner=[int]$result.Winner; magnitude=[int]$result.ModifierMagnitudeKg }
}

function Finish-FishTurn([int]$winner, [string]$choice = 'boost', [string]$puffer = 'puffer-self') {
    $role = if ($winner -eq 1) { 'host' } else { 'client' }
    Send-Ack $role $choice
    Wait-For { param($h,$c,$t) $h.phase -in @(1,7,10,11) -and $c.phase -in @(1,7,10,11) }
    for ($attempt = 0; $attempt -lt 3; $attempt++) {
        $h = Get-Snapshot 'host'
        if ($h.phase -ne 7 -or $h.fish.PendingPufferOwner -eq 0) { break }
        $id = $h.fish.PendingPufferInstanceId
        $ownerRole = if ($h.fish.PendingPufferOwner -eq 1) { 'host' } else { 'client' }
        Send-Ack $ownerRole $puffer
        Wait-For { param($hs,$cs,$ts) $hs.phase -ne 7 -or $hs.fish.PendingPufferInstanceId -ne $id }
    }
    Wait-For { param($h,$c,$t) $h.phase -in @(1,10,11) -and $c.phase -eq $h.phase }
}

try {
    Start-Game 'host'
    Wait-For { param($h,$c,$t) $null -ne $h }
    Send-Ack 'host' 'host'
    Wait-For { param($h,$c,$t) $h.host -and $h.players -eq 1 }
    Start-Game 'client'
    Wait-For { param($h,$c,$t) $null -ne $c }
    Send-Ack 'client' "address:$JoinAddress"
    Send-Ack 'client' 'join'
    Check 'TwoPlayersConnect' { param($h,$c,$t) $h.players -eq 2 -and $c.players -eq 2 -and
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.fishPanelVisible -and $c.fishPanelVisible }
    Start-Game 'third'
    Wait-For { param($h,$c,$t) $null -ne $t }
    Send-Ack 'third' 'join'
    Check 'ThirdPlayerRejected' { param($h,$c,$t) $t.menuError -match 'Session is full' -and
        -not $t.connected -and $h.players -eq 2 -and $c.players -eq 2 }

    Force-Draws 'Tilapia' 'Tuna'
    $turn = Begin-RpsTurn
    Check 'RpsResultAndPrivateHands' { param($h,$c,$t) $h.result.Resolved -and $c.result.Resolved -and
        $h.result.Winner -eq $c.result.Winner -and $h.hand.Count -eq 3 -and $c.hand.Count -eq 3 -and
        @($h.hand | ForEach-Object Id | Where-Object { $_ -in @($c.hand | ForEach-Object Id) }).Count -eq 0 }
    Check 'BuffUiState' { param($h,$c,$t) $h.phase -eq 5 -and $c.phase -eq 5 -and
        $(if($turn.winner -eq 1){$h.boostInteractable -and -not $c.boostInteractable}else{$c.boostInteractable -and -not $h.boostInteractable}) }
    $loser = if ($turn.winner -eq 1) { 'client' } else { 'host' }
    $winner = if ($turn.winner -eq 1) { 'host' } else { 'client' }
    Send-Ack $loser "buff-raw:1:$($turn.turn)"
    Check 'WinnerOnlyBuff' { param($h,$c,$t) (Get-Snapshot $loser).rejection -eq 'Buff decision unavailable' -and $h.phase -eq 5 }
    Send-Ack $winner "buff-raw:99:$($turn.turn)"
    Send-Ack $winner "buff-raw:1:$($turn.turn - 1)"
    Check 'StaleAndInvalidBuffRejected' { param($h,$c,$t) (Get-Snapshot $winner).rejection -eq 'Buff decision unavailable' -and $h.phase -eq 5 }
    Send-Ack $winner "buff-raw:2:$($turn.turn)"
    Check 'DebuffBlockedAtZero' { param($h,$c,$t) (Get-Snapshot $winner).rejection -eq 'Buff decision unavailable' -and $h.phase -eq 5 -and
        -not $h.debuffInteractable -and -not $c.debuffInteractable }
    Finish-FishTurn $turn.winner
    $expected1 = 3 + $(if ($turn.winner -eq 1) { $turn.magnitude } else { 0 })
    $expected2 = 5 + $(if ($turn.winner -eq 2) { $turn.magnitude } else { 0 })
    Check 'CommonFishDrawAndModifier' { param($h,$c,$t) $h.privateFish.LastDraw.Type -eq 0 -and
        $c.privateFish.LastDraw.Type -eq 2 -and $h.privateFish.LastDraw.EffectiveWeightKg -eq $expected1 -and
        $c.privateFish.LastDraw.EffectiveWeightKg -eq $expected2 }
    Check 'PrivateFishCollections' { param($h,$c,$t) $h.privateFish.Cards.Count -eq 1 -and
        $c.privateFish.Cards.Count -eq 1 -and $h.privateFish.Cards[0].InstanceId -ne $c.privateFish.Cards[0].InstanceId -and
        $h.collectionText -match 'Tilapia' -and $c.collectionText -match 'Tuna' -and
        $h.opponentText -notmatch 'Tuna' -and $c.opponentText -notmatch 'Tilapia' -and
        -not ($h.fish.PSObject.Properties.Name -contains 'Type') }
    Check 'PublicTotalsSynchronize' { param($h,$c,$t) $h.fish.Player1WeightKg -eq $expected1 -and
        $c.fish.Player1WeightKg -eq $expected1 -and $h.fish.Player2WeightKg -eq $expected2 -and
        $c.fish.Player2WeightKg -eq $expected2 -and $h.player1Text -match "$expected1/15kg" -and
        $c.player2Text -match "$expected2/15kg" }

    Force-Draws 'Mackerel' 'Tilapia'
    $turn = Begin-RpsTurn
    $before1 = (Get-Snapshot 'host').fish.Player1WeightKg
    $before2 = (Get-Snapshot 'host').fish.Player2WeightKg
    $buffRole = if($turn.winner -eq 1){'host'}else{'client'}
    Check 'RepeatedTurnAndDebuff' { param($h,$c,$t) $h.phase -eq 5 -and $c.phase -eq 5 -and
        (Get-Snapshot $buffRole).debuffInteractable -and $h.turnNumber -eq 2 }
    Finish-FishTurn $turn.winner 'debuff'
    $after = Get-Snapshot 'host'
    if($after.fish.Player1WeightKg -ne $before1 + [Math]::Max(0,4-$(if($turn.winner -eq 2){$turn.magnitude}else{0})) -or
        $after.fish.Player2WeightKg -ne $before2 + [Math]::Max(0,3-$(if($turn.winner -eq 1){$turn.magnitude}else{0}))) {
        $results.RepeatedTurnAndDebuff = 'FAIL'; throw 'Debuff totals did not match effective card weights'
    }

    Reset-Session
    Force-Draws 'GoldenTilapia' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    Check 'GoldenTilapiaBonus' { param($h,$c,$t) $h.fish.Player1Hp -eq 3 -and
        $h.privateFish.Cards[0].EffectBonusKg -eq 2 -and
        $h.privateFish.Cards[0].EffectiveWeightKg -eq (7 + $(if($turn.winner -eq 1){$turn.magnitude}else{0})) -and
        $h.privateFish.LastDraw.EffectiveWeightKg -eq $h.privateFish.Cards[0].EffectiveWeightKg -and
        $h.drawText -match "= $($h.privateFish.Cards[0].EffectiveWeightKg)kg" -and
        $c.fish.Player1WeightKg -eq $h.fish.Player1WeightKg }

    Reset-Session
    Force-Draws 'Pufferfish' 'Tilapia'
    $turn = Begin-RpsTurn
    $buffRole = if($turn.winner -eq 1){'host'}else{'client'}
    Send-Ack $buffRole 'boost'
    Wait-For { param($h,$c,$t) $h.phase -eq 7 -and $h.fish.PendingPufferOwner -eq 1 }
    Send-Ack 'client' "puffer-raw:2:$($turn.turn)"
    Send-Ack 'host' "puffer-raw:3:$($turn.turn)"
    Check 'PufferRecipientValidation' { param($h,$c,$t) $h.rejection -eq 'Pufferfish choice unavailable' -and
        $c.rejection -eq 'Pufferfish choice unavailable' -and $h.fish.PendingPufferOwner -eq 1 }
    Send-Ack 'host' 'puffer-opponent'
    Wait-For { param($h,$c,$t) $h.phase -eq 1 -and $c.phase -eq 1 }
    Check 'PufferTransferAndHp' { param($h,$c,$t) $h.fish.Player2Hp -eq 2 -and $c.fish.Player2Hp -eq 2 -and
        $h.privateFish.Cards.Count -eq 0 -and $c.privateFish.Cards.Count -eq 2 -and
        @($c.privateFish.Cards | Where-Object { $_.Type -eq 4 -and $_.Owner -eq 2 }).Count -eq 1 }

    Reset-Session
    Force-Draws 'InkSquid' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    Check 'InkStatusSynchronizes' { param($h,$c,$t) $h.fish.Player2InkPenaltySeconds -eq 3 -and
        $c.fish.Player2InkPenaltySeconds -eq 3 -and $c.opponentText -match 'Ink' }

    Reset-Session
    Force-Draws 'Mackerel' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    $beforeWhale = (Get-Snapshot 'host').fish.Player1WeightKg
    Force-Draws 'Whale' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    $after = Get-Snapshot 'host'
    $ordinary = $beforeWhale + $after.privateFish.LastDraw.EffectiveWeightKg
    $expectedWhale = [Math]::Min(15, 2 * $ordinary)
    Check 'WhaleProgressDoubling' { param($h,$c,$t) $h.fish.Player1WeightKg -eq $expectedWhale -and
        $c.fish.Player1WeightKg -eq $expectedWhale -and $h.privateFish.LastDraw.Type -eq 7 }

    Reset-Session
    Force-Draws 'Tilapia' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    $victimId = (Get-Snapshot 'host').privateFish.Cards[0].InstanceId
    Force-Draws 'WildSnake' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    Check 'WildSnakeTheft' { param($h,$c,$t) $h.privateFish.Cards.Count -eq 1 -and
        $h.privateFish.Cards[0].Type -eq 8 -and $h.privateFish.Cards[0].EffectiveWeightKg -eq 0 -and
        @($c.privateFish.Cards | Where-Object { $_.InstanceId -eq $victimId -and $_.Owner -eq 2 }).Count -eq 1 }
    Check 'WildSnakePrivacy' { param($h,$c,$t) $h.fishEvent -match 'Wild Snake revealed' -and
        $c.fishEvent -match 'Wild Snake revealed' -and $h.fishEvent -notmatch 'Tilapia' -and
        $h.opponentText -notmatch 'Tilapia' -and $h.fish.Player1FishCount -eq 1 }

    Reset-Session
    Force-Draws 'WildSnake' 'Tilapia'
    $turn = Begin-RpsTurn
    Finish-FishTurn $turn.winner
    Check 'WildSnakeEmptyCollection' { param($h,$c,$t) $h.fishEvent -match 'no Fish to steal' -and
        $h.fish.Player1WeightKg -eq 0 -and $h.privateFish.Cards.Count -eq 1 }

    Reset-Session
    for($round=0; $round -lt 4; $round++) {
        $h = Get-Snapshot 'host'
        if($h.phase -eq 10) { break }
        Force-Draws 'Tuna' 'Tilapia'
        $turn = Begin-RpsTurn
        Finish-FishTurn $turn.winner
    }
    $pending = Get-Snapshot 'host'
    Check 'SlapPendingBlocksCards' { param($h,$c,$t) $h.phase -eq 10 -and $c.phase -eq 10 -and
        $h.fish.PendingSlapAttacker -in @(1,2) -and $h.fish.PendingSlapAttacker -eq $c.fish.PendingSlapAttacker }
    $attacker = $pending.fish.PendingSlapAttacker
    $defenderWeight = if($attacker -eq 1){$pending.fish.Player2WeightKg}else{$pending.fish.Player1WeightKg}
    $defenderCount = if($attacker -eq 1){$pending.fish.Player2FishCount}else{$pending.fish.Player1FishCount}
    Send-Ack 'client' "complete-id:$($pending.turnId)"
    Send-Ack 'host' "complete-id:$($pending.turnId - 1)"
    Send-Ack 'client' "select-id:$($pending.hand[0].Id):$($pending.turnId)"
    Check 'InvalidSlapCompletionRejected' { param($h,$c,$t) $h.rejection -eq 'Test Slap completion unavailable' -and
        $c.rejection -eq 'Wrong phase or stale turn' -and $h.phase -eq 10 }
    Send-Ack 'host' 'complete-slap'
    Check 'AttackerOnlyReset' { param($h,$c,$t) $h.phase -eq 1 -and $c.phase -eq 1 -and
        $(if($attacker -eq 1){$h.fish.Player1WeightKg -eq 0 -and $h.fish.Player1FishCount -eq 0}else{$h.fish.Player2WeightKg -eq 0 -and $h.fish.Player2FishCount -eq 0}) }
    Check 'DefenderPreserved' { param($h,$c,$t)
        $(if($attacker -eq 1){$h.fish.Player2WeightKg -eq $defenderWeight -and $h.fish.Player2FishCount -eq $defenderCount}else{$h.fish.Player1WeightKg -eq $defenderWeight -and $h.fish.Player1FishCount -eq $defenderCount}) }

    Reset-Session
    Force-Draws 'Pufferfish' 'Tilapia'
    $turn = Begin-RpsTurn
    $buffRole = if($turn.winner -eq 1){'host'}else{'client'}
    Send-Ack $buffRole 'boost'
    Wait-For { param($h,$c,$t) $h.phase -eq 7 -and $h.fish.PendingPufferOwner -eq 1 }
    Send-Ack 'client' 'disconnect'
    Check 'DisconnectDuringFishResolution' { param($h,$c,$t) $h.players -eq 1 -and $h.phase -eq 0 -and
        $h.fish.Player1FishCount -eq 0 -and -not $c.connected }
    Send-Ack 'client' 'join'
    Check 'ReconnectClearsState' { param($h,$c,$t) $h.players -eq 2 -and $c.players -eq 2 -and
        $h.phase -eq 1 -and $c.phase -eq 1 -and $h.turnNumber -eq 1 -and
        $h.fish.Player1Hp -eq 3 -and $h.fish.Player2Hp -eq 3 -and
        $h.fish.Player1FishCount -eq 0 -and $c.privateFish.Cards.Count -eq 0 }
} catch {
    $failure = $_.Exception.Message
    Write-Output "FAIL $failure"
} finally {
    $snapshots = @{}
    $ids = @{}
    foreach($role in @('host','client','third')) {
        $snapshots[$role] = Get-Snapshot $role
        if($processes.ContainsKey($role)) {
            $ids[$role] = $processes[$role].Id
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
    $report = [ordered]@{ results=$results; failure=$failure; processIds=$ids; joinAddress=$JoinAddress;
        snapshots=$snapshots; logDirectory=$run }
    $path = Join-Path $run 'report.json'
    $report | ConvertTo-Json -Depth 9 | Set-Content -LiteralPath $path -Encoding UTF8
    Write-Output "Report: $path"
}
if($failure) { exit 1 }
