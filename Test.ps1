param([string]$Game = $env:STARDEW_GAME_PATH)
$ErrorActionPreference = 'Stop'
$Game = & "$PSScriptRoot/Resolve-Game.ps1" -Game $Game
$installed = "$Game\Mods\PerfectFishing"
foreach ($name in 'PerfectFishing.dll','manifest.json') {
    if ((Get-FileHash "$installed\$name").Hash -ne (Get-FileHash "$PSScriptRoot\PerfectFishing\$name").Hash) {
        throw "Installed file differs: $name"
    }
}
foreach ($file in 'MonoGame.Framework','Stardew Valley','smapi-internal\SMAPI.Toolkit.CoreInterfaces','StardewModdingAPI','Mods\PerfectFishing\PerfectFishing') {
    $assembly = [Reflection.Assembly]::LoadFrom("$Game\$file.dll")
}
$t = $assembly.GetType('PerfectFishing.ModEntry',$true)
$t.GetMethods('Static,Instance,Public,NonPublic,DeclaredOnly') | ForEach-Object {
    [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($_.MethodHandle)
}
$g = [Reflection.Assembly]::LoadFrom("$Game\Stardew Valley.dll")
$bar = [Runtime.CompilerServices.RuntimeHelpers]::GetUninitializedObject($g.GetType('StardewValley.Menus.BobberBar'))
$method = $t.GetMethod('CompleteCatch',[Reflection.BindingFlags]'NonPublic,Static')
$bar.fadeOut = $true
$method.Invoke($null,@($bar))
if ($bar.perfect) { throw 'Should skip fade-out' }
$bar.fadeOut = $false
$method.Invoke($null,@($bar))
if (!$bar.perfect -or !$bar.bobberInBar -or $bar.distanceFromCatching -ne 1) { throw 'Incomplete catch' }
Write-Host 'PASS: installed files, runtime references and game BobberBar fields'
# Use a separate PowerShell process to isolate simulated types from the game.
& (Join-Path $PSHOME 'pwsh.exe') -NoProfile -File "$PSScriptRoot\tests\Simulate.ps1"
if ($LASTEXITCODE -ne 0) { throw 'Simulation failed' }
