<#
.SYNOPSIS
  Builds the complete message for one AI step: the prompt text + all input files, each wrapped in
  <file name="..."> tags. The message is copied to the clipboard and saved to specs/tools/last-prompt.txt.

.EXAMPLE
  ./specs/tools/make-prompt.ps1 01            # clarify   (constitution.md, spec.md)
  ./specs/tools/make-prompt.ps1 04            # plan      (constitution.md, spec.md, plan.md)
  ./specs/tools/make-prompt.ps1 07 T02 src/TempConverter/TemperatureConverter.cs
                                              # implement task T02, plus an existing source file
#>
param(
    [Parameter(Mandatory = $true, Position = 0)][ValidatePattern('^0[1-7]$')][string]$Step,
    [Parameter(Position = 1, ValueFromRemainingArguments = $true)][string[]]$Extra
)

$specs = Split-Path -Parent $PSScriptRoot          # the specs/ folder
$defaults = @{
    '01' = 'constitution.md', 'spec.md'
    '02' = 'constitution.md', 'spec.md'
    '03' = 'constitution.md', 'spec.md'
    '04' = 'constitution.md', 'spec.md', 'plan.md'
    '05' = 'spec.md', 'plan.md', 'tasks.md'
    '06' = 'constitution.md', 'spec.md', 'plan.md', 'tasks.md'
    '07' = 'constitution.md', 'spec.md', 'plan.md', 'tasks.md'
}

# prompt text = the lines inside the ```text block of the prompt file
$promptFile = Get-ChildItem (Join-Path $specs 'prompts') -Filter "$Step-*.md" | Select-Object -First 1
$lines = Get-Content $promptFile.FullName -Encoding UTF8
$start = [Array]::IndexOf($lines, '```text')
$end = $start + 1
while ($lines[$end] -ne '```') { $end++ }
$prompt = ($lines[($start + 1)..($end - 1)] -join "`n")

# step 07: the first extra argument is the task id
if ($Step -eq '07') {
    if (-not $Extra -or $Extra[0] -notmatch '^T\d+$') { throw 'Step 07 needs a task id, e.g.: make-prompt.ps1 07 T02' }
    $prompt = $prompt.Replace('<Txx>', $Extra[0])
    $Extra = $Extra | Select-Object -Skip 1
}

$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine($prompt).AppendLine()
foreach ($f in $defaults[$Step]) {
    $path = Join-Path $specs $f
    [void]$sb.AppendLine("<file name=""specs/$f"">").AppendLine((Get-Content $path -Raw -Encoding UTF8).TrimEnd()).AppendLine('</file>').AppendLine()
}
if (-not $Extra) { $Extra = @() }
foreach ($f in $Extra) {
    if (-not (Test-Path $f)) { throw "File not found: $f" }
    $name = ($f -replace '\\', '/') -replace '^\./', ''
    [void]$sb.AppendLine("<file name=""$name"">").AppendLine((Get-Content $f -Raw -Encoding UTF8).TrimEnd()).AppendLine('</file>').AppendLine()
}

$message = $sb.ToString()
$out = Join-Path $PSScriptRoot 'last-prompt.txt'
Set-Content -Path $out -Value $message -Encoding UTF8
try { Set-Clipboard -Value $message; $clip = 'copied to the clipboard' } catch { $clip = 'clipboard not available' }
"Prompt $Step with $(@($defaults[$Step]).Count + $Extra.Count) file(s): $($message.Length) characters (~$([int]($message.Length / 4)) tokens), $clip."
"Also saved to $out - paste it as the first message of a NEW conversation."
