# AI 出图 Agent（纯 diffusers，不依赖 ComfyUI）

> 脚本：`Tools/AI/generate.py`
> 运行环境：`D:\Tools\diffusers-env\Scripts\python.exe`（torch 2.12 + diffusers 0.43）
> 模型目录：`D:\Models`（**只用本地已部署模型，不联网下载**）
> tokenizer：本地 HF 缓存 + `HF_HUB_OFFLINE=1`，全程离线

---

## 0. 铁律

1. 生成前先看本地模型：`python Tools\AI\generate.py --list`
2. 有匹配模型 → 直接生成
3. **没有匹配 → 停下来问用户是否下载**，不要自行联网拉模型
4. 训练也用同一个环境，不要另建 venv

---

## 1. 目录

| 用途 | 路径 |
|---|---|
| 底模 | `D:\Models\checkpoints` |
| LoRA | `D:\Models\loras` |
| VAE / 放大 | `D:\Models\vae`、`D:\Models\upscale_models` |
| Python 环境 | `D:\Tools\diffusers-env`（基础解释器 `D:\Tools\python313`） |
| 训练脚本 | `D:\Tools\sd-scripts` |
| HF 缓存 | `%USERPROFILE%\.cache\huggingface\hub` |

> 默认脚本走纯 diffusers；ComfyUI 作为可选 UI（inpaint / ControlNet / 节点）装在 `D:\AI\ComfyUI`。

## 2. 当前模型

| 类型 | 模型 | 适合 | 不适合 |
|---|---|---|---|
| Checkpoint | `theIWondermix_v7.safetensors`（SDXL，动漫融合） | 角色、插画、道具、场景概念 | 飞机/载具/硬表面、写实照片 |
| LoRA / ControlNet / VAE / Upscale | 空 | — | — |

---

## 3. 任务匹配

| 任务 | 用 WonderMix？ |
|---|---|
| 角色立绘 / 人像 / 动漫插画 | ✅ |
| 设备、道具、UI 概念图 | ✅ |
| 2D 图标 | ⚠️ 先试，容易偏人物 |
| 飞机 / 载具 / 机甲 / 硬表面 | ❌ 必须问用户下载专用底模 |
| 写实照片 | ❌ |

---

## 4. 出图命令

```powershell
$py = 'D:\Tools\diffusers-env\Scripts\python.exe'

# 列模型
& $py Tools\AI\generate.py --list

# 文生图
& $py Tools\AI\generate.py --checkpoint WonderMix `
  --prompt "..." --out 训练成果\图像\设备\x.png `
  --width 1024 --height 1024 --steps 28 --cfg 6.0 --seed 42

# 图生图
& $py Tools\AI\generate.py --checkpoint WonderMix `
  --init-image 训练成果\图像\xxx.png --denoise 0.6 `
  --prompt "..." --out ...

# 叠 LoRA（可重复）
& $py Tools\AI\generate.py --checkpoint WonderMix --lora "mychar:0.8" ...
```

- 每张图同目录生成同名 `.txt`：底模、LoRA、prompt、negative、尺寸、步数、CFG、seed
- 8GB 显存：脚本已开 `enable_model_cpu_offload()` + VAE slicing
- 1024×1024 / 28 步约 1–2 分钟；中间产物放 `Temp/ai/`

---

## 5. 训练 LoRA

| 项 | 值 |
|---|---|
| 数据集 | `D:\Tools\lora\train\10_mychar`（图 + 同名 `.txt`） |
| 输出 | `D:\Tools\lora\out`（训练完复制到 `D:\Models\loras`） |
| Python | `D:\Tools\diffusers-env\Scripts\python.exe` |

```powershell
$env:HF_HUB_OFFLINE='1'; $env:TRANSFORMERS_OFFLINE='1'
$env:OPENBLAS_NUM_THREADS='1'; $env:OMP_NUM_THREADS='1'

cd D:\Tools\sd-scripts
& 'D:\Tools\diffusers-env\Scripts\python.exe' sdxl_train_network.py `
  --pretrained_model_name_or_path "D:\Models\checkpoints\...\theIWondermix_v7.safetensors" `
  --train_data_dir D:\Tools\lora\train --output_dir D:\Tools\lora\out --output_name mychar_v1 `
  --resolution 768 --network_module networks.lora --network_dim 16 --network_alpha 8 `
  --max_train_epochs 10 --train_batch_size 1 --gradient_checkpointing --cache_latents `
  --network_train_unet_only --optimizer_type Adafactor --learning_rate 1e-4 `
  --mixed_precision fp16 --no_half_vae --sdpa --max_data_loader_n_workers 0 --vae_batch_size 1
```

注意：

- 8GB 显存训练时不要跑别的 AI 任务
- `--max_data_loader_n_workers 0` 必加，避免多进程把内存吃满
- 训练前确认没有残留 python 进程，否则 torch 可能报 `WinError 1455/1114`（页面文件不足）
- tokenizer 走本地缓存；不要开 `HF_HUB_OFFLINE=0`

---

## 6. 已知坑

| 症状 | 处理 |
|---|---|
| `Cannot find cached snapshot` | 缺 SDXL base config；已补到 HF 缓存，若删了缓存需重下（问用户） |
| `torch` DLL `shm.dll/cufft` 失败 | 杀残留 python、关掉其他吃显存进程，重试 |
| 生成偏人物/机甲 | 底模是人物向；换载具底模需用户确认下载 |
| 显存不足 | 降分辨率到 768，或减少 steps |
| 模型名含中文目录 | `--checkpoint` 用短名（如 `WonderMix`）唯一匹配 |

---

## 7. 两条路径

| 用途 | 工具 | 位置 |
|---|---|---|
| 脚本批量出图（文生图/图生图/LoRA） | 纯 diffusers | `Tools/AI/generate.py` |
| 交互式 UI、inpaint、ControlNet、节点工作流 | ComfyUI（可选） | `D:\AI\ComfyUI`，端口 8188 |

启动 ComfyUI：

```powershell
powershell -ExecutionPolicy Bypass -File Tools\AI\start_comfyui.ps1
```

- 共用同一套模型：`D:\Models`（通过 `D:\AI\ComfyUI\extra_model_paths.yaml` 挂载）
- 共用同一个 Python 环境：`D:\Tools\diffusers-env`
- 同样强制离线（tokenizer 走本地缓存）
