<#
.SYNOPSIS
  Automated checks for the audio distribution guard (Test-LtAudioDistribution, used by Deploy-Web.ps1).
  Offline: builds version.json objects and licence registers in memory; never calls Wrangler or uploads.
  Optional -BuildPath: also evaluates a real build folder against the real register (no approval given).
  Exit code 0 = all checks passed.
#>
[CmdletBinding()]
param([string[]]$BuildPath)
$ErrorActionPreference = 'Stop'
Import-Module (Join-Path $PSScriptRoot '..\LifetopiaWeb.psm1') -Force

$script:failed = 0; $script:passed = 0
function Assert-Case([string]$Name, $Result, [bool]$ExpectAllowed, [string]$ReasonLike) {
    $ok = ($Result.Allowed -eq $ExpectAllowed) -and (-not $ReasonLike -or $Result.Reason -like $ReasonLike)
    if ($ok) { $script:passed++; Write-LtOk "$Name -> $(if ($Result.Allowed) { 'ALLOWED' } else { 'REFUSED' })" }
    else { $script:failed++; Write-LtErr "$Name -> Allowed=$($Result.Allowed) Reason='$($Result.Reason)' (expected Allowed=$ExpectAllowed, reason like '$ReasonLike')" }
}
function New-Ver([string]$Content, [string]$Date, $Audio) {
    $o = [ordered]@{ contentMode = $Content; buildDate = $Date }
    if ($null -ne $Audio) { $o.audio = $Audio }
    return ([pscustomobject]$o | ConvertTo-Json -Depth 8 | ConvertFrom-Json)   # same shape as a parsed version.json
}
$files = @(
    [ordered]@{ path = 'BGM/bgm_night_v01.wav'; sha256 = ('a' * 64) },
    [ordered]@{ path = 'SFX/sfx_ui_click_v01.wav'; sha256 = ('b' * 64) }
)
$fp = Get-LtAudioFingerprint $files
$withAudio = [ordered]@{ present = $true; files = $files; fingerprint = $fp }
function New-Reg([string]$StatusA, [string]$StatusB) {
    $e = @()
    if ($StatusA) { $e += [ordered]@{ sha256 = ('a' * 64); status = $StatusA } }
    if ($StatusB) { $e += [ordered]@{ sha256 = ('b' * 64); status = $StatusB } }
    return ([pscustomobject]@{ entries = $e } | ConvertTo-Json -Depth 5 | ConvertFrom-Json)
}
$since = '2026-12-06T16:00:00Z'
$after = '2026-12-07T10:00:00Z'; $before = '2026-12-03T15:43:53Z'

Write-LtStep 'Audio guard - synthetic cases'
Assert-Case 'Public build, audio record present=false' (Test-LtAudioDistribution -Version (New-Ver 'public-placeholder' $after ([ordered]@{ present = $false; files = @(); fingerprint = '' })) -Register (New-Reg) -GuardSince $since) $true 'Build contains no audio*'
Assert-Case 'Public build without audio record (legacy)' (Test-LtAudioDistribution -Version (New-Ver 'public-placeholder' $after $null) -Register $null -GuardSince $since) $true 'Public placeholder*'
Assert-Case 'Legacy local build before the audio system (M3.7 rollback)' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $before $null) -Register $null -GuardSince $since) $true 'Built *before the audio system*'
Assert-Case 'Local build after the audio system without audio record' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $null) -Register (New-Reg 'CLEARED' 'CLEARED') -GuardSince $since) $false '*unknown licence*'
Assert-Case 'Audio NOT_CLEARED, no approval' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'NOT_CLEARED' 'CLEARED') -GuardSince $since) $false 'Audio not cleared*'
Assert-Case 'Audio NOT_CLEARED, founder approval with the exact fingerprint' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'NOT_CLEARED' 'CLEARED') -ApprovedFingerprint $fp -GuardSince $since) $false 'Audio not cleared*'
Assert-Case 'Audio file missing from the register, approved' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'CLEARED' $null) -ApprovedFingerprint $fp -GuardSince $since) $false '*1 not in the register*'
Assert-Case 'No register at all' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register $null -ApprovedFingerprint $fp -GuardSince $since) $false '*register not found*'
Assert-Case 'All CLEARED, no approval' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'CLEARED' 'CLEARED') -GuardSince $since) $false '*needs founder approval*'
Assert-Case 'All CLEARED, approval for a different fingerprint' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'CLEARED' 'CLEARED') -ApprovedFingerprint ('0' * 64) -GuardSince $since) $false '*needs founder approval*'
Assert-Case 'All CLEARED, approval for this fingerprint' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register (New-Reg 'CLEARED' 'CLEARED') -ApprovedFingerprint $fp -GuardSince $since) $true 'All 2 audio files CLEARED and approved*'
$tampered = [ordered]@{ present = $true; files = $files; fingerprint = ('f' * 64) }
Assert-Case 'Tampered fingerprint (file list changed after approval)' (Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $tampered) -Register (New-Reg 'CLEARED' 'CLEARED') -ApprovedFingerprint ('f' * 64) -GuardSince $since) $false '*inconsistent*'
Assert-Case 'No version.json' (Test-LtAudioDistribution -Version $null -Register (New-Reg 'CLEARED' 'CLEARED') -GuardSince $since) $false 'No version.json*'

# The guard is read-only: the register object is unchanged after an approved evaluation.
$reg = New-Reg 'NOT_CLEARED' 'CLEARED'; $beforeJson = $reg | ConvertTo-Json -Depth 5
[void](Test-LtAudioDistribution -Version (New-Ver 'local-art' $after $withAudio) -Register $reg -ApprovedFingerprint $fp -GuardSince $since)
if (($reg | ConvertTo-Json -Depth 5) -eq $beforeJson) { $script:passed++; Write-LtOk 'Approval does not change licence status (register unchanged)' } else { $script:failed++; Write-LtErr 'Register changed during evaluation' }

# Real register file: well-formed, only known statuses, unique hashes.
$real = Get-LtAudioLicenseRegister
if ($null -eq $real) { $script:failed++; Write-LtErr 'Tools/AudioLicenseRegister.json missing' }
else {
    $bad = @($real.entries | Where-Object { $_.status -notin @('CLEARED', 'NOT_CLEARED') -or $_.sha256 -notmatch '^[0-9a-f]{64}$' })
    $dupes = @($real.entries | Group-Object sha256 | Where-Object { $_.Count -gt 1 })
    if ($bad.Count -eq 0 -and $dupes.Count -eq 0) { $script:passed++; Write-LtOk ("Register: {0} entries, {1} CLEARED, {2} NOT_CLEARED" -f @($real.entries).Count, @($real.entries | Where-Object status -eq 'CLEARED').Count, @($real.entries | Where-Object status -eq 'NOT_CLEARED').Count) }
    else { $script:failed++; Write-LtErr "Register has $($bad.Count) invalid and $($dupes.Count) duplicate entries" }
}

# Build-time manifest (what Build-Web.ps1 records): audio files only (no .meta), all known to the register;
# a Public build records no audio.
$man = Get-LtAudioManifest -Variant Local
$nonAudio = @($man.files | Where-Object { $_.path -notmatch '\.(wav|ogg|mp3|aif|aiff|flac)$' })
$known = @{}; if ($real) { foreach ($e in @($real.entries)) { $known[[string]$e.sha256] = $true } }
$unknown = @($man.files | Where-Object { -not $known[[string]$_.sha256] })
if ($man.present -and $nonAudio.Count -eq 0 -and $unknown.Count -eq 0) { $script:passed++; Write-LtOk ("Local manifest: {0} audio files, all in the register, fingerprint {1}" -f @($man.files).Count, $man.fingerprint) }
else { $script:failed++; Write-LtErr ("Local manifest: {0} files, {1} non-audio, {2} not in the register" -f @($man.files).Count, $nonAudio.Count, $unknown.Count) }
$pub = Get-LtAudioManifest -Variant Public
if (-not $pub.present -and @($pub.files).Count -eq 0) { $script:passed++; Write-LtOk 'Public manifest: no audio' } else { $script:failed++; Write-LtErr 'Public manifest reports audio' }

foreach ($b in @($BuildPath)) {
    if (-not $b) { continue }
    Write-LtStep "Real build: $b (no approval given)"
    $L = (Test-LtWebBuild -BuildPath $b).Layout
    $res = Test-LtAudioDistribution -Version $L.Version -Register $real
    Write-LtInfo ("{0}: {1}" -f $(if ($res.Allowed) { 'ALLOWED' } else { 'REFUSED' }), $res.Reason)
    foreach ($n in @($res.NotCleared | Select-Object -First 5)) { Write-LtInfo "  NOT CLEARED: $n" }
}

Write-Host ''
if ($script:failed -eq 0) { Write-LtOk "Audio guard tests: $($script:passed) passed, 0 failed"; exit 0 }
Write-LtErr "Audio guard tests: $($script:passed) passed, $($script:failed) failed"; exit 1
