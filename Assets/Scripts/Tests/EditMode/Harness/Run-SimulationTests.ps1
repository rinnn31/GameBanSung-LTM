param(
    [string]$UnityPath = 'C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe',
    [switch]$PrepareOnly,
    [switch]$Headless
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../../../../..')).Path
$cacheRoot = Join-Path $repo 'Temp/TestRuntimeCache'
New-Item -ItemType Directory -Force "$cacheRoot/tmp","$cacheRoot/http","$cacheRoot/scratch","$cacheRoot/cli" | Out-Null
$env:TEMP = "$cacheRoot/tmp"
$env:TMP = "$cacheRoot/tmp"
$env:NUGET_HTTP_CACHE_PATH = "$cacheRoot/http"
$env:NUGET_SCRATCH = "$cacheRoot/scratch"
$env:DOTNET_CLI_HOME = "$cacheRoot/cli"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
$project = Join-Path $repo 'Temp/SimulationTests'
$runtime = Join-Path $project 'Assets/Runtime'
$tests = Join-Path $project 'Assets/Tests'
New-Item -ItemType Directory -Force $runtime,$tests,(Join-Path $project 'Packages'),(Join-Path $project 'ProjectSettings') | Out-Null
$sourceFiles = @(
    'Assets/Scripts/Shared/Constants.cs','Assets/Scripts/Shared/GameConfig.cs','Assets/Scripts/Shared/GameEnums.cs',
    'Assets/Scripts/GameCore/Data/PlayerIngameData.cs','Assets/Scripts/GameCore/Data/ItemData.cs','Assets/Scripts/GameCore/Data/ItemDataList.cs',
    'Assets/Scripts/Network/INetMessage.cs','Assets/Scripts/Network/MessageType.cs',
    'Assets/Scripts/Network/NetEndpoint.cs','Assets/Scripts/Network/LiteNetTransport.cs',
    'Assets/Scripts/GameCore/GameServer.cs','Assets/Scripts/GameCore/Data/MapData.cs',
    'Assets/Scripts/GameCore/Data/MapDataList.cs','Assets/Scripts/GameCore/Data/PlayerData.cs'
)
foreach ($file in $sourceFiles) { Copy-Item -LiteralPath (Join-Path $repo $file) -Destination $runtime -Force }
Get-ChildItem (Join-Path $repo 'Assets/Scripts/Shared/Terrain') -Filter '*.cs' | Copy-Item -Destination $runtime -Force
Get-ChildItem (Join-Path $repo 'Assets/Scripts/GameCore/Match') -Filter '*.cs' | Copy-Item -Destination $runtime -Force
Get-ChildItem (Join-Path $repo 'Assets/Scripts/Network/Packets') -Filter '*.cs' | Copy-Item -Destination $runtime -Force
$lite = Join-Path $project 'Assets/LiteNetLib'
New-Item -ItemType Directory -Force $lite | Out-Null
Copy-Item -Path (Join-Path $repo 'Assets/Plugins/LiteNetLib/*') -Destination $lite -Recurse -Force
Get-ChildItem (Join-Path $repo 'Assets/Scripts/Tests/EditMode') -Filter '*Tests.cs' | Copy-Item -Destination $tests -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'FakeMatchNet.cs') -Destination $tests -Force
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'SimulationFixture.cs') -Destination $tests -Force
'{"name":"Simulation.Runtime","references":["LiteNetLib"]}' | Set-Content (Join-Path $runtime 'Simulation.Runtime.asmdef')
'{"name":"Simulation.Tests","references":["Simulation.Runtime","LiteNetLib"],"includePlatforms":["Editor"],"optionalUnityReferences":["TestAssemblies"]}' | Set-Content (Join-Path $tests 'Simulation.Tests.asmdef')
'{"dependencies":{"com.unity.test-framework":"1.8.0","com.unity.modules.imageconversion":"1.0.0"}}' | Set-Content (Join-Path $project 'Packages/manifest.json')
$editorVersion = Split-Path (Split-Path (Split-Path $UnityPath -Parent) -Parent) -Leaf
"m_EditorVersion: $editorVersion" | Set-Content (Join-Path $project 'ProjectSettings/ProjectVersion.txt')
if ($PrepareOnly) { Write-Output $project; exit 0 }
if ($Headless) {
    $data = Join-Path (Split-Path $UnityPath -Parent) 'Data'
    $dotnet = Join-Path $data 'DotNetSdk/dotnet.exe'
    $engine = [System.Security.SecurityElement]::Escape((Join-Path $data 'Managed/UnityEngine/UnityEngine.CoreModule.dll'))
    $managed = Join-Path $repo 'Temp/SimulationHeadless'
    New-Item -ItemType Directory -Force $managed | Out-Null
    # Compile the same sources against real Unity classes before adding lifecycle doubles.
    $projectText = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><AllowUnsafeBlocks>true</AllowUnsafeBlocks><DefineConstants>UNITY_INCLUDE_TESTS</DefineConstants><UseAppHost>false</UseAppHost>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="UnityEngine.CoreModule"><HintPath>$engine</HintPath></Reference>
    <PackageReference Include="NUnit" Version="3.14.0"/><PackageReference Include="NUnitLite" Version="3.14.0"/>
    <Compile Include="../SimulationTests/Assets/Runtime/*.cs"/>
    <Compile Include="../../Assets/Plugins/LiteNetLib/**/*.cs"/>
    <Compile Include="../../Assets/Scripts/Tests/EditMode/*Tests.cs"/>
    <Compile Include="../../Assets/Scripts/Tests/EditMode/Harness/FakeMatchNet.cs"/>
    <Compile Include="../../Assets/Scripts/Tests/EditMode/Harness/SimulationFixture.cs"/>
  </ItemGroup>
</Project>
"@
    $native = Join-Path $managed 'NativeCompile/NativeCompile.csproj'
    New-Item -ItemType Directory -Force (Split-Path $native -Parent) | Out-Null
    # NativeCompile is one directory deeper, so adjust only source Include paths.
    $projectText.Replace('Include="../','Include="../../') | Set-Content $native
    $packages = Join-Path $repo 'Temp/NugetPackages'
    & $dotnet restore $native --packages $packages
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $dotnet build $native --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    $managedProject = Join-Path $managed 'SimulationHeadless.csproj'
    $headlessText = $projectText.Replace('<TargetFramework>', '<OutputType>Exe</OutputType><NoWarn>CS0436</NoWarn><TargetFramework>').Replace('UNITY_INCLUDE_TESTS</DefineConstants>', 'UNITY_INCLUDE_TESTS;SIMULATION_HEADLESS</DefineConstants>')
    $headlessText = $headlessText.Replace('</ItemGroup>', '<Compile Include="../../Assets/Scripts/Tests/EditMode/Harness/HeadlessEntry.cs"/></ItemGroup>')
    $headlessText | Set-Content $managedProject
    & $dotnet restore $managedProject --packages $packages
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $dotnet build $managedProject --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & $dotnet (Join-Path $managed 'bin/Debug/net8.0/SimulationHeadless.dll') "--work=$managed" "--result=$(Join-Path $managed 'results.xml')" --noheader
    exit $LASTEXITCODE
}
$arguments = @('-batchmode','-nographics','-projectPath',('"'+$project+'"'),'-runTests','-testPlatform','EditMode','-testResults',('"'+(Join-Path $project 'results.xml')+'"'),'-logFile',('"'+(Join-Path $project 'test.log')+'"'))
$process = Start-Process -FilePath $UnityPath -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
exit $process.ExitCode
