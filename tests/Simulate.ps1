$ErrorActionPreference = 'Stop'
Add-Type -Path "$PSScriptRoot\..\ModEntry.cs","$PSScriptRoot\Simulation.cs"
[FishingSimulation]::Run()
