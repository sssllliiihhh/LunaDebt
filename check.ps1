param([string]$UnityManaged)
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$root=Split-Path (Get-Command dotnet).Source
$version=dotnet --version
$compiler="$root/sdk/$version/Roslyn/bincore/csc.dll"
$refs=Get-ChildItem "$root/packs/Microsoft.NETCore.App.Ref/*/ref/net11.0/*.dll" | ForEach-Object { "/r:$($_.FullName)" }
New-Item -ItemType Directory -Force Builds | Out-Null
function Invoke-LunaCompile($name,$inputs,$extraFlags){
 dotnet $compiler /nologo /langversion:9 /optimize+ /out:Builds/$name.dll $refs $extraFlags $inputs
 if($LASTEXITCODE){throw "Compile failed $name"}
 '{"runtimeOptions":{"tfm":"net11.0","framework":{"name":"Microsoft.NETCore.App","version":"11.0.0"}}}' | Set-Content -Encoding ASCII Builds/$name.runtimeconfig.json
}
Invoke-LunaCompile Server @('Assets/Game/*.cs','Server/*.cs') @()
Invoke-LunaCompile Tests 'Tests/*.cs' @('/r:Builds/Server.dll')
dotnet Builds/Tests.dll
if($LASTEXITCODE){throw "Tests failed"}
if($UnityManaged){
 $unity=Get-ChildItem "$UnityManaged/UnityEngine*.dll" | ForEach-Object {"/r:$($_.FullName)"}
 $unity | ForEach-Object {'"'+$_+'"'} | Set-Content -Encoding UTF8 Builds/engine.rsp
 foreach($platform in 'UNITY_ANDROID','UNITY_IOS'){
  Invoke-LunaCompile Client 'Assets/Game/*.cs' @('@Builds/engine.rsp','/target:library',"/define:UNITY_5_3_OR_NEWER,$platform")
 }
}
