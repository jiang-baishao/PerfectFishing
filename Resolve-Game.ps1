param([string]$Game)
if (!$Game -and $IsWindows) {
    $steam = Get-ItemPropertyValue -Path 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam' -Name InstallPath -ErrorAction SilentlyContinue
    if ($steam) { $Game = Join-Path $steam 'steamapps\common\Stardew Valley' }
}
if (!$Game -or !(Test-Path -LiteralPath "$Game\Stardew Valley.dll")) {
    throw 'Pass -Game with the path to your Stardew Valley installation.'
}
return $Game
