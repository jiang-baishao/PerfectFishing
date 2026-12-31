param([string]$Game = $env:STARDEW_GAME_PATH)
$ErrorActionPreference = 'Stop'
$Game = & "$PSScriptRoot/Resolve-Game.ps1" -Game $Game
$api = if (Test-Path "$Game\StardewModdingAPI.dll") { $Game } else { "$PSScriptRoot\build\smapi" }
if (!(Test-Path -LiteralPath "$api\StardewModdingAPI.dll")) {
    throw 'Install SMAPI in your Stardew Valley folder first.'
}
$paths = @(
    foreach ($file in 'System.Private.CoreLib','System.Runtime','System.Collections','System.Linq',
        'System.Console','System.Runtime.Extensions','System.ComponentModel','System.Xml.ReaderWriter',
        'System.Xml.XmlSerializer','System.Numerics.Vectors','System.ObjectModel','netstandard',
        'Stardew Valley','StardewValley.GameData','MonoGame.Framework','xTile') {
        Join-Path $Game "$file.dll"
    }
    "$api\StardewModdingAPI.dll"
    "$api\smapi-internal\SMAPI.Toolkit.CoreInterfaces.dll"
)
$refs = [Microsoft.CodeAnalysis.MetadataReference[]]@(
    foreach ($path in $paths) { [Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile($path) }
)
$code = [IO.File]::ReadAllText("$PSScriptRoot\ModEntry.cs")
$tree = [Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($code)
$options = [Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new(
    [Microsoft.CodeAnalysis.OutputKind]::DynamicallyLinkedLibrary
).WithOptimizationLevel([Microsoft.CodeAnalysis.OptimizationLevel]::Release).WithDeterministic($true)
$compilation = [Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create(
    'PerfectFishing',[Microsoft.CodeAnalysis.SyntaxTree[]]@($tree),$refs,$options)
$buffer = [IO.MemoryStream]::new()
try {
    $result = $compilation.Emit($buffer)
    $result.Diagnostics | ForEach-Object { Write-Host $_.ToString() }
    if (!$result.Success) { throw 'Compilation failed' }
    [IO.File]::WriteAllBytes("$PSScriptRoot\PerfectFishing\PerfectFishing.dll", $buffer.ToArray())
} finally {
    $buffer.Dispose()
}
