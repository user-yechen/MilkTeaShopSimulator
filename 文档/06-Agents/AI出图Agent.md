# AI 出图 Agent

> 工具：本地 ComfyUI（`http://127.0.0.1:8188`）
> 脚本：`Tools/ComfyUI/generate.py`
> 模型目录：`D:\ComfyUI\ShareModles`（**只用这里已部署的模型，不联网下载**）

---

## 0. 铁律

1. **生成前先看本地模型清单**：`python Tools/ComfyUI/generate.py --list`
2. 有匹配的模型 → 直接生成
3. **没有匹配的 → 停下来问用户是否下载**，不要偷偷去 HuggingFace / Civitai 拉
4. 训练同理：优先用本地底模；分词器走本地缓存（`HF_HUB_OFFLINE=1`）

---

## 1. 当前模型清单（2026-12-02）

| 类型 | 模型 | 能力 | 不适合 |
|---|---|---|---|
| Checkpoint | `theIWondermix_v7.safetensors`（The WonderMix，SDXL） | 动漫角色、插画、立绘、道具/场景概念 | 写实照片、飞机/载具/硬表面 |
| VAE | `pixel_space` | 内置 | — |
| LoRA | 空 | — | — |
| ControlNet | 空 | — | — |
| Upscale | 空 | — | — |

> 目录：`D:\ComfyUI\ShareModles\{checkpoints,loras,controlnet,vae,upscale_models}`

---

## 2. 任务匹配表

| 任务 | 用哪个 | 说明 |
|---|---|---|
| 角色立绘 / 人像 / 动漫插画 | WonderMix ✅ | 它的主场 |
| 奶茶店设备、道具、UI 概念图 | WonderMix ✅ | 低模/扁平风够用，提示词写 `game asset, concept art` |
| 图标（2D 道具/技能） | WonderMix ⚠️ | 能出，但容易偏人物；先试，不行再问 |
| 飞机 / 载具 / 硬表面 / 机甲 | WonderMix ❌ | 会出成人物或虫形；**必须问用户是否下载专用底模** |
| 写实照片级 | WonderMix ❌ | 同上 |

---

## 3. 生成命令

```powershell
# 列本地模型
python Tools\ComfyUI\generate.py --list

# 基础出图（--checkpoint 可以用短名，脚本会唯一匹配）
python Tools\ComfyUI\generate.py --checkpoint WonderMix `
  --prompt "..." --out 训练成果\图像\设备\x.png `
  --width 1024 --height 1024 --steps 28 --cfg 6.0 --seed 42

# 图生图（参考图 + 重绘幅度）
python Tools\ComfyUI\generate.py --checkpoint WonderMix `
  --init-image 训练成果\图像\xxx.png --denoise 0.6 `
  --prompt "..." --out ...

# 叠 LoRA（可重复，格式 名字:权重）
python Tools\ComfyUI\generate.py --checkpoint WonderMix --lora "mychar:0.8" ...
```

- 每张图会在同目录写一个同名 `.txt`：记录底模、LoRA、prompt、negative、尺寸、步数、CFG、seed
- 默认参数：1024×1024、28 步、CFG 6、euler/normal
- 中间产物放 `Temp/comfyui/`，只把成品放 `训练成果/`

---

## 4. 训练 LoRA（本地）

| 项 | 路径 |
|---|---|
| 训练脚本 | `D:\Tools\sd-scripts` |
| Python | `D:\ComfyUI\ComfyUI-Installs\ComfyUI\ComfyUI\.venv\Scripts\python.exe` |
| 数据集 | `D:\Tools\lora\train\10_mychar`（图 + 同名 `.txt` 标注） |
| 输出 | `D:\Tools\lora\out`，训练完把 `.safetensors` 放到 `ShareModles\loras` |

命令行（8GB 显存可用）：

```powershell
$env:HF_HUB_OFFLINE='1'; $env:TRANSFORMERS_OFFLINE='1'
$env:OPENBLAS_NUM_THREADS='1'; $env:OMP_NUM_THREADS='1'

python sdxl_train_network.py `
  --pretrained_model_name_or_path "<本地 SDXL 底模>" `
  --train_data_dir D:\Tools\lora\train --output_dir D:\Tools\lora\out --output_name mychar_v1 `
  --resolution 768 --network_module networks.lora --network_dim 16 --network_alpha 8 `
  --max_train_epochs 10 --train_batch_size 1 --gradient_checkpointing --cache_latents `
  --network_train_unet_only --optimizer_type Adafactor --learning_rate 1e-4 `
  --mixed_precision fp16 --no_half_vae --sdpa --max_data_loader_n_workers 0 --vae_batch_size 1
```

注意：

- **必须关掉 ComfyUI 再训练**（8GB 显存不够两边同时跑）
- 训练前确认没有残留 python 进程，否则 `torch` 会报 `WinError 1455/1114`（页面文件/内存不足）
- `--max_data_loader_n_workers 0` 能避免多进程把内存吃满
- 分词器从本地 HF 缓存读，不要联网

---

## 5. 已知坑

| 症状 | 原因 | 处理 |
|---|---|---|
| `ModuleNotFoundError: imagesize` | sd-scripts 依赖没装 | `pip install imagesize rich sentencepiece` |
| `torch` 报 `shm.dll` / `cufft` DLL 失败 | 内存/页面文件不足，或残留训练进程 | 杀掉 python，关 ComfyUI，重试 |
| HuggingFace 连接超时 | 训练脚本默认联网拉 tokenizer | 设 `HF_HUB_OFFLINE=1`、`TRANSFORMERS_OFFLINE=1` |
| 模型名带中文目录 | ComfyUI 返回的 `ckpt_name` 含子目录 | 用 `--checkpoint` 短名，脚本会唯一匹配 |
| 生成的飞机像人/虫 | 底模是人物向 | 换载具底模（需用户确认下载） |

---

## 6. 绕过 ComfyUI 服务

| 方式 | 脚本 | 说明 |
|---|---|---|
| HTTP 调 ComfyUI | `generate.py` | 功能全：LoRA、img2img、inpaint、放大 |
| **进程内直接调用** | `generate_local.py` | 不起服务、不占端口：`import comfy.*` 直接加载/采样 |
| 纯 diffusers（无 ComfyUI） | 暂无 | 需要本地 SDXL base 的 config/tokenizer 目录；当前缓存只有 CLIP-L / bigG 的 tokenizer，缺 SDXL base config，需补一次性小文件后才能用 |

`generate_local.py` 已实测可在**离线**下出图（768×768 / 6 步约 11 秒，含模型加载）。

## 7. tokenizer 离线状态

- **训练（sd-scripts）**：显式 `HF_HUB_OFFLINE=1` + `TRANSFORMERS_OFFLINE=1`，从 `%USERPROFILE%\.cache\huggingface\hub` 读 CLIP tokenizer，已验证可离线训练
- **ComfyUI**：`start_comfyui.ps1` 已默认加这两个环境变量，生成时不再联网
- 本地已有：`openai/clip-vit-large-patch14`、`laion/CLIP-ViT-bigG-14`（tokenizer 文件齐全）
- 缺：`stabilityai/stable-diffusion-xl-base-1.0` 的 config（只有走纯 diffusers 才需要）
