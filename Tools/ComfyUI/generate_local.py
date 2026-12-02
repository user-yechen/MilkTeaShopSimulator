# -*- coding: utf-8 -*-
"""不启动 ComfyUI 服务，直接在同一进程里调用 ComfyUI 的模型加载/采样代码出图。

和 generate.py 的区别：
  - generate.py：HTTP 调 8188 端口的 ComfyUI 服务（功能全，适合复杂工作流）
  - 本脚本：import comfy.* 直接跑，不起服务、不占端口（适合批处理/嵌入式调用）

仍然只用本地模型与本地 tokenizer，不联网。

用法：
  python Tools/ComfyUI/generate_local.py --prompt "..." --out Temp/comfyui/local.png
"""
import argparse
import os
import sys
import time

import torch
from PIL import Image

COMFY = r"D:\ComfyUI\ComfyUI-Installs\ComfyUI\ComfyUI"
DEFAULT_CKPT = (r"D:\ComfyUI\ShareModles\checkpoints"
                r"\角色动漫插画融合模型The WonderMix（Checkpoint大模型）网盘免费下载"
                r"\theIWondermix_v7.safetensors")

os.environ.setdefault("HF_HUB_OFFLINE", "1")
os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
ORIG_CWD = os.getcwd()
sys.path.insert(0, COMFY)
os.chdir(COMFY)

import comfy.sd          # noqa: E402
import comfy.sample       # noqa: E402


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--prompt", required=True)
    ap.add_argument("--negative", default="text, watermark, logo, low quality, blurry")
    ap.add_argument("--out", required=True)
    ap.add_argument("--checkpoint", default=DEFAULT_CKPT)
    ap.add_argument("--width", type=int, default=1024)
    ap.add_argument("--height", type=int, default=1024)
    ap.add_argument("--steps", type=int, default=28)
    ap.add_argument("--cfg", type=float, default=6.0)
    ap.add_argument("--seed", type=int, default=42)
    ap.add_argument("--sampler", default="euler")
    ap.add_argument("--scheduler", default="normal")
    args = ap.parse_args()
    orig_cwd = ORIG_CWD

    print("loading", os.path.basename(args.checkpoint))
    model, clip, vae, _ = comfy.sd.load_checkpoint_guess_config(
        args.checkpoint, output_vae=True, output_clip=True)

    pos = clip.encode_from_tokens_scheduled(clip.tokenize(args.prompt))
    neg = clip.encode_from_tokens_scheduled(clip.tokenize(args.negative))

    latent = torch.zeros([1, 4, args.height // 8, args.width // 8])
    noise = comfy.sample.prepare_noise(latent, args.seed)

    start = time.time()
    samples = comfy.sample.sample(
        model, noise, args.steps, args.cfg,
        args.sampler, args.scheduler, pos, neg, latent, denoise=1.0)
    image = vae.decode(samples)

    arr = (image[0].detach().cpu().numpy() * 255.0).clip(0, 255).astype("uint8")
    out = os.path.abspath(os.path.join(orig_cwd, args.out))
    os.makedirs(os.path.dirname(out), exist_ok=True)
    Image.fromarray(arr).save(out)
    print(f"saved {out}  {time.time() - start:.1f}s  seed={args.seed}")


if __name__ == "__main__":
    main()
