$sp='C:\Program Files\CSoft\СПДС GraphiCS 2023 x64\mg142x64'
$ErrorActionPreference="Stop"
$ac='C:\Program Files\Autodesk\AutoCAD 2023'
$cc='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$b=$PSScriptRoot; & $cc /nologo /r:"$sp\imapimgd.dll" /r:"$sp\mapimgd.dll" /r:"$sp\mapibasetypes.dll" /r:"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" /target:library /platform:x64 /optimize+ /out:"$b\StampU.dll" /r:"$ac\acmgd.dll" /r:"$ac\acdbmgd.dll" /r:"$ac\accoremgd.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$b\Fields.cs" "$b\Frames.cs" "$b\Plugin.cs" "$b\Logic.cs"
if($LASTEXITCODE -ne 0){throw "Build failed"}
