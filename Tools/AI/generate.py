# -*- coding: utf-8 -*-
"""本地纯 diffusers 出图（不依赖 ComfyUI）。

模型目录：D:\\Models（checkpoints / loras / vae / upscale_models）
tokenizer：本地 HF 缓存，强制离线（HF_HUB_OFFLINE=1）

用法：
  python Tools/AI/generate.py --list
  python Tools/AI/generate.py --prompt "..." --out 训练成果/图像/x.png
  python Tools/AI/generate.py --prompt "..." --init-image ref.png --denoise 0.6 --out ...
  python Tools/AI/generate.py --prompt "..." --lora "mychar:0.8" --out ...
"""
import argparse
import os
import random
import time

os.environ.setdefault("HF_HUB_OFFLINE", "1")
os.environ.setdefault("TRANSFORMERS_OFFLINE", "1")
os.environ.setdefault("HF_HUB_DISABLE_TELEMETRY", "1")

import torch
from PIL import Image

MODELS = r"D:\Models"


def scan(sub, exts=(".safetensors", ".ckpt", ".pt")):
    root = os.path.join(MODELS, sub)
    out = []
    for dirpath, _, files in os.walk(root):
        for f in files:
            if f.lower().endswith(exts):
                out.append(os.path.join(dirpath, f))
    return sorted(out)


def short(path):
    return os.path.relpath(path, MODELS).replace("\\", "/")


def resolve(name, paths, kind):
    if not name:
        if not paths:
            raise SystemExit(f"{kind} 为空：检查 {MODELS}")
        return paths[0]
    if os.path.isfile(name):
        return name
    low = name.lower()
    matches = [p for p in paths if low in short(p).lower()]
    if len(matches) == 1:
        return matches[0]
    if not matches:
        raise SystemExit(f"找不到 {kind}「{name}」。可用：\n  " + "\n  ".join(short(p) for p in paths))
    raise SystemExit(f"{kind}「{name}」匹配到多个：\n  " + "\n  ".join(short(p) for p in matches))


def list_models():
    for title, sub in [("Checkpoints", "checkpoints"), ("LoRA", "loras"),
                       ("VAE", "vae"), ("Upscale", "upscale_models")]:
        items = scan(sub)
        print(f"== {title} ==")
        for it in items:
            print("  " + short(it))
        if not items:
            print("  (空)")
    print("\n模型目录：" + MODELS)


def prepare_lora(path, squeeze=False):
    """SDXL 的 diffusers 需要把 1x1 conv 压成 linear；SD1.5 保持原样。"""
    if not squeeze:
        return path
    from safetensors.torch import load_file, save_file
    sd = load_file(path)
    changed = False
    for k, v in list(sd.items()):
        if v.ndim == 4 and v.shape[-1] == 1 and v.shape[-2] == 1:
            sd[k] = v.squeeze(-1).squeeze(-1)
            changed = True
    if not changed:
        return path
    out = path + ".linear.safetensors"
    save_file(sd, out)
    return out


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--prompt", default="")
    ap.add_argument("--negative", default="text, watermark, logo, low quality, blurry, extra objects")
    ap.add_argument("--out", default="")
    ap.add_argument("--checkpoint", default="")
    ap.add_argument("--arch", default="auto", choices=["auto", "sdxl", "sd15"])
    ap.add_argument("--lora", action="append", default=[], help="名字:权重，可重复")
    ap.add_argument("--init-image", default="")
    ap.add_argument("--denoise", type=float, default=0.6)
    ap.add_argument("--width", type=int, default=1024)
    ap.add_argument("--height", type=int, default=1024)
    ap.add_argument("--steps", type=int, default=28)
    ap.add_argument("--cfg", type=float, default=6.0)
    ap.add_argument("--seed", type=int, default=42)
    ap.add_argument("--list", action="store_true")
    args = ap.parse_args()

    if args.list:
        list_models()
        return
    if not args.prompt or not args.out:
        raise SystemExit("需要 --prompt 和 --out")

    ckpt = resolve(args.checkpoint, scan("checkpoints"), "底模")

    from diffusers import (StableDiffusionXLPipeline, StableDiffusionXLImg2ImgPipeline,
                           StableDiffusionPipeline, StableDiffusionImg2ImgPipeline)

    print("loading", short(ckpt), flush=True)
    t0 = time.time()
    kind = args.arch
    if kind in ("auto", "sdxl"):
        try:
            pipe = StableDiffusionXLPipeline.from_single_file(
                ckpt, torch_dtype=torch.float16, local_files_only=True, use_safetensors=True)
            kind = "sdxl"
        except Exception as e:
            if args.arch == "sdxl":
                raise
            print("SDXL 加载失败，改试 SD1.5：", e, flush=True)
            kind = "sd15"

    if kind == "sd15":
        pipe = StableDiffusionPipeline.from_single_file(
            ckpt, torch_dtype=torch.float16, local_files_only=True, use_safetensors=True,
            safety_checker=None, requires_safety_checker=False)
        print("arch: sd15", flush=True)
    else:
        print("arch: sdxl", flush=True)

    pipe.enable_model_cpu_offload()
    pipe.vae.enable_slicing()

    # LoRA（本地文件）
    loras = []
    for spec in args.lora:
        name, weight = spec, ""
        # 支持 Windows 绝对路径：只在最后一个冒号且后面是数字时拆权重
        if ":" in spec:
            head, tail = spec.rsplit(":", 1)
            try:
                float(tail)
                name, weight = head, tail
            except ValueError:
                pass
        path = resolve(name, scan("loras"), "LoRA")
        loras.append((path, float(weight) if weight else 0.8))
        print("lora", short(path), loras[-1][1], flush=True)
    if loras:
        names, weights = [], []
        for i, (path, w) in enumerate(loras):
            adapter = f"lora{i}"
            pipe.load_lora_weights(prepare_lora(path, kind == "sdxl"), adapter_name=adapter)
            names.append(adapter)
            weights.append(w)
        pipe.set_adapters(names, adapter_weights=weights)

    gen = torch.Generator("cuda").manual_seed(args.seed)
    start = time.time()

    if args.init_image:
        init = Image.open(args.init_image).convert("RGB").resize((args.width, args.height), Image.LANCZOS)
        Img2Img = StableDiffusionXLImg2ImgPipeline if kind == "sdxl" else StableDiffusionImg2ImgPipeline
        img2img = Img2Img(**pipe.components)
        result = img2img(
            prompt=args.prompt, negative_prompt=args.negative, image=init,
            strength=args.denoise, num_inference_steps=args.steps,
            guidance_scale=args.cfg, generator=gen).images[0]
    else:
        result = pipe(
            prompt=args.prompt, negative_prompt=args.negative,
            width=args.width, height=args.height, num_inference_steps=args.steps,
            guidance_scale=args.cfg, generator=gen).images[0]

    out = os.path.abspath(args.out)
    os.makedirs(os.path.dirname(out), exist_ok=True)
    result.save(out)

    with open(os.path.splitext(out)[0] + ".txt", "w", encoding="utf-8") as f:
        f.write(f"checkpoint: {short(ckpt)}\nlora: {[(short(p), w) for p, w in loras]}\n"
                f"prompt: {args.prompt}\nnegative: {args.negative}\n"
                f"size: {args.width}x{args.height}\nsteps: {args.steps}\ncfg: {args.cfg}\nseed: {args.seed}\n"
                f"init: {args.init_image}\ndenoise: {args.denoise}\n")

    print(f"saved {out}  total {time.time() - t0:.1f}s (sampling {time.time() - start:.1f}s) seed={args.seed}")


if __name__ == "__main__":
    main()
