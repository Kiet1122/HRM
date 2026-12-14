$ErrorActionPreference = 'Stop'
$serviceRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$pythonExe = Get-Command python -ErrorAction Stop
$venvPython = Join-Path $serviceRoot '.venv\Scripts\python.exe'
if (-not (Test-Path $venvPython)) {
  & $pythonExe.Source -m venv (Join-Path $serviceRoot '.venv')
}
& $venvPython -m pip install --upgrade pip
& $venvPython -m pip install -r (Join-Path $serviceRoot 'requirements.txt')
$modelRoot = Join-Path $serviceRoot 'models'
New-Item -ItemType Directory -Force -Path $modelRoot | Out-Null
$models = @(
  @{ Name = 'yunet.onnx'; Url = 'https://github.com/opencv/opencv_zoo/raw/refs/heads/main/models/face_detection_yunet/face_detection_yunet_2023mar.onnx'; Sha256 = '8F2383E4DD3CFBB4553EA8718107FC0423210DC964F9F4280604804ED2552FA4' },
  @{ Name = 'sface.onnx'; Url = 'https://github.com/opencv/opencv_zoo/raw/refs/heads/main/models/face_recognition_sface/face_recognition_sface_2021dec.onnx'; Sha256 = '0BA9FBFA01B5270C96627C4EF784DA859931E02F04419C829E83484087C34E79' }
)
foreach ($model in $models) {
  $target = Join-Path $modelRoot $model.Name
  if (-not (Test-Path $target)) { Invoke-WebRequest -Uri $model.Url -OutFile $target }
  $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $target).Hash
  if ($actual -ne $model.Sha256) { throw "Hash mismatch for $($model.Name); remove the file and rerun setup." }
}
Write-Host 'Face service setup complete. Run .\start.ps1 from this folder.'
