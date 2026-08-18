$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'

$src = @('Program.cs', 'NativeMethods.cs', 'ColorMath.cs', 'GradientSlider.cs',
         'ColorPickerControl.cs', 'PickerOverlayForm.cs', 'MainForm.cs', 'Settings.cs',
         'TitleIconButton.cs') |
    ForEach-Object { Join-Path $root $_ }

$refs = @('System.dll', 'System.Core.dll', 'System.Drawing.dll',
          'System.Windows.Forms.dll', 'System.Xml.dll') |
    ForEach-Object { '/reference:' + (Join-Path $fw $_) }

$bin = Join-Path $root 'bin'
New-Item -ItemType Directory -Force -Path $bin | Out-Null
$outExe = Join-Path $bin 'PixelPicker.exe'

& $csc /nologo /target:winexe /optimize+ `
    "/out:$outExe" `
    "/win32icon:$(Join-Path $root 'app.ico')" `
    "/win32manifest:$(Join-Path $root 'app.manifest')" `
    $refs $src

if ($LASTEXITCODE -ne 0) {
    Write-Error "Compile failed with exit code $LASTEXITCODE"
    exit $LASTEXITCODE
}

Write-Host "Build OK -> $outExe"
