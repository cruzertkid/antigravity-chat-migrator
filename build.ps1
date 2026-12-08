$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    Write-Error "csc.exe not found at $csc"
    exit 1
}

& $csc /nologo /target:winexe /optimize+ /out:"AntigravityChatMigrator.exe" `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll `
    /r:System.IO.Compression.dll `
    /r:System.IO.Compression.FileSystem.dll `
    /r:Microsoft.VisualBasic.dll `
    "Program.cs"

if ($LASTEXITCODE -eq 0) {
    Write-Host "Build succeeded: AntigravityChatMigrator.exe" -ForegroundColor Green
} else {
    exit $LASTEXITCODE
}
