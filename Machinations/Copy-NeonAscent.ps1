$ErrorActionPreference = 'Stop'
$textPath = Join-Path $PSScriptRoot 'NeonAscent-CoreMechanics.txt'
$xmlPath = Join-Path $PSScriptRoot 'NeonAscent-CoreMechanics.xml'
$encoded = [IO.File]::ReadAllText($textPath).Trim()
$xml = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($encoded))
$timestampPattern = '(<nodes\b[^>]*\btimestamp=")(\d+)(")'
if ([regex]::Matches($xml, $timestampPattern).Count -ne 1) {
    throw 'Expected exactly one Machinations nodes timestamp.'
}
# Machinations rejects diagram clipboard data once its timestamp is 10 minutes old.
# Change only that attribute; preserve all diagram nodes, formulas and resources.
$now = [string][DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
$xml = [regex]::Replace($xml, $timestampPattern, { param($match) $match.Groups[1].Value + $now + $match.Groups[3].Value })
$payload = [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($xml))
$utf8 = New-Object Text.UTF8Encoding($false)
[IO.File]::WriteAllText($xmlPath, $xml, $utf8)
[IO.File]::WriteAllText($textPath, $payload, $utf8)
Set-Clipboard -Value $payload
Write-Output 'Copied the updated diagram. Paste into Machinations within 10 minutes; run this helper again whenever needed.'
