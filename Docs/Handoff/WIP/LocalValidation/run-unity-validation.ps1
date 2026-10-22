param(
  [Parameter(Mandatory)][string]$ProjectPath,
  [ValidateSet('EditMode','PlayMode')][string]$Mode = 'EditMode',
  [Parameter(Mandatory)][string]$OutDir,
  [string]$TestFilter,
  [int]$TimeoutMinutes = 80,
  [string]$UnityExe = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
)
$ErrorActionPreference = 'Stop'
$taskWorkRoot = [IO.Path]::GetFullPath($PSScriptRoot).TrimEnd('\') + '\'
$taskProject = (Resolve-Path -LiteralPath $ProjectPath).Path.TrimEnd('\')
if (-not ($taskProject + '\').StartsWith($taskWorkRoot, [StringComparison]::OrdinalIgnoreCase)) {
  throw 'Dozwolone sa wylacznie osobne checkouty wewnatrz tego work/.'
}
if ($taskProject -ieq (Join-Path $PSScriptRoot 'moj-ogrodek')) {
  throw 'Glowny worktree jest do edycji. Testy uruchamiaj na izolowanej kopii.'
}
foreach ($taskExisting in Get-CimInstance Win32_Process -Filter "Name='Unity.exe'") {
  if ($taskExisting.ExecutablePath -and $taskExisting.ExecutablePath -match '\\Editor\\Unity.exe$' -and
      $taskExisting.CommandLine -and $taskExisting.CommandLine.Replace('/','\').Contains($taskProject)) {
    throw "Projekt jest juz otwarty: PID $($taskExisting.ProcessId)"
  }
}
$taskOut = [IO.Path]::GetFullPath($OutDir)
if (-not ($taskOut + '\').StartsWith($taskWorkRoot, [StringComparison]::OrdinalIgnoreCase)) {
  throw 'Wyniki musza byc wewnatrz work/.'
}
if (Test-Path -LiteralPath (Join-Path $taskOut 'unity.log')) { throw 'Podaj nowy katalog wynikow.' }
New-Item -ItemType Directory -Force -Path $taskOut | Out-Null
$taskLog = Join-Path $taskOut 'unity.log'
$taskResults = Join-Path $taskOut 'results.xml'
$taskArgs = @('-batchmode','-projectPath',"`"$taskProject`"",'-buildTarget','StandaloneWindows64',
  '-logFile',"`"$taskLog`"",'-runTests','-testPlatform',$Mode,'-testResults',"`"$taskResults`"")
if ($TestFilter) { $taskArgs += @('-testFilter',"`"$TestFilter`"") }
if ($Mode -eq 'PlayMode') { $taskArgs += @('-mapaPlayDir',"`"$(Join-Path $taskOut 'frames')`"") }
$env:EMBER_AGENT_MODE = '1'
$taskStarted = Get-Date
$taskProcess = Start-Process -FilePath $UnityExe -ArgumentList $taskArgs -WindowStyle Hidden -PassThru
$taskProcess.Id | Set-Content -LiteralPath (Join-Path $taskOut 'process-id.txt')
Write-Output "$Mode started PID $($taskProcess.Id); log: $taskLog"
$taskTimedOut = -not $taskProcess.WaitForExit($TimeoutMinutes * 60000)
if ($taskTimedOut) { $taskProcess.Kill(); $taskProcess.WaitForExit() }
$taskProcess.Refresh()
$taskCode = if ($taskTimedOut) { 124 } else { $taskProcess.ExitCode }
$taskSummary = [ordered]@{project=$taskProject; mode=$Mode; filter=$TestFilter; exitCode=$taskCode;
  timedOut=$taskTimedOut; start=$taskStarted.ToString('o'); end=(Get-Date).ToString('o');
  results=$taskResults; log=$taskLog; result='NoResult'; total=0; passed=0; failed=0; skipped=0}
if (Test-Path -LiteralPath $taskResults) {
  [xml]$taskXml = Get-Content -LiteralPath $taskResults -Raw
  $taskRun = $taskXml.'test-run'
  foreach ($taskKey in @('result','total','passed','failed','skipped')) { $taskSummary[$taskKey] = $taskRun.$taskKey }
}
$taskSummary | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $taskOut 'summary.json') -Encoding utf8
$taskSummary | ConvertTo-Json
if ($taskCode -ne 0) { exit $taskCode }
if ([int]$taskSummary.total -eq 0) { exit 2 }
if ([int]$taskSummary.failed -gt 0 -or [int]$taskSummary.passed -eq 0) { exit 1 }
exit 0
