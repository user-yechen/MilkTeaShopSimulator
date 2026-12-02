# -*- coding: utf-8 -*-
"""平面图 → 严格三视图 → 图标。

严格的定义：正/侧/顶三张图必须来自同一套正交手绘（或同一 3D 模型的正交渲染），
拼版时只做缩放与对齐，不做生成、不猜视角。缺的视图留“待补”，不拿模型图冒充。

用法：
  # 只有正视图：先出立体化 + 占位三视图 + 图标
  python Tools/AI/plane_pipeline.py --front 正视图.png --out-dir D:\out

  # 补了侧视图/顶视图：直接拼严格三视图
  python Tools/AI/plane_pipeline.py --front 正视图.png --side 侧视图.png --top 顶视图.png --out-dir D:\out
"""
import argparse
import os
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
GEN = os.path.join(HERE, "generate.py")
ORTHO = os.path.join(HERE, "ortho_sheet.py")
PY = r"D:\Tools\diffusers-env\Scripts\python.exe"
DEFAULT_CKPT = (r"D:\生图模型\通用视觉设计ProtoVision XL Release 0630 "
                r"Checkpoint模型下载网盘分享\protovisionXLHighFidelity3D_release0630Bakedvae.safetensors")


def run(cmd):
    print(">>", " ".join(os.path.basename(c) if i == 1 else c for i, c in enumerate(cmd)), flush=True)
    subprocess.run(cmd, check=True)


def gen(ckpt, prompt, negative, out, init=None, denoise=0.6, steps=28, cfg=6, seed=42):
    cmd = [PY, GEN, "--checkpoint", ckpt, "--prompt", prompt, "--negative", negative,
           "--out", out, "--width", "1024", "--height", "1024",
           "--steps", str(steps), "--cfg", str(cfg), "--seed", str(seed)]
    if init:
        cmd += ["--init-image", init, "--denoise", str(denoise)]
    run(cmd)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--front", required=True)
    ap.add_argument("--side", default="")
    ap.add_argument("--top", default="")
    ap.add_argument("--out-dir", required=True)
    ap.add_argument("--checkpoint", default=DEFAULT_CKPT)
    ap.add_argument("--seed", type=int, default=9000)
    ap.add_argument("--no-3d", action="store_true", help="跳过立体化")
    args = ap.parse_args()

    os.makedirs(args.out_dir, exist_ok=True)
    o = args.out_dir
    p3d = os.path.join(o, "01_立体化.png")

    if not args.no_3d:
        gen(args.checkpoint,
            "3D render of a sci-fi spaceship, volumetric, isometric three-quarter view, "
            "white and cyan faceted hull, glowing cyan engine, studio lighting, soft shadows, "
            "white background, octane render, high detail, hard surface, no text",
            "flat 2d, lineart, sketch, text, watermark, background clutter, multiple ships, blurry",
            p3d, init=args.front, denoise=0.55, seed=args.seed)

    sheet = os.path.join(o, "02_严格三视图.png")
    cmd = [PY, ORTHO, "--front", args.front, "--out", sheet]
    if args.side:
        cmd += ["--side", args.side]
    if args.top:
        cmd += ["--top", args.top]
    run(cmd)

    icon = os.path.join(o, "03_图标.png")
    gen(args.checkpoint,
        "sci-fi spaceship game icon, top-down three-quarter view, diagonal composition, "
        "white and cyan faceted hull, four blade wings, glowing cyan engine, "
        "dark navy nebula background, neon blue frame, hand-painted game icon, high contrast, "
        "single ship, no text, one ship only",
        "text, watermark, multiple ships, three panels, white background, blurry, low quality, mecha",
        icon, init=args.front, denoise=0.6, steps=30, cfg=6.5, seed=args.seed + 10)

    print("PIPELINE_OK", o)


if __name__ == "__main__":
    sys.exit(main())
