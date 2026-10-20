# Sprawdzenie typow C# bez otwierania Unity, z prawdziwymi DLL z instalacji Unity 6.
param(
  [string]$Repo = (Join-Path $PSScriptRoot '..\..'),
  [string]$UnityData = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Data',
  [string]$Cache,
  [string]$Project = (Join-Path $PSScriptRoot 'testy\Testy.csproj'),
  [string]$UnityTemplateAssemblies
)
$ErrorActionPreference = 'Stop'
if (-not $Cache) { $Cache = Join-Path ([IO.Path]::GetTempPath()) 'ogrodek-kompilacja' }
if (-not (Test-Path -LiteralPath $Project -PathType Leaf)) { throw "Brak projektu kompilacji: $Project" }
$dotnet = Join-Path $UnityData 'DotNetSdk\dotnet.exe'
$core = Join-Path $UnityData 'Managed\UnityEngine\UnityEngine.CoreModule.dll'
if (-not (Test-Path -LiteralPath $dotnet)) { throw "Brak .NET SDK w instalacji Unity: $dotnet" }
if (-not (Test-Path -LiteralPath $core)) { throw "Brak referencji Unity: $core" }
if (-not $UnityTemplateAssemblies) {
  $templates = Join-Path $UnityData 'Resources\PackageManager\ProjectTemplates\libcache'
  $ui = Get-ChildItem -LiteralPath $templates -Filter 'UnityEngine.UI.dll' -Recurse |
    Where-Object { Test-Path -LiteralPath (Join-Path $_.DirectoryName 'UnityEditor.TestRunner.dll') } |
    Sort-Object FullName | Select-Object -First 1
  if (-not $ui) { throw 'Brak referencji uGUI/TestRunner w instalacji Unity.' }
  $UnityTemplateAssemblies = $ui.DirectoryName
}
foreach ($dll in @('UnityEngine.UI.dll','UnityEngine.TestRunner.dll','UnityEditor.TestRunner.dll')) {
  if (-not (Test-Path -LiteralPath (Join-Path $UnityTemplateAssemblies $dll))) { throw "Brak referencji: $dll" }
}
$Repo = (Resolve-Path -LiteralPath $Repo).Path
$Cache = [IO.Path]::GetFullPath($Cache)
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
& $dotnet build $Project "-p:Repo=$Repo" "-p:Cache=$Cache" "-p:UnityData=$UnityData" "-p:UnityTemplateAssemblies=$UnityTemplateAssemblies" -v minimal -nologo
$code = $LASTEXITCODE
if ($code -ne 0) { Write-Error "KOMPILACJA NIEUDANA (exit=$code)" -ErrorAction Continue; exit $code }
Write-Output 'KOMPILACJA OK (runtime + testy; prawdziwe DLL Unity, bez uruchamiania Editora)'
