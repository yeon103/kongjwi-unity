param([string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe')
$projectPath = $PSScriptRoot
if (-not (Test-Path -LiteralPath $UnityEditor)) { throw 'Unity Editor 경로를 -UnityEditor 인자로 지정하세요.' }
$arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', ('"' + $projectPath + '"'), '-executeMethod', 'Kongjwi.Editor.KongjwiProjectBuilder.BuildWindows', '-logFile', ('"' + (Join-Path $projectPath 'Logs\Build.log') + '"'))
$buildProcess = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -Wait -PassThru
if ($buildProcess.ExitCode -ne 0) { throw '빌드 실패: Logs/Build.log를 확인하세요.' }
Write-Output '빌드 완료: Builds/Windows/Kongjwi.exe'
