# -*- coding: utf-8 -*-
"""把正/侧/顶三张手绘正交图拼成严格的三视图表（不生成、不猜）。

规则：
  - 正视图、侧视图按“高度”统一缩放（同一比例）
  - 顶视图按“宽度”对齐正视图宽度
  - 三张图底边对齐（同一基准线），中轴对齐
  - 缺的视图留占位框，标注“待补”，不拿模型图冒充

用法：
  python Tools/AI/ortho_sheet.py --front 正视图.png --side 侧视图.png --top 顶视图.png --out 三视图.png
"""
import argparse
import os

from PIL import Image, ImageDraw, ImageFilter, ImageFont


def cut(path):
    """白底转透明并裁到外轮廓。"""
    im = Image.open(path).convert("RGBA")
    w, h = im.size
    px = im.load()
    a = Image.new("L", (w, h), 0)
    ap = a.load()
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            m = min(r, g, b)
            ap[x, y] = 0 if m >= 248 else (255 if m <= 232 else int((248 - m) / 16 * 255))
    im.putalpha(a.filter(ImageFilter.GaussianBlur(0.6)))
    bb = im.split()[3].getbbox()
    return im.crop(bb) if bb else im


def fit_h(im, h):
    return im.resize((max(1, int(im.width * h / im.height)), h), Image.LANCZOS)


def fit_w(im, w):
    return im.resize((w, max(1, int(im.height * w / im.width))), Image.LANCZOS)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--front", required=True)
    ap.add_argument("--side", default="")
    ap.add_argument("--top", default="")
    ap.add_argument("--out", required=True)
    ap.add_argument("--height", type=int, default=600)
    args = ap.parse_args()

    font = ImageFont.truetype(r"C:\Windows\Fonts\Noto Sans SC Medium (TrueType).otf", 28)
    small = ImageFont.truetype(r"C:\Windows\Fonts\Noto Sans SC Medium (TrueType).otf", 20)

    front = fit_h(cut(args.front), args.height)
    side = fit_h(cut(args.side), args.height) if args.side else None
    top = fit_w(cut(args.top), front.width) if args.top else None

    pad, band = 40, 60
    gap = 60
    widths = [front.width, side.width if side else front.width, top.width if top else front.width]
    heights = [front.height, side.height if side else front.height, top.height if top else int(front.width * 0.35)]
    total_w = sum(widths) + gap * 2 + pad * 2
    total_h = max(heights) + band + pad * 2

    canvas = Image.new("RGB", (total_w, total_h), (255, 255, 255))
    d = ImageDraw.Draw(canvas)
    baseline = pad + max(heights)

    labels = ["正视图", "侧视图", "顶视图"]
    cursor = pad
    for i, (img, w, h) in enumerate(zip([front, side, top], widths, heights)):
        panel_x = cursor
        if img is None:
            d.rounded_rectangle([panel_x, baseline - h, panel_x + w, baseline], radius=16,
                                outline=(180, 180, 180), width=3)
            d.text((panel_x + 20, baseline - h + 20), "待补", font=font, fill=(160, 160, 160))
        else:
            # 底边对齐、水平居中
            ox = panel_x + (w - img.width) // 2
            oy = baseline - img.height
            canvas.paste(img, (ox, oy), img)
        d.text((panel_x + 10, baseline + 18), labels[i], font=font, fill=(30, 30, 30))
        cursor += w + gap

    # 基准线
    d.line([(pad, baseline + 6), (total_w - pad, baseline + 6)], fill=(120, 180, 255), width=3)
    d.text((pad, total_h - pad + 10), "同一比例 · 底边对齐 · 中轴对齐", font=small, fill=(120, 120, 120))

    os.makedirs(os.path.dirname(os.path.abspath(args.out)), exist_ok=True)
    canvas.save(args.out)
    print("ORTHO_OK", args.out)


if __name__ == "__main__":
    main()
