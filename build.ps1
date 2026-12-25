param([switch]$Quick,[switch]$Preview)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $binary = if($Preview){"release\Shiliu-Smooth.exe"}else{"release\Shiliu.exe"}
    $fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
    $refs = 'WindowsBase','PresentationCore','PresentationFramework','UIAutomationClient','UIAutomationTypes' | ForEach-Object {"/reference:$fx\WPF\$_.dll"}
    $refs += @("/reference:$fx\System.Runtime.dll", "/reference:$env:WINDIR\System32\WinMetadata\Windows.Foundation.winmd", "/reference:$env:WINDIR\System32\WinMetadata\Windows.Media.winmd")
    $layers = Get-ChildItem -LiteralPath Deskmate -Filter *.png -File | ForEach-Object {"/resource:$($_.FullName),desk.$($_.Name)"}
    & "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 "/out:$binary" /win32icon:cat.ico /reference:System.Xaml.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll $refs $layers Instance.cs DeskInput.cs DeskAvatar.cs DeskBridge.cs DeskTest.cs /resource:sketch.png,sketch.png /resource:paper.png,paper.png Atelier.cs Face.cs Sixteen.cs Poses.cs Paws.cs Motion.cs Interaction.cs Temper.cs World.cs Feather.cs Desktop.cs Edge.cs EdgeTest.cs CoatTest.cs Coat.cs Details.cs Daily.cs Room.cs NewTest.cs LifeTest.cs Panel.cs PanelTest.cs Studio.cs Form.cs FormTest.cs Games.cs Memory.cs Context.cs Features.cs Performance.cs Portrait.cs Snack.cs Alarm.cs CompanionTest.cs SmoothTest.cs PetName.cs Music.cs MusicReader.cs QQMeter.cs HomeTest.cs App.cs
    if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
    if ($Quick) {return}
    & $binary --check | Out-Host
    if ($LASTEXITCODE -ne 0) {Get-Content work\failure.log;throw "Render check failed: $LASTEXITCODE"}
    Get-Item $binary | Select-Object FullName,Length
} finally {Pop-Location}

