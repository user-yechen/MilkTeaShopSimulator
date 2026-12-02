# 启动本地 ComfyUI（强制离线：tokenizer / 配置全部走本地缓存，不联网）
$env:HF_HUB_OFFLINE = '1'
$env:TRANSFORMERS_OFFLINE = '1'
$env:HF_HUB_DISABLE_TELEMETRY = '1'

$comfy = 'D:\ComfyUI\ComfyUI-Installs\ComfyUI\ComfyUI'
$cfg = Join-Path $PSScriptRoot 'extra_model_paths.yaml'
if (-not (Test-Path $comfy)) { throw "ComfyUI not found: $comfy" }
Set-Location $comfy
& "$comfy\.venv\Scripts\python.exe" main.py --listen 127.0.0.1 --port 8188 --disable-auto-launch --extra-model-paths-config $cfg
