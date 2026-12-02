# -*- coding: utf-8 -*-
"""平面图 → 图标 全流水线。

阶段：
  1) 立体化：手绘平面图 img2img 成 3D 渲染感
  2) 三视图：基于立体图生成 正/侧/顶 三视角参考表
  3) 图标：选一视角做 img2img，合成深色星云背景 + 品质框

用法：
  python Tools/AI/plane_pipeline.py --sketch 平面图.png --out-dir D:\...\流水线

依赖：D:\Tools\diffusers-env\Scripts\python.exe、Tools/AI/generate.py
"""
import argparse
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GEN = os.path.join(HERE, "generate.py")
PY = r"D:\Tools\diffusers-env\Scripts\python.exe"
DEFAULT_CKPT = (r"D:\生图模型\通用视觉设计ProtoVision XL Release 0630 "
                r"Checkpoint模型下载网盘分享\protovisionXLHighFidelity3D_release0630Bakedvae.safetensors")


def gen(ckpt, prompt, negative, out, init=None, denoise=0.7, steps=28, cfg=6, seed=42, w=1024, h=1024):
    cmd = [PY, GEN, "--checkpoint", ckpt, "--prompt", prompt, "--negative", negative,
           "--out", out, "--width", str(w), "--height", str(h),
           "--steps", str(steps), "--cfg", str(cfg), "--seed", str(seed)]
    if init:
        cmd += ["--init-image", init, "--denoise", str(denoise)]
    print(">>", os.path.basename(out), flush=True)
    subprocess.run(cmd, check=True)


def compose_sheet(views, out, labels=("正视图", "侧视图", "顶视图")):
    from PIL import Image, ImageDraw, ImageFont
    cell, band = 512, 40
    sheet = Image.new("RGB", (cell * len(views), cell + band), (255, 255, 255))
    d = ImageDraw.Draw(sheet)
    font = ImageFont.truetype(r"C:\Windows\Fonts\Noto Sans SC Medium (TrueType).otf", 26)
    for i, p in enumerate(views):
        im = Image.open(p).convert("RGB").resize((cell, cell), Image.LANCZOS)
        sheet.paste(im, (i * cell, 0))
        d.text((i * cell + 12, cell + 8), labels[i], font=font, fill=(30, 30, 30))
    sheet.save(out)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--sketch", required=True)
    ap.add_argument("--out-dir", required=True)
    ap.add_argument("--checkpoint", default=DEFAULT_CKPT)
    ap.add_argument("--seed", type=int, default=9000)
    args = ap.parse_args()

    os.makedirs(args.out_dir, exist_ok=True)
    o = args.out_dir

    # 1. 立体化
    p3d = os.path.join(o, "01_立体化.png")
    gen(args.checkpoint,
        "3D render of a sci-fi spaceship, volumetric, isometric three-quarter view, "
        "white and cyan faceted hull, glowing cyan engine, studio lighting, soft shadows, "
        "white background, octane render, high detail, hard surface, no text",
        "flat 2d, lineart, sketch, text, watermark, background clutter, multiple ships, blurry",
        p3d, init=args.sketch, denoise=0.55, seed=args.seed)

    # 2. 三视图参考
    neg = "text, watermark, three-quarter view, perspective, background clutter, multiple ships, blurry"
    views = []
    specs = [
        ("front", "orthographic front view, spaceship nose pointing at camera, symmetric left-right, "
                  "white and cyan faceted armor, four blade wings, white background, 3D render, studio lighting"),
        ("side", "orthographic side view, spaceship profile facing left, long nose, blade wings edge-on, "
                 "white and cyan faceted armor, white background, 3D render, studio lighting"),
        ("top", "orthographic top view, spaceship seen from directly above, wings spread wide, "
                "white and cyan faceted armor, white background, 3D render, studio lighting"),
    ]
    for i, (name, prompt) in enumerate(specs):
        p = os.path.join(o, f"02_{name}.png")
        gen(args.checkpoint, prompt, neg, p, init=p3d, denoise=0.85,
            cfg=6, seed=args.seed + 1 + i)
        views.append(p)
    sheet = os.path.join(o, "03_三视图表.png")
    compose_sheet(views, sheet)

    # 3. 图标：默认用正视图视角
    icon = os.path.join(o, "04_图标.png")
    gen(args.checkpoint,
        "sci-fi spaceship game icon, top-down three-quarter view, diagonal composition, "
        "white and cyan faceted hull, four blade wings, glowing cyan engine, "
        "dark navy nebula background, neon blue frame, hand-painted game icon, high contrast, "
        "single ship, no text, one ship only",
        "text, watermark, multiple ships, three panels, white background, blurry, low quality, mecha",
        icon, init=views[0], denoise=0.6, steps=30, cfg=6.5, seed=args.seed + 10)
    print("PIPELINE_OK", o)


if __name__ == "__main__":
    sys.exit(main())
