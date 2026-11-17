$ErrorActionPreference = 'Stop'
$samplePath = 'C:\Users\hunG\.codex\attachments\df9db6d7-96e5-4d53-ac3a-f046ea564cad\Pasted text.txt'
$raw = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String((Get-Content -LiteralPath $samplePath -Raw).Trim()))
$sample = [xml]('<clipboard>' + $raw + '</clipboard>')
$doc = [xml]'<clipboard><nodes timestamp="1793248198666" /></clipboard>'
$nodes = $doc.clipboard.nodes
$nodes.SetAttribute('timestamp', [string][DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds())
$script:nextId = 1000
$script:positions = @{}
function Add-Cell($tag, $label, $x, $y, $attributes = @{}) {
    $template = $sample.clipboard.nodes.SelectSingleNode($tag)
    if ($null -eq $template -and $tag -eq 'mxDrainShapeCell') {
        $template = $sample.clipboard.nodes.SelectSingleNode('mxSourceShapeCell')
        $cell = $doc.CreateElement($tag)
        foreach ($attribute in $template.Attributes) { $cell.SetAttribute($attribute.Name, $attribute.Value) }
        foreach ($child in $template.ChildNodes) { [void]$cell.AppendChild($doc.ImportNode($child, $true)) }
        $cell.SetAttribute('style', $cell.GetAttribute('style').Replace('source-shape', 'drain-shape'))
    } else {
    $cell = $doc.ImportNode($template, $true)
    }
    $script:nextId++
    $id = [string]$script:nextId
    $cell.SetAttribute('id', $id)
    $cell.SetAttribute('index', [string]($script:nextId - 1001))
    $cell.SetAttribute('parent', '2')
    $cell.SetAttribute('value', $label)
    foreach ($key in $attributes.Keys) { $cell.SetAttribute($key, [string]$attributes[$key]) }
    $geometry = $cell.SelectSingleNode('mxGeometry')
    $geometry.RemoveAll()
    foreach ($pair in @{as='geometry';newFormat='1';x=$x;y=$y;width=46;height=46}.GetEnumerator()) { $geometry.SetAttribute($pair.Key, [string]$pair.Value) }
    foreach ($child in @($cell.ChildNodes)) { if ($child.Name -ne 'mxGeometry') { [void]$cell.RemoveChild($child) } }
    [void]$nodes.AppendChild($cell)
    $script:positions[$id] = @(([double]$x + 23), ([double]$y + 23))
    return $id
}
function Link($from, $to, $type, $value, $state = $false, $extra = @{}) {
    $tag = if ($state) { 'mxStateConnectionCell' } else { 'mxResourceConnectionCell' }
    $attrs = @{source=$from;target=$to;formulaType=$type;formulaValue=$value;resource='Graphite';colorCoding='0'}
    foreach ($key in $extra.Keys) { $attrs[$key] = $extra[$key] }
    $id = Add-Cell $tag '' 0 0 $attrs
    $cell = $nodes.SelectSingleNode("*[@id='$id']")
    if (-not $extra.ContainsKey('formulaTypeParams')) { $cell.RemoveAttribute('formulaTypeParams') }
    $geometry = $cell.SelectSingleNode('mxGeometry')
    $geometry.RemoveAll()
    $geometry.SetAttribute('as','geometry'); $geometry.SetAttribute('newFormat','1')
    $pt = $doc.CreateElement('formulaPoint')
    $pt.SetAttribute('x', [string](($script:positions[$from][0] + $script:positions[$to][0]) / 2))
    $pt.SetAttribute('y', [string](($script:positions[$from][1] + $script:positions[$to][1]) / 2 - 12))
    [void]$geometry.AppendChild($pt)
    $script:positions[$id] = @(([double]$pt.GetAttribute('x')), ([double]$pt.GetAttribute('y')))
    return $id
}
function Pool($label,$x,$y) { Add-Cell 'mxPoolShapeCell' $label $x $y @{number=0;resource='Graphite';displayCapacity=-1} }
function Source($label,$x,$y,$mode='passive') { Add-Cell 'mxSourceShapeCell' $label $x $y @{activation=$mode;resource='Graphite'} }
function Gate($label,$x,$y) { Add-Cell 'mxGateShapeCell' $label $x $y @{distributionMode='dice'} }
function Trigger($from,$to) { [void](Link $from $to 'trigger' '' $true @{formulaTypeParams='receiving-resource'}) }
$clock = Source '1 step = 1 second' 0 120 'automatic'
$encounter = Gate 'Encounter / player decision' 230 120
Link $clock $encounter 'number' 1
$safe = Pool 'Safe climb / no threat' 470 -80
$pickupCheck = Gate 'Safe area: find a shield?' 230 -100
$crawler = Gate 'Crawler: dodge in time?' 470 180
$flying = Gate 'Flying enemy: attack in jump window?' 470 520
Link $encounter $pickupCheck 'chance' 60
Link $encounter $crawler 'chance' 25
Link $encounter $flying 'chance' 15
$timing = Gate 'Successful dodge: Perfect?' 720 100
$collision = Pool 'Collision attempts (check shield first)' 720 400
Link $crawler $timing 'chance' 90
Link $crawler $collision 'chance' 10
$normal = Pool 'Normal dodge (no bonus)' 980 -80
$perfect = Pool 'Current Perfect combo (reset on missed opportunity)' 980 120
Link $timing $normal 'chance' 70
Link $timing $perfect 'chance' 30
$kills = Pool 'Enemy defeated events' 720 640
Link $flying $kills 'chance' 80
Link $flying $collision 'chance' 20
$perfectReward = Source 'Perfect reward: 100 / 150 / 200' 1230 120
Trigger $perfect $perfectReward
$perfectPoints = Pool 'Perfect points' 1480 120
$perfectFlow = Link $perfectReward $perfectPoints 'number' 0
$bonus = Add-Cell 'mxMachinationRegisterCell' 'Perfect bonus for current combo' 1230 -100 @{formula='100+50*min(2,max(0,combo-1))';initialValue=100;updateInEachStep=1}
[void](Link $perfect $bonus 'variable' 'combo' $true)
# '=' is the documented overwrite modifier: assign Register value to the flow.
[void](Link $bonus $perfectFlow 'modify-value' '' $true @{formulaTypeParams='overwrite'})
$reset = Add-Cell 'mxDrainShapeCell' 'Missed Perfect: reset combo only' 980 -260 @{activation='passive';resource='Graphite'}
[void](Link $perfect $reset 'all' 'all')
Trigger $normal $reset
# Shield has no expiry timer. It is consumed only when a collision asks for it.
$pickup = Pool 'Shield pickup events' 230 -830
Link $pickupCheck $safe 'chance' 90
Link $pickupCheck $pickup 'chance' 10
$shieldSource = Source 'Collect shield (no score reward)' 560 -830
Trigger $pickup $shieldSource
$shield = Add-Cell 'mxPoolShapeCell' 'SHIELD: 0 or 1 / no time expiry' 980 -830 @{number=0;resource='Graphite';capacity=1;displayCapacity=1;overflow='block';activation='passive';actionMode='pull-any'}
[void](Link $shieldSource $shield 'number' 1)
$consumeShield = Add-Cell 'mxDrainShapeCell' 'Collision: consume exactly 1 shield' 980 400 @{activation='passive';actionMode='pull-all';resource='Graphite'}
[void](Link $shield $consumeShield 'number' 1)
Trigger $collision $consumeShield
$savedSource = Source 'Shield blocked the hit' 1230 400
Trigger $consumeShield $savedSource
$saved = Pool 'Hits blocked / keep playing' 1480 400
[void](Link $savedSource $saved 'number' 1)
# A blocked collision breaks the Perfect streak but preserves all earned points.
Trigger $consumeShield $reset
$deathSource = Source 'No shield: fatal hit' 1230 900
[void](Link $consumeShield $deathSource 'reverse-trigger' '' $true)
$failure = Pool 'Unprotected fatal collision' 1480 900
[void](Link $deathSource $failure 'number' 1)
$killReward = Source 'Kill reward' 980 640
Trigger $kills $killReward
$killPoints = Pool 'Combat points' 1480 640
Link $killReward $killPoints 'number' 75
$height = Pool 'Height meters (variable scroll speed)' 230 -380
$heightFlow = Link $clock $height 'number' 0 $false @{allowDecimals='1'}
$speed = Add-Cell 'mxMachinationRegisterCell' 'Scroll speed (m/s): 3 -> 5' 560 -380 @{formula='min(5,3*pow(1.03,height/100))';initialValue=3;updateInEachStep=1}
[void](Link $height $speed 'variable' 'height' $true)
[void](Link $speed $heightFlow 'modify-value' '' $true @{formulaTypeParams='overwrite'})
$score = Add-Cell 'mxMachinationRegisterCell' 'TOTAL SCORE' 1760 120 @{formula='floor(height)*10+perfect+combat';initialValue=0;updateInEachStep=1}
Link $height $score 'variable' 'height' $true
Link $perfectPoints $score 'variable' 'perfect' $true
Link $killPoints $score 'variable' 'combat' $true
$end = Add-Cell 'mxEndConditionShapeCell' 'GAME OVER / restart a new run' 1760 900
Link $failure $end 'condition' 0 $true @{formulaTypeParams='greater-than'}
$note = Add-Cell 'mxTextCell' 'NEON ASCENT - CORE LOOP v3 | Shield: start at 0, capacity 1; no expiry timer. Pickup chance 10% in safe areas (6% per step overall), assumed for tuning. First collision consumes 1 shield and continues; no shield -> fatal hit -> Game Over. Shield block breaks Perfect combo; earned points stay. No score for pickup/block. No immunity after the shield breaks. Speed=min(5,3*1.03^(height/100)); score=floor(height)*10+Perfect+Combat; Perfect rewards 100/150/200. Existing encounter/skill probabilities unchanged. 1 step=1s, coarser than Unity FixedUpdate. Shield is a new design, not implemented in Unity. Website simulation not yet verified.' 0 -1110
$noteCell = $nodes.SelectSingleNode("*[@id='$note']/mxGeometry")
$noteCell.SetAttribute('width','1600'); $noteCell.SetAttribute('height','150')
$utf8 = New-Object Text.UTF8Encoding($false)
$outDir = $PSScriptRoot
$xml = $nodes.OuterXml
# Preserve the clipboard envelope used by Machinations, including resource lists.
foreach ($resourceList in $sample.clipboard.SelectNodes('resources')) { $xml += $resourceList.OuterXml }
[IO.File]::WriteAllText((Join-Path $outDir 'NeonAscent-CoreMechanics.xml'), $xml, $utf8)
[IO.File]::WriteAllText((Join-Path $outDir 'NeonAscent-CoreMechanics.txt'), [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($xml)), $utf8)
$ids = @{}
foreach ($cell in $nodes.ChildNodes) { if ($ids.ContainsKey($cell.id)) { throw 'Duplicate ID' }; $ids[$cell.id] = $true }
foreach ($cell in $nodes.ChildNodes) {
    if ($cell.HasAttribute('source') -and (-not $ids.ContainsKey($cell.source) -or -not $ids.ContainsKey($cell.target))) { throw 'Dangling connection' }
}
foreach ($gateCell in $nodes.SelectNodes('mxGateShapeCell')) {
    $sum = 0
    foreach ($edge in $nodes.SelectNodes("mxResourceConnectionCell[@source='$($gateCell.id)']")) { $sum += [double]$edge.formulaValue }
    if ($sum -ne 100) { throw 'Gate probabilities must sum to 100' }
}
$encoded = [IO.File]::ReadAllText((Join-Path $outDir 'NeonAscent-CoreMechanics.txt'))
if ([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($encoded)) -cne $xml) { throw 'Base64 roundtrip failed' }
Write-Output "Created and validated $($nodes.ChildNodes.Count) cells: unique IDs, connection targets, gate probabilities, Base64 roundtrip."
