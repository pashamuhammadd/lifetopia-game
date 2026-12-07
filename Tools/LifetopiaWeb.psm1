# Shared helpers for Lifetopia World Web build, verification and Cloudflare Pages deployment.
# Windows PowerShell 5.1 compatible. ASCII only.

Set-StrictMode -Version 2.0

function Get-LtProjectRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
}

function Get-LtConfig {
    $cfg = Import-PowerShellDataFile -Path (Join-Path $PSScriptRoot 'WebDeploy.config.psd1')
    if ($env:LIFETOPIA_UNITY_PATH) { $cfg.UnityPath = $env:LIFETOPIA_UNITY_PATH }
    return $cfg
}

function Resolve-LtPath([string]$Path) {
    if ([System.IO.Path]::IsPathRooted($Path)) { return [System.IO.Path]::GetFullPath($Path) }
    return [System.IO.Path]::GetFullPath((Join-Path (Get-LtProjectRoot) $Path))
}

function Write-LtStep([string]$Text) { Write-Host ''; Write-Host "==> $Text" -ForegroundColor Cyan }
function Write-LtOk([string]$Text)   { Write-Host "  [OK]   $Text" -ForegroundColor Green }
function Write-LtWarn([string]$Text) { Write-Host "  [WARN] $Text" -ForegroundColor Yellow }
function Write-LtErr([string]$Text)  { Write-Host "  [FAIL] $Text" -ForegroundColor Red }
function Write-LtInfo([string]$Text) { Write-Host "         $Text" }

# Runs a native command without PowerShell 5.1 turning stderr lines into terminating errors.
function Invoke-LtNative {
    param([string]$FilePath, [string[]]$Arguments)
    $ErrorActionPreference = 'Continue'
    $output = & $FilePath @Arguments 2>&1 | ForEach-Object { "$_" }
    return [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = @($output) }
}

function Get-LtGitInfo {
    $root = Get-LtProjectRoot
    $sha = (Invoke-LtNative 'git' @('-C', $root, 'rev-parse', '--short', 'HEAD')).Output | Select-Object -First 1
    $status = (Invoke-LtNative 'git' @('-C', $root, 'status', '--porcelain')).Output
    return [pscustomobject]@{ Commit = "$sha".Trim(); Dirty = (@($status | Where-Object { $_ }).Count -gt 0) }
}

# ---------------------------------------------------------------- Build traceability (M3.8-D)

function Get-LtSha256([string]$Text) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try { return (($sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes($Text)) | ForEach-Object { $_.ToString('x2') }) -join '') }
    finally { $sha.Dispose() }
}

function Get-LtFileSha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

<#
  Snapshot of what a build is made from. Separates three things that the old Dirty flag mixed up:
  - Source: tracked build inputs (SourcePaths in the config) compared with the HEAD commit.
    SourceDirty is true when any of them differs from the commit (modified, deleted or new untracked),
    except the files declared in LocalOverrideFiles.
  - LocalOverrides: tracked files that intentionally differ locally (e.g. the local Web build profile
    that lists GameplayPrototype). Recorded with their SHA-256 so the exact configuration is traceable.
  - LocalContent: files that are never in Git (Git-ignored files under Assets: original artwork,
    local scenes and data). Recorded as one fingerprint over path + SHA-256 of every file.
  Nothing here is uploaded except the summary written into version.json.
#>
function Get-LtSourceState {
    param([switch]$IncludeLocalContent)
    $cfg = Get-LtConfig
    $root = Get-LtProjectRoot
    $full = ((Invoke-LtNative 'git' @('-C', $root, 'rev-parse', 'HEAD')).Output | Select-Object -First 1)
    $full = "$full".Trim()
    $branch = "$((Invoke-LtNative 'git' @('-C', $root, 'rev-parse', '--abbrev-ref', 'HEAD')).Output | Select-Object -First 1)".Trim()
    $paths = @($cfg.SourcePaths)
    $overrides = @($cfg.LocalOverrideFiles)
    $status = (Invoke-LtNative 'git' (@('-C', $root, '-c', 'core.quotepath=off', 'status', '--porcelain', '--untracked-files=all', '--') + $paths)).Output
    $dirty = New-Object System.Collections.ArrayList
    $overrideState = New-Object System.Collections.ArrayList
    foreach ($line in @($status | Where-Object { $_ -and $_.Length -gt 3 })) {
        $code = $line.Substring(0, 2)
        $p = $line.Substring(3).Trim('"')
        if ($p -match ' -> ') { $p = ($p -split ' -> ')[-1] }
        if ($overrides -contains $p) { continue }
        [void]$dirty.Add([pscustomobject]@{ Path = $p; Status = $code.Trim() })
    }
    foreach ($o in $overrides) {
        $abs = Join-Path $root $o
        $differs = (@($status | Where-Object { $_ -and $_.Length -gt 3 -and $_.Substring(3).Trim('"') -eq $o }).Count -gt 0)
        $hash = if (Test-Path -LiteralPath $abs) { Get-LtFileSha256 $abs } else { 'missing' }
        [void]$overrideState.Add([ordered]@{ path = $o; differsFromCommit = $differs; sha256 = $hash })
    }
    # Fingerprint of the uncommitted source changes (current content of every dirty path).
    $dirtyFp = $null
    if ($dirty.Count -gt 0) {
        $sb = New-Object System.Text.StringBuilder
        foreach ($d in ($dirty | Sort-Object Path)) {
            $abs = Join-Path $root $d.Path
            $h = if (Test-Path -LiteralPath $abs -PathType Leaf) { Get-LtFileSha256 $abs } else { 'deleted' }
            [void]$sb.Append("$($d.Path):$h`n")
        }
        $dirtyFp = Get-LtSha256 $sb.ToString()
    }
    $local = $null
    if ($IncludeLocalContent) {
        $ignored = (Invoke-LtNative 'git' @('-C', $root, '-c', 'core.quotepath=off', 'ls-files', '--others', '--ignored', '--exclude-standard', '--', 'Assets')).Output |
            Where-Object { $_ } | Sort-Object
        $sb = New-Object System.Text.StringBuilder
        $n = 0
        foreach ($f in @($ignored)) {
            $abs = Join-Path $root $f
            if (Test-Path -LiteralPath $abs -PathType Leaf) { [void]$sb.Append("${f}:$(Get-LtFileSha256 $abs)`n"); $n++ }
        }
        $local = [ordered]@{ files = $n; fingerprint = (Get-LtSha256 $sb.ToString()) }
    }
    return [pscustomobject]@{
        CommitFull = $full
        Commit = if ($full.Length -ge 7) { $full.Substring(0, 7) } else { $full }
        Branch = $branch
        SourceDirty = ($dirty.Count -gt 0)
        DirtyFiles = @($dirty)
        DirtyFingerprint = $dirtyFp
        LocalOverrides = @($overrideState)
        LocalContent = $local
    }
}

# Reads the build configuration the Unity build actually uses from the Web build profile asset.
function Get-LtProfileBuildConfig([string]$ProfilePath) {
    $text = Get-Content -Raw -LiteralPath (Resolve-LtPath $ProfilePath)
    $dev = [regex]::Match($text, 'm_Development:\s*(\d)').Groups[1].Value
    $codeOpt = [regex]::Match($text, 'm_CodeOptimization:\s*(\d)').Groups[1].Value
    $il2cpp = [regex]::Match($text, "il2cppCodeGeneration:'\s*\r?\n\s*- line: '\|\s+WebGL:\s*(\d)").Groups[1].Value
    $strip = [regex]::Match($text, "managedStrippingLevel:'\s*\r?\n\s*- line: '\|\s+WebGL:\s*(\d)").Groups[1].Value
    $codeOptNames = @{ '0' = 'RuntimeSpeed'; '1' = 'RuntimeSpeedLTO'; '2' = 'DiskSize'; '3' = 'DiskSizeLTO'; '4' = 'BuildTimes' }
    $stripNames = @{ '0' = 'Disabled'; '1' = 'Low'; '2' = 'Medium'; '3' = 'High'; '4' = 'Minimal' }
    return [ordered]@{
        configuration = if ($dev -eq '1') { 'Development' } elseif ($dev -eq '0') { 'Release' } else { 'Unknown' }
        codeOptimization = if ($codeOptNames.ContainsKey($codeOpt)) { $codeOptNames[$codeOpt] } else { 'Unknown' }
        il2cppCodeGeneration = if ($il2cpp -eq '1') { 'OptimizeSize' } elseif ($il2cpp -eq '0') { 'OptimizeSpeed' } else { 'Default (OptimizeSpeed)' }
        managedStripping = if ($stripNames.ContainsKey($strip)) { $stripNames[$strip] } else { 'Default (Minimal)' }
    }
}

function Get-LtFreeMemoryGB {
    $os = Get-CimInstance Win32_OperatingSystem
    return [math]::Round($os.FreePhysicalMemory / 1MB, 2)
}

# True when a Unity Editor (interactive or batch) currently has this project open.
function Test-LtUnityProjectOpen {
    $root = Get-LtProjectRoot
    $lock = Join-Path $root 'Temp\UnityLockfile'
    if (Test-Path $lock) {
        try {
            $fs = [System.IO.File]::Open($lock, 'Open', 'ReadWrite', 'None')
            $fs.Close()
        } catch {
            return $true
        }
    }
    $needle = $root.TrimEnd('\').Replace('\', '/').ToLowerInvariant()
    $procs = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue
    foreach ($p in @($procs)) {
        if (-not $p.CommandLine) { continue }
        $cmd = $p.CommandLine.Replace('\', '/').ToLowerInvariant()
        if ($cmd.Contains('-projectpath') -and $cmd.Contains($needle)) { return $true }
    }
    return $false
}

function Get-LtProfileFirstScene([string]$ProfilePath) {
    $text = Get-Content -Raw -Path (Resolve-LtPath $ProfilePath)
    $m = [regex]::Match($text, 'm_Scenes:\s*\r?\n\s*-\s*m_enabled:\s*1\s*\r?\n\s*m_path:\s*(\S+)')
    if ($m.Success) { return $m.Groups[1].Value }
    return $null
}

function ConvertTo-LtBuildName([string]$Milestone) {
    $m = [regex]::Match($Milestone, '^M(\d+)\.(\d+)$')
    $base = if ($m.Success) { 'M{0}-{1:00}' -f [int]$m.Groups[1].Value, [int]$m.Groups[2].Value } else { ($Milestone -replace '[^A-Za-z0-9-]', '-') }
    return '{0}-{1}' -f $base, (Get-Date -Format 'yyyyMMdd-HHmm')
}

# ---------------------------------------------------------------- build verification

$script:LtAllowedRoot = @('index.html', 'version.json', 'favicon.svg', 'favicon.ico', 'favicon-32.png', 'favicon-192.png', 'apple-touch-icon.png', '404.html', '_headers', 'robots.txt')
$script:LtForbiddenExt = @('.log', '.pdb', '.bak', '.meta', '.cs', '.unity', '.prefab', '.asset', '.mat', '.psd', '.kra', '.blend',
                           '.zip', '.7z', '.rar', '.env', '.pem', '.key', '.pfx', '.p12', '.map', '.ps1', '.psm1', '.psd1', '.md')
$script:LtSecretPatterns = @(
    @{ Name = 'GitHub token';           Regex = '(ghp|gho|ghu|ghs|ghr)_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}' },
    @{ Name = 'Cloudflare token var';   Regex = 'CLOUDFLARE_API_(TOKEN|KEY)\s*[=:]\s*\S{8,}' },
    @{ Name = 'Private key block';      Regex = '-----BEGIN [A-Z ]*PRIVATE KEY-----' },
    @{ Name = 'AWS access key';         Regex = 'AKIA[0-9A-Z]{16}' },
    @{ Name = 'Slack token';            Regex = 'xox[baprs]-[A-Za-z0-9-]{10,}' },
    @{ Name = 'OpenAI/Anthropic key';   Regex = 'sk-(ant-)?[A-Za-z0-9_-]{32,}' },
    @{ Name = 'JWT';                    Regex = 'eyJ[A-Za-z0-9_-]{10,}\.eyJ[A-Za-z0-9_-]{10,}\.[A-Za-z0-9_-]{10,}' },
    @{ Name = 'Supabase service role';  Regex = 'service_role[''"]?\s*[:=]\s*[''"]eyJ' }
)

function Find-LtSecrets {
    param([string[]]$Files, [string]$BasePath)
    $hits = @()
    foreach ($f in $Files) {
        $info = Get-Item -LiteralPath $f -ErrorAction SilentlyContinue
        if ($null -eq $info -or $info.Length -gt 5MB) { continue }
        $text = $null
        try { $text = [System.IO.File]::ReadAllText($f) } catch { continue }
        if ($text.IndexOf([char]0) -ge 0) { continue }   # binary
        foreach ($p in $script:LtSecretPatterns) {
            if ([regex]::IsMatch($text, $p.Regex)) {
                $rel = if ($BasePath) { $f.Substring($BasePath.Length).TrimStart('\', '/') } else { $f }
                $hits += "$($p.Name) pattern in $rel"
            }
        }
    }
    return $hits
}

function Get-LtBuildLayout {
    param([string]$BuildPath)
    $root = Resolve-LtPath $BuildPath
    $layout = [ordered]@{
        Root = $root; Name = $null; Compression = $null; Loader = $null; Framework = $null; Wasm = $null; Data = $null
        Files = @(); Errors = @(); Warnings = @(); Version = $null; TotalBytes = 0
    }
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { $layout.Errors += "Build folder not found: $BuildPath"; return [pscustomobject]$layout }

    $files = @(Get-ChildItem -LiteralPath $root -Recurse -File -Force)
    foreach ($f in $files) {
        $rel = $f.FullName.Substring($root.Length).TrimStart('\').Replace('\', '/')
        $layout.Files += [pscustomobject]@{ Rel = $rel; Full = $f.FullName; Bytes = $f.Length }
        $layout.TotalBytes += $f.Length
    }

    $buildFiles = @($layout.Files | Where-Object { $_.Rel -like 'Build/*' })
    $loader = @($buildFiles | Where-Object { $_.Rel -match '^Build/[^/]+\.loader\.js$' })
    if ($loader.Count -ne 1) { $layout.Errors += "Expected exactly 1 Build/*.loader.js, found $($loader.Count)" }
    else {
        $layout.Loader = $loader[0]
        $layout.Name = [regex]::Match($loader[0].Rel, '^Build/(.+)\.loader\.js$').Groups[1].Value
    }
    if ($layout.Name) {
        $n = [regex]::Escape($layout.Name)
        foreach ($part in @(@{ Key = 'Framework'; Pat = "^Build/$n\.framework\.js(\.br|\.gz|\.unityweb)?$" },
                            @{ Key = 'Wasm';      Pat = "^Build/$n\.wasm(\.br|\.gz|\.unityweb)?$" },
                            @{ Key = 'Data';      Pat = "^Build/$n\.data(\.br|\.gz|\.unityweb)?$" })) {
            $hit = @($buildFiles | Where-Object { $_.Rel -match $part.Pat })
            if ($hit.Count -ne 1) { $layout.Errors += "Missing or duplicate Build/$($layout.Name).$($part.Key.ToLower()) file (found $($hit.Count))" }
            else { $layout[$part.Key] = $hit[0] }
        }
        if ($layout.Framework -and $layout.Wasm -and $layout.Data) {
            $exts = @($layout.Framework, $layout.Wasm, $layout.Data) | ForEach-Object { [regex]::Match($_.Rel, '\.(br|gz|unityweb)$').Groups[1].Value }
            $unique = @($exts | Select-Object -Unique)
            if ($unique.Count -ne 1) { $layout.Errors += "Mixed compression formats: $($exts -join ', ')" }
            elseif ($unique[0] -eq 'unityweb') { $layout.Errors += 'Decompression-fallback (.unityweb) builds are not supported by this pipeline; use Brotli or Gzip without fallback.' }
            else { $layout.Compression = if ($unique[0]) { $unique[0] } else { 'none' } }
        }
    }
    return [pscustomobject]$layout
}

function Test-LtWebBuild {
    <#
      Validates a Unity Web build folder for Cloudflare Pages. Returns an object with Ok, Errors, Warnings, Layout.
      -Staged: the folder is an upload staging folder (must already contain _headers and 404.html).
    #>
    param([string]$BuildPath, [switch]$Staged)
    $cfg = Get-LtConfig
    $L = Get-LtBuildLayout -BuildPath $BuildPath
    $errors = New-Object System.Collections.ArrayList
    $warnings = New-Object System.Collections.ArrayList
    foreach ($e in $L.Errors) { [void]$errors.Add($e) }
    if (-not (Test-Path -LiteralPath $L.Root)) { return [pscustomobject]@{ Ok = $false; Errors = @($errors); Warnings = @(); Layout = $L } }

    # index.html
    $indexPath = Join-Path $L.Root 'index.html'
    if (-not (Test-Path -LiteralPath $indexPath)) { [void]$errors.Add('index.html is missing') }
    elseif ($L.Name) {
        $html = Get-Content -Raw -LiteralPath $indexPath
        foreach ($f in @($L.Loader, $L.Framework, $L.Wasm, $L.Data)) {
            if ($f -and $html.IndexOf([System.IO.Path]::GetFileName($f.Rel)) -lt 0) { [void]$errors.Add("index.html does not reference $($f.Rel)") }
        }
        if ($html -notmatch 'content="LifetopiaResponsive"') {
            if ($html -match 'Please rotate your device') { [void]$warnings.Add('Built with an older LifetopiaResponsive template (no version info / favicon). Rebuild to get them.') }
            else { [void]$errors.Add('index.html was not generated from the LifetopiaResponsive template (wrong build profile?)') }
        }
        $title = [regex]::Match($html, '<title>([^<]*)</title>').Groups[1].Value
        if ($title -ne 'Lifetopia World') { [void]$warnings.Add("Browser title is '$title' (expected 'Lifetopia World')") }
    }

    # Allowed files only, Cloudflare limits
    foreach ($f in $L.Files) {
        $ext = [System.IO.Path]::GetExtension($f.Rel).ToLowerInvariant()
        $allowed = ($script:LtAllowedRoot -contains $f.Rel) -or
                   ($L.Name -and ($f.Rel -like "Build/$($L.Name).*") -and (@($L.Loader, $L.Framework, $L.Wasm, $L.Data) | Where-Object { $_ -and $_.Rel -eq $f.Rel })) -or
                   ($f.Rel -like 'TemplateData/*') -or ($f.Rel -like 'StreamingAssets/*')
        if ($f.Rel -like '*.symbols.json*') { $allowed = $false }
        if ($script:LtForbiddenExt -contains $ext) { [void]$errors.Add("Forbidden file type in build: $($f.Rel)") }
        elseif (-not $allowed) { [void]$errors.Add("Unexpected file in build (not a Web runtime file): $($f.Rel)") }
        if ($f.Bytes -gt $cfg.MaxFileBytes) { [void]$errors.Add(('{0} is {1:N1} MiB; Cloudflare Pages limit is {2:N0} MiB per file' -f $f.Rel, ($f.Bytes / 1MB), ($cfg.MaxFileBytes / 1MB))) }
        if ($f.Bytes -eq 0 -and $f.Rel -like 'Build/*') { [void]$errors.Add("Empty build file: $($f.Rel)") }
    }
    if ($L.Files.Count -gt $cfg.MaxFileCount) { [void]$errors.Add("Too many files: $($L.Files.Count) (limit $($cfg.MaxFileCount))") }
    if (@($L.Files | Where-Object { $_.Rel -like 'StreamingAssets/*' }).Count -gt 0) { [void]$warnings.Add('StreamingAssets present: review its contents before publishing.') }

    # version.json
    $verPath = Join-Path $L.Root 'version.json'
    if (Test-Path -LiteralPath $verPath) {
        try {
            $v = Get-Content -Raw -LiteralPath $verPath | ConvertFrom-Json
            foreach ($k in @('product', 'channel', 'version', 'milestone', 'buildDate', 'contentMode')) {
                if (-not ($v.PSObject.Properties.Name -contains $k)) { [void]$errors.Add("version.json is missing '$k'") }
            }
            $L.Version = $v
            if ($v.PSObject.Properties.Name -contains 'audio' -and $v.audio.present) {
                $calc = Get-LtAudioFingerprint @($v.audio.files)
                if ($calc -ne [string]$v.audio.fingerprint) { [void]$errors.Add('version.json audio fingerprint does not match its file list') }
            }
        } catch { [void]$errors.Add('version.json is not valid JSON') }
    } else { [void]$warnings.Add('version.json missing (legacy build): content mode unknown, no version on loading screen.') }

    if ($Staged) {
        if (-not (Test-Path -LiteralPath (Join-Path $L.Root '_headers'))) { [void]$errors.Add('Staged folder has no _headers') }
        if (-not (Test-Path -LiteralPath (Join-Path $L.Root '404.html'))) { [void]$errors.Add('Staged folder has no 404.html') }
    }

    # Secret scan of readable text files (compressed .br/.gz files are skipped)
    $textFiles = @($L.Files | Where-Object { $_.Rel -match '\.(html|js|json|svg|css|txt)$' -or $_.Rel -eq '_headers' } | ForEach-Object { $_.Full })
    foreach ($hit in (Find-LtSecrets -Files $textFiles -BasePath $L.Root)) { [void]$errors.Add("Possible secret: $hit") }

    return [pscustomobject]@{ Ok = ($errors.Count -eq 0); Errors = @($errors); Warnings = @($warnings); Layout = $L }
}

function Write-LtVerifyResult($Result) {
    $L = $Result.Layout
    if ($L.Name) {
        Write-LtInfo ('Build name: {0} | compression: {1} | files: {2} | total {3:N2} MiB' -f $L.Name, $L.Compression, $L.Files.Count, ($L.TotalBytes / 1MB))
        foreach ($f in @($L.Loader, $L.Framework, $L.Wasm, $L.Data)) { if ($f) { Write-LtInfo ('  {0,-40} {1,12:N0} bytes' -f $f.Rel, $f.Bytes) } }
    }
    if ($L.Version) {
        Write-LtInfo ("version.json: v{0} {1} {2} content={3} channel={4} commit={5} dirty={6}" -f $L.Version.version, $L.Version.milestone, $L.Version.buildDate, $L.Version.contentMode, $L.Version.channel, $L.Version.commit, $L.Version.dirty)
        if ($L.Version.PSObject.Properties.Name -contains 'audio') {
            if ($L.Version.audio.present) { Write-LtInfo ("audio: {0} file(s), fingerprint {1}" -f @($L.Version.audio.files).Count, $L.Version.audio.fingerprint) }
            else { Write-LtInfo 'audio: none' }
        } else { Write-LtInfo 'audio: not recorded (built before the audio guard)' }
        if ($L.Version.PSObject.Properties.Name -contains 'source' -and $L.Version.source.dirty) {
            Write-LtWarn ("Build was made from uncommitted source ({0} file(s)); not a release from a verified commit." -f @($L.Version.source.dirtyFiles).Count)
        }
    }
    foreach ($w in $Result.Warnings) { Write-LtWarn $w }
    foreach ($e in $Result.Errors) { Write-LtErr $e }
    if ($Result.Ok) { Write-LtOk 'Build verification passed' } else { Write-LtErr "Build verification FAILED ($($Result.Errors.Count) error(s))" }
}

# ---------------------------------------------------------------- Audio distribution guard (M3.8-C)

<#
  Audio that a Local build contains: every WAV under AudioSourceRoot (the local cue set uses exactly these).
  Public builds contain no audio. Fingerprint = SHA-256 over sorted "sha256  path" lines, so it changes when
  any file is added, removed, renamed or re-rendered.
#>
function Get-LtAudioFingerprint($Files) {
    $lines = @($Files | Sort-Object { $_.path } | ForEach-Object { "$($_.sha256)  $($_.path)" })
    if ($lines.Count -eq 0) { return '' }
    return Get-LtSha256 (($lines -join "`n") + "`n")
}

function Get-LtAudioManifest([string]$Variant) {
    $cfg = Get-LtConfig
    if ($Variant -ne 'Local') { return [ordered]@{ present = $false; files = @(); fingerprint = '' } }
    $root = Get-LtProjectRoot
    $dir = Join-Path $root $cfg.AudioSourceRoot
    $files = @()
    if (Test-Path -LiteralPath $dir) {
        # -Include is ignored with -LiteralPath on Windows PowerShell 5.1: filter by extension instead.
        $audioExt = @('.wav', '.ogg', '.mp3', '.aif', '.aiff', '.flac')
        $files = @(Get-ChildItem -LiteralPath $dir -Recurse -File | Where-Object { $audioExt -contains $_.Extension.ToLowerInvariant() } |
            ForEach-Object {
                $rel = $_.FullName.Substring($dir.Length).TrimStart('\', '/').Replace('\', '/')
                [ordered]@{ path = $rel; sha256 = (Get-LtFileSha256 $_.FullName) }
            } | Sort-Object { $_.path })
    }
    # Credits required/suggested by the audio licences travel with the build (version.json), no UI change.
    $credits = @()
    $reg = Get-LtAudioLicenseRegister
    if ($files.Count -gt 0 -and $null -ne $reg -and ($reg.PSObject.Properties.Name -contains 'credits')) { $credits = @($reg.credits) }
    return [ordered]@{ present = ($files.Count -gt 0); files = @($files); fingerprint = (Get-LtAudioFingerprint $files); credits = $credits }
}

function Get-LtAudioLicenseRegister([string]$Path) {
    $cfg = Get-LtConfig
    if (-not $Path) { $Path = Resolve-LtPath $cfg.AudioLicenseRegister }
    if (-not (Test-Path -LiteralPath $Path)) { return $null }
    return (Get-Content -Raw -LiteralPath $Path | ConvertFrom-Json)
}

<#
  Decides whether a build may be uploaded (Preview and Production alike). Read-only: it never changes the
  register, so a founder approval cannot turn NOT_CLEARED into CLEARED.
  Rules:
  - version.json has an 'audio' section:
      present=false -> allowed (no audio).
      present=true  -> the recorded fingerprint must match the file list; every file's SHA-256 must be in the
                       register with status CLEARED; and -AudioApproved must equal the build's fingerprint.
  - no 'audio' section (built before the guard existed):
      public-placeholder content -> allowed (Public builds never contain audio).
      buildDate before AudioGuardSince -> allowed (made before the audio system).
      otherwise -> refused: audio of unknown licence; rebuild with the current Build-Web.ps1.
#>
function Test-LtAudioDistribution {
    param($Version, $Register, [string]$ApprovedFingerprint, [string]$GuardSince)
    $cfg = Get-LtConfig
    if (-not $GuardSince) { $GuardSince = $cfg.AudioGuardSince }
    $r = [ordered]@{ Allowed = $false; Reason = ''; Fingerprint = ''; FileCount = 0; NotCleared = @(); Unknown = @() }
    if ($null -eq $Version) { $r.Reason = 'No version.json: audio content unknown.'; return [pscustomobject]$r }
    if (-not ($Version.PSObject.Properties.Name -contains 'audio')) {
        if ($Version.contentMode -eq 'public-placeholder') { $r.Allowed = $true; $r.Reason = 'Public placeholder build (no audio).'; return [pscustomobject]$r }
        $built = [datetime]::MinValue; $since = [datetime]::Parse($GuardSince, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal)
        $ok = [datetime]::TryParse([string]$Version.buildDate, [Globalization.CultureInfo]::InvariantCulture, [Globalization.DateTimeStyles]::AdjustToUniversal, [ref]$built)
        if ($ok -and $built -lt $since) { $r.Allowed = $true; $r.Reason = "Built $($Version.buildDate), before the audio system ($GuardSince): no audio."; return [pscustomobject]$r }
        $r.Reason = "Build has no audio record but was made after $GuardSince (content '$($Version.contentMode)'): it may contain audio of unknown licence. Rebuild with the current Build-Web.ps1."
        return [pscustomobject]$r
    }
    $a = $Version.audio
    if (-not $a.present) { $r.Allowed = $true; $r.Reason = 'Build contains no audio.'; return [pscustomobject]$r }
    $files = @($a.files)
    $r.FileCount = $files.Count
    $r.Fingerprint = [string]$a.fingerprint
    $calc = Get-LtAudioFingerprint $files
    if (-not $r.Fingerprint -or $calc -ne $r.Fingerprint) { $r.Reason = "Audio record is inconsistent (fingerprint $($r.Fingerprint) vs file list $calc)."; return [pscustomobject]$r }
    if ($null -eq $Register) { $r.Reason = 'Audio licence register not found.'; return [pscustomobject]$r }
    $status = @{}
    foreach ($e in @($Register.entries)) { $status[[string]$e.sha256] = [string]$e.status }
    foreach ($f in $files) {
        $s = $status[[string]$f.sha256]
        if (-not $s) { $r.Unknown += $f.path }
        elseif ($s -ne 'CLEARED') { $r.NotCleared += "$($f.path) ($s)" }
    }
    if ($r.NotCleared.Count -gt 0 -or $r.Unknown.Count -gt 0) {
        $r.Reason = "Audio not cleared for distribution: $($r.NotCleared.Count) NOT CLEARED, $($r.Unknown.Count) not in the register. A founder approval does not change licence status."
        return [pscustomobject]$r
    }
    if ($ApprovedFingerprint -ne $r.Fingerprint) {
        $r.Reason = "All $($files.Count) audio files are CLEARED, but distribution of this exact audio set needs founder approval: -AudioApproved $($r.Fingerprint)"
        return [pscustomobject]$r
    }
    $r.Allowed = $true; $r.Reason = "All $($files.Count) audio files CLEARED and approved (fingerprint $($r.Fingerprint))."
    return [pscustomobject]$r
}

# ---------------------------------------------------------------- Cloudflare files

function New-LtHeadersContent {
    param([ValidateSet('br', 'gz', 'none')][string]$Compression)
    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("# Generated by Tools/Deploy-Web.ps1 for a Unity Web build with compression '$Compression'. Do not edit by hand.")
    $lines.Add('/*')
    $lines.Add('  Cache-Control: no-cache, no-transform')
    $lines.Add('  X-Robots-Tag: noindex')
    $lines.Add('  X-Content-Type-Options: nosniff')
    $lines.Add('  Referrer-Policy: strict-origin-when-cross-origin')
    $lines.Add('')
    $types = @(@('wasm', 'application/wasm'), @('framework.js', 'application/javascript'), @('data', 'application/octet-stream'))
    $enc = switch ($Compression) { 'br' { 'br' } 'gz' { 'gzip' } default { $null } }
    foreach ($t in $types) {
        $suffix = if ($Compression -eq 'none') { '' } else { ".$Compression" }
        $lines.Add("/Build/*.$($t[0])$suffix")
        $lines.Add("  Content-Type: $($t[1])")
        if ($enc) { $lines.Add("  Content-Encoding: $enc") }
        $lines.Add('')
    }
    return ($lines -join "`n")
}

function New-LtStagingFolder {
    param($Layout, [string]$StagePath)
    if (Test-Path -LiteralPath $StagePath) { Remove-Item -LiteralPath $StagePath -Recurse -Force }
    New-Item -ItemType Directory -Path $StagePath | Out-Null
    foreach ($f in $Layout.Files) {
        if ($f.Rel -eq '_headers') { continue }   # always regenerated
        $dest = Join-Path $StagePath ($f.Rel.Replace('/', '\'))
        $dir = Split-Path $dest -Parent
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        Copy-Item -LiteralPath $f.Full -Destination $dest
    }
    $headers = New-LtHeadersContent -Compression $Layout.Compression
    [System.IO.File]::WriteAllText((Join-Path $StagePath '_headers'), $headers + "`n", (New-Object System.Text.UTF8Encoding($false)))
    if (-not (Test-Path -LiteralPath (Join-Path $StagePath '404.html'))) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Web\404.html') -Destination (Join-Path $StagePath '404.html')
    }
}

# ---------------------------------------------------------------- remote checks

function Get-LtRemoteHeaders {
    param([string]$Url, [string]$Method = 'HEAD')
    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $req = [System.Net.HttpWebRequest]::Create($Url)
    $req.Method = $Method
    $req.AllowAutoRedirect = $false
    $req.AutomaticDecompression = [System.Net.DecompressionMethods]::None
    $req.Headers.Add('Accept-Encoding', 'br, gzip')
    $req.UserAgent = 'LifetopiaDeployCheck/1.0'
    $req.Timeout = 30000
    $resp = $null
    try { $resp = $req.GetResponse() }
    catch [System.Net.WebException] { $resp = $_.Exception.Response; if ($null -eq $resp) { return [pscustomobject]@{ Status = 0; Headers = @{}; Error = $_.Exception.Message } } }
    $h = @{}
    foreach ($k in $resp.Headers.AllKeys) { $h[$k.ToLowerInvariant()] = $resp.Headers[$k] }
    $status = [int]$resp.StatusCode
    $resp.Close()
    return [pscustomobject]@{ Status = $status; Headers = $h; Error = $null }
}

function Test-LtRemoteDeployment {
    <# Checks a deployed site: index, Brotli/Gzip headers of the runtime files, caching, 404 behaviour. #>
    param([string]$BaseUrl)
    $BaseUrl = $BaseUrl.TrimEnd('/')
    $errors = @(); $warnings = @()
    Write-LtInfo "Checking $BaseUrl"
    $index = Get-LtRemoteHeaders "$BaseUrl/"
    if ($index.Status -ne 200) { return [pscustomobject]@{ Ok = $false; Errors = @("GET / returned $($index.Status) $($index.Error)"); Warnings = @() } }
    Write-LtInfo ('  /  -> {0} {1} cache="{2}"' -f $index.Status, $index.Headers['content-type'], $index.Headers['cache-control'])

    [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
    $html = (New-Object System.Net.WebClient).DownloadString("$BaseUrl/")
    $title = [regex]::Match($html, '<title>([^<]*)</title>').Groups[1].Value
    Write-LtInfo "  title: $title"
    $names = @([regex]::Matches($html, '"/?([^"/]+\.(?:loader\.js|framework\.js(?:\.br|\.gz)?|wasm(?:\.br|\.gz)?|data(?:\.br|\.gz)?))"') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    if ($names.Count -lt 4) { $errors += "Could not find 4 Unity build files in index.html (found $($names.Count))" }
    foreach ($n in $names) {
        $r = Get-LtRemoteHeaders "$BaseUrl/Build/$n"
        $ct = $r.Headers['content-type']; $ce = $r.Headers['content-encoding']
        Write-LtInfo ('  Build/{0,-34} -> {1} type={2} encoding={3} length={4}' -f $n, $r.Status, $ct, $ce, $r.Headers['content-length'])
        if ($r.Status -ne 200) { $errors += "Build/$n returned $($r.Status)"; continue }
        $expectEnc = if ($n -like '*.br') { 'br' } elseif ($n -like '*.gz') { 'gzip' } else { $null }
        if ($expectEnc -and $ce -ne $expectEnc) { $errors += "Build/$n Content-Encoding '$ce' (expected '$expectEnc')" }
        if ($n -match '\.wasm(\.br|\.gz)?$' -and $ct -notlike 'application/wasm*') { $errors += "Build/$n Content-Type '$ct' (expected application/wasm)" }
        if ($n -match '\.js(\.br|\.gz)?$' -and $ct -notlike '*javascript*') { $errors += "Build/$n Content-Type '$ct' (expected JavaScript)" }
        if ($ct -like 'text/html*') { $errors += "Build/$n served as HTML (file missing, SPA fallback)" }
    }
    $probe = Get-LtRemoteHeaders "$BaseUrl/__lifetopia_missing_$(Get-Random).txt"
    if ($probe.Status -eq 404) { Write-LtInfo '  missing path -> 404 (OK)' }
    else { $warnings += "Missing paths return $($probe.Status) instead of 404 (no 404.html in this deployment)" }
    $v = Get-LtRemoteHeaders "$BaseUrl/version.json"
    if ($v.Status -eq 200 -and $v.Headers['content-type'] -like 'application/json*') { Write-LtInfo '  version.json -> 200' }
    else { $warnings += 'version.json not served (legacy build)' }
    return [pscustomobject]@{ Ok = ($errors.Count -eq 0); Errors = $errors; Warnings = $warnings }
}

# ---------------------------------------------------------------- repository scan

function Find-LtRepoSecrets {
    $root = Get-LtProjectRoot
    $list = (Invoke-LtNative 'git' @('-C', $root, 'ls-files', '-co', '--exclude-standard')).Output
    $files = @($list | Where-Object { $_ -and ($_ -notmatch '\.(png|jpg|jpeg|psd|wav|mp3|ogg|ttf|otf|dll|so|a|unitypackage)$') } |
               ForEach-Object { Join-Path $root $_ } | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf })
    return [pscustomobject]@{ Count = $files.Count; Hits = @(Find-LtSecrets -Files $files -BasePath $root) }
}

Export-ModuleMember -Function *-Lt*
