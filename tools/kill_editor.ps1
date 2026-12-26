# Stops this project's Editor (and only this project's) when it hangs.
$u = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -like '*overdrive-hd3d*' -and $_.CommandLine -notlike '*batchMode*' }
foreach ($p in $u) { Stop-Process -Id $p.ProcessId -Force; "stopped $($p.ProcessId)" }
