param(
    [string]$OutputDir = "",
    [string]$UnityPath = "",
    [switch]$SkipTests,
    [switch]$IncludePlayModeTests
)

$ErrorActionPreference = "Stop"

$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
$RepoParent = (Resolve-Path (Join-Path $ProjectRoot "..")).Path

if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $RepoParent "BuildOutput\MULTI-DIMENSIONS_STICKMAN_Win64"
}
$ResolvedOutputDir = [System.IO.Path]::GetFullPath($OutputDir)

# Clean-Room safety check: never allow output inside the Unity workspace
$NormalizedRoot = $ProjectRoot.TrimEnd('\', '/') + [System.IO.Path]::DirectorySeparatorChar
if ($ResolvedOutputDir.StartsWith($NormalizedRoot, [System.StringComparison]::OrdinalIgnoreCase) -or
    $ResolvedOutputDir.Equals($ProjectRoot.TrimEnd('\', '/'), [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Clean-Room violation: OutputDir '$ResolvedOutputDir' must be OUTSIDE '$ProjectRoot' (e.g., ../BuildOutput/...)."
}

# Locate Unity 6000.5.4f1 binary
function Resolve-UnityExe([string]$Explicit) {
    if (-not [string]::IsNullOrWhiteSpace($Explicit) -and (Test-Path $Explicit)) {
        return $Explicit
    }
    $candidates = @(
        (Join-Path $env:LOCALAPPDATA "Unity\bin\unity.exe"),
        "C:\Program Files\Unity\Hub\Editor\6000.5.4f1\Editor\Unity.exe",
        "C:\Program Files\Unity\Editor\Unity.exe"
    )
    foreach ($c in $candidates) {
        if ($c -and (Test-Path $c)) { return $c }
    }
    $hubRoot = "C:\Program Files\Unity\Hub\Editor"
    if (Test-Path $hubRoot) {
        $found = Get-ChildItem $hubRoot -Directory | ForEach-Object {
            Join-Path $_.FullName "Editor\Unity.exe"
        } | Where-Object { Test-Path $_ } | Select-Object -First 1
        if ($found) { return $found }
    }
    throw "Cannot locate Unity Editor / Unity CLI. Pass -UnityPath explicitly."
}

$UnityExe = Resolve-UnityExe $UnityPath
$IsUnityWrapperCli = ($UnityExe -like "*\Unity\bin\unity.exe")

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  MULTI-DIMENSIONS STICKMAN - CLEAN-ROOM BUILD PIPELINE" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "Project   : $ProjectRoot"
Write-Host "Unity CLI : $UnityExe"
Write-Host "OutputDir : $ResolvedOutputDir"

if (-not $SkipTests) {
    $EditXml = Join-Path $env:TEMP "stickman_cleanroom_editmode.xml"
    Write-Host "`n[1/3] Running EditMode & CoreUnit verification..." -ForegroundColor Yellow
    if ($IsUnityWrapperCli) {
        & $UnityExe test $ProjectRoot --mode EditMode -o $EditXml -- -nographics
    } else {
        & $UnityExe -batchmode -projectPath $ProjectRoot -runTests -testPlatform EditMode -testResults $EditXml -nographics
    }
    if ($LASTEXITCODE -ne 0) {
        throw "EditMode test gate failed (exit=$LASTEXITCODE). See $EditXml"
    }
    Write-Host "EditMode test gate PASSED." -ForegroundColor Green

    if ($IncludePlayModeTests) {
        $PlayXml = Join-Path $env:TEMP "stickman_cleanroom_playmode.xml"
        Write-Host "`n[1b/3] Running PlayMode verification..." -ForegroundColor Yellow
        if ($IsUnityWrapperCli) {
            & $UnityExe test $ProjectRoot --mode PlayMode -o $PlayXml -- -nographics
        } else {
            & $UnityExe -batchmode -projectPath $ProjectRoot -runTests -testPlatform PlayMode -testResults $PlayXml -nographics
        }
        if ($LASTEXITCODE -ne 0) {
            throw "PlayMode test gate failed (exit=$LASTEXITCODE). See $PlayXml"
        }
        Write-Host "PlayMode test gate PASSED." -ForegroundColor Green
    }
} else {
    Write-Host "`n[1/3] Test gate skipped (-SkipTests specified)." -ForegroundColor DarkYellow
}

Write-Host "`n[2/3] Preparing clean external output folder..." -ForegroundColor Yellow
if (Test-Path $ResolvedOutputDir) {
    Remove-Item $ResolvedOutputDir -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $ResolvedOutputDir | Out-Null

$ExePath = Join-Path $ResolvedOutputDir "MULTI-DIMENSIONS STICKMAN.exe"
$BuildLog = Join-Path $env:TEMP "stickman_cleanroom_build.log"

Write-Host "`n[3/3] Building StandaloneWindows64 via CleanRoomBuildTool..." -ForegroundColor Yellow

# Resolve the underlying Unity Editor executable when wrapper CLI was picked
$EditorExe = $UnityExe
if ($IsUnityWrapperCli) {
    $hubEditor = "C:\Program Files\Unity\Hub\Editor\6000.5.4f1\Editor\Unity.exe"
    if (Test-Path $hubEditor) {
        $EditorExe = $hubEditor
    }
}

$BuildExitCode = 1
if ($EditorExe -eq $UnityExe -and $IsUnityWrapperCli) {
    & $UnityExe run $ProjectRoot -- -batchmode -quit -nographics -logFile $BuildLog -executeMethod StickmanBeatEmUp.EditorTools.CleanRoomBuildTool.BuildWindows64 -buildOutput $ExePath
    $BuildExitCode = $LASTEXITCODE
} else {
    $UnityArgs = @(
        "-batchmode",
        "-quit",
        "-nographics",
        "-projectPath", "`"$ProjectRoot`"",
        "-logFile", "`"$BuildLog`"",
        "-executeMethod", "StickmanBeatEmUp.EditorTools.CleanRoomBuildTool.BuildWindows64",
        "-buildOutput", "`"$ExePath`""
    )
    $Proc = Start-Process -FilePath $EditorExe -ArgumentList $UnityArgs -Wait -PassThru -NoNewWindow
    $BuildExitCode = $Proc.ExitCode
}

if ($BuildExitCode -ne 0 -or -not (Test-Path $ExePath)) {
    Write-Host "Build log tail ($BuildLog):" -ForegroundColor Red
    if (Test-Path $BuildLog) { Get-Content $BuildLog -Tail 40 }
    throw "Clean-Room build FAILED (exit=$BuildExitCode)."
}

$ExeItem = Get-Item $ExePath
$DataDir = Join-Path $ResolvedOutputDir "MULTI-DIMENSIONS STICKMAN_Data"
if (-not (Test-Path $DataDir)) {
    throw "Missing Unity data folder: $DataDir"
}

Write-Host "`nCLEAN-ROOM BUILD SUCCEEDED!" -ForegroundColor Green
Write-Host ("  Executable : {0} ({1:N2} MB)" -f $ExeItem.FullName, ($ExeItem.Length / 1MB))
Write-Host ("  Data Dir   : {0}" -f $DataDir)
Write-Host ("  Build Log  : {0}" -f $BuildLog)
Write-Host "  Repo Check : No Releases/ folder created inside '$ProjectRoot'."
