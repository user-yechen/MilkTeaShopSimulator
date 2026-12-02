# 启动 ComfyUI（可选 UI，共用 D:\Models 与 diffusers 环境）
$env:HF_HUB_OFFLINE = '1'
$env:TRANSFORMERS_OFFLINE = '1'
$env:HF_HUB_DISABLE_TELEMETRY = '1'

$comfy = 'D:\AI\ComfyUI'
$models = 'D:\AI\ComfyUI\extra_model_paths.yaml'
if (-not (Test-Path $comfy)) { throw "ComfyUI not found: $comfy" }
Set-Location $comfy
& 'D:\Tools\diffusers-env\Scripts\python.exe' main.py --listen 127.0.0.1 --port 8188 `
  --disable-auto-launch --extra-model-paths-config $models
