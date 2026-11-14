param([switch]$Compile)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$scratchPath = Join-Path $projectRoot '.utmp/StoryChecks'
New-Item -ItemType Directory -Path $scratchPath -Force | Out-Null
$dotnetCommand = Get-Command dotnet -ErrorAction SilentlyContinue
$dotnetPath = if ($dotnetCommand) { $dotnetCommand.Source } else { Join-Path $env:ProgramFiles 'dotnet/dotnet.exe' }
if (!(Test-Path -LiteralPath $dotnetPath)) { throw 'Для проверки нужен .NET SDK 8.' }
$escapedRoot = [System.Security.SecurityElement]::Escape($projectRoot)
$project = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <Nullable>disable</Nullable>
    <NoWarn>CS8981</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$escapedRoot/Tools/StoryChecks.cs" />
    <Compile Include="$escapedRoot/Assets/Ink/InkLibs/**/*.cs" />
  </ItemGroup>
</Project>
"@
$projectPath = Join-Path $scratchPath 'StoryChecks.csproj'
[IO.File]::WriteAllText($projectPath, $project)
$compileFlag = if ($Compile) { '--compile' } else { '--verify' }
& $dotnetPath run --project $projectPath -- $projectRoot $compileFlag
if ($LASTEXITCODE -ne 0) { throw "Проверка сценария завершилась с кодом $LASTEXITCODE." }
