<#
.SYNOPSIS
    Watches the GitHub remote and fast-forwards this clone whenever new commits are pushed
    (for example from the laptop).

.DESCRIPTION
    Every -IntervalSeconds it runs `git fetch`. If the upstream branch has new commits and
    the local branch can be fast-forwarded, it pulls them. It never merges or overwrites:
      - skips the pull if there are uncommitted changes in the working tree
      - skips the pull if local and remote have diverged (local commits not yet pushed)
    In both cases it logs a warning and keeps watching.

.EXAMPLE
    .\tools\auto-pull.ps1                     # watch, check every 15 min
    .\tools\auto-pull.ps1 -IntervalSeconds 10
    .\tools\auto-pull.ps1 -Once               # single check, then exit
#>
param(
    [int]$IntervalSeconds = 900,
    [switch]$Once
)

# Repo root = parent of this script's folder
$repo = Split-Path -Parent $PSScriptRoot
Set-Location $repo

function Write-Log([string]$msg, [string]$color = "Gray") {
    Write-Host ("[{0}] {1}" -f (Get-Date -Format "HH:mm:ss"), $msg) -ForegroundColor $color
}

function Invoke-Check {
    git fetch --quiet 2>$null
    if ($LASTEXITCODE -ne 0) { Write-Log "fetch failed (offline?)" "Yellow"; return }

    $local  = git rev-parse HEAD
    $remote = git rev-parse "@{u}" 2>$null
    if ($LASTEXITCODE -ne 0) { Write-Log "no upstream branch set" "Yellow"; return }
    if ($local -eq $remote) { return }

    $base = git merge-base HEAD "@{u}"
    if ($remote -eq $base) { return }   # we are ahead; nothing to pull

    if ($local -ne $base) {
        Write-Log "local and remote have diverged - pull manually" "Red"
        return
    }

    # Untracked files are ignored here: a fast-forward pull fails safely if one would be overwritten
    if (git status --porcelain --untracked-files=no) {
        Write-Log "new commits on remote, but working tree has uncommitted changes - skipped" "Yellow"
        return
    }

    $count = git rev-list --count "HEAD..@{u}"
    git pull --ff-only --quiet
    if ($LASTEXITCODE -eq 0) {
        Write-Log "pulled $count new commit(s):" "Green"
        git log --oneline "$local..HEAD" | ForEach-Object { Write-Log "  $_" "Green" }
    } else {
        Write-Log "pull failed" "Red"
    }
}

Write-Log "watching $repo (every $IntervalSeconds s, Ctrl+C to stop)" "Cyan"
do {
    Invoke-Check
    if (-not $Once) { Start-Sleep -Seconds $IntervalSeconds }
} while (-not $Once)
