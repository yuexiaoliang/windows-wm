param([string]$ExePath, [string]$OutputDir)

$s = New-Object -ComObject WScript.Shell
$a = @(
    @{ Name = '启动'; Args = '--action start' },
    @{ Name = '重启'; Args = '--action restart' },
    @{ Name = '关闭'; Args = '--action stop' }
)

foreach ($x in $a) {
    $lnk = Join-Path $OutputDir ($x.Name + '.lnk')
    $sc = $s.CreateShortcut($lnk)
    $sc.TargetPath = $ExePath
    $sc.Arguments = $x.Args
    $sc.WorkingDirectory = $OutputDir
    $sc.Save()
}
