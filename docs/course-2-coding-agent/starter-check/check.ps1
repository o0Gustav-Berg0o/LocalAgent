<#
.SYNOPSIS
Builds the course's code lesson by lesson.

.DESCRIPTION
For lesson N, the script copies the starter/ (given) and finished/ (solution) files of lessons 1 to N
into one folder, and builds it. A later lesson's file replaces an earlier lesson's file at the same
path, because the code grows lesson by lesson (AgentLoop.cs changes in almost every lesson).

Without -AppFolder, the files are built on their own, with template.csproj, and warnings count as
errors. Program.cs files are left out then, because they use the RAG course's code.

With -AppFolder, the files are laid over the last commit of that app (git archive HEAD, so work in
progress does not count), and the app's own project is built, Program.cs included.

.EXAMPLE
.\check.ps1
.\check.ps1 -Lesson 3
.\check.ps1 -AppFolder C:\Repos\LocalAgent
#>
param(
    [int]$Lesson = 0,
    [string]$AppFolder = ""
)

$ErrorActionPreference = 'Stop'
$course = Split-Path $PSScriptRoot -Parent
$work = Join-Path ([IO.Path]::GetTempPath()) 'course2-check'

function Get-LessonNumber($folder) { [int]$folder.Name.Substring(0, 2) }

$lessons = Get-ChildItem $course -Directory -Filter 'module-*' |
    ForEach-Object { Get-ChildItem $_.FullName -Directory } |
    Where-Object { $_.Name -match '^\d\d-' } |
    Sort-Object { Get-LessonNumber $_ }

$failed = 0
foreach ($target in $lessons) {
    $n = Get-LessonNumber $target
    if ($Lesson -and $n -ne $Lesson) { continue }

    # Only lessons that have code of their own are built.
    $own = 'starter', 'finished' | Where-Object { Test-Path (Join-Path $target.FullName $_) }
    if (-not $own) { continue }

    # starter/ then finished/, lesson by lesson, so later files replace earlier ones.
    $sources = foreach ($l in ($lessons | Where-Object { (Get-LessonNumber $_) -le $n })) {
        foreach ($kind in 'starter', 'finished') {
            $dir = Join-Path $l.FullName $kind
            if (Test-Path $dir) { $dir }
        }
    }

    $dest = Join-Path $work ('lesson-{0:D2}' -f $n)
    if (Test-Path $dest) { Remove-Item $dest -Recurse -Force }
    New-Item -ItemType Directory $dest -Force | Out-Null

    if ($AppFolder) {
        $tar = Join-Path $work 'app.tar'
        git -C $AppFolder archive --format=tar -o $tar HEAD
        tar -xf $tar -C $dest
        Remove-Item $tar
        $project = Get-ChildItem $dest -Filter *.csproj | Select-Object -First 1
    }
    else {
        Copy-Item (Join-Path $PSScriptRoot 'template.csproj') (Join-Path $dest 'check.csproj')
        $project = Get-Item (Join-Path $dest 'check.csproj')
    }

    foreach ($src in $sources) {
        Get-ChildItem $src -Recurse -File -Filter *.cs | ForEach-Object {
            if (-not $AppFolder -and $_.Name -eq 'Program.cs') { return }
            $relative = $_.FullName.Substring($src.Length).TrimStart('\', '/')
            $to = Join-Path $dest $relative
            New-Item -ItemType Directory (Split-Path $to) -Force | Out-Null
            Copy-Item $_.FullName $to -Force
        }
    }

    # No node reuse and no shared compiler: nothing stays running to lock files afterwards.
    $output = dotnet build $project.FullName -nologo -v q -nodeReuse:false -p:UseSharedCompilation=false 2>&1
    if ($LASTEXITCODE -eq 0) {
        'Lesson {0:D2}: ok' -f $n
    }
    else {
        $failed++
        'Lesson {0:D2}: FAILED' -f $n
        $output | Select-String ' error ' | ForEach-Object { '  ' + ($_.Line -replace '\s*\[[^\]]*\]\s*$', '') } | Sort-Object -Unique
    }
}

if ($failed) { exit 1 }
