# -*- coding: utf-8 -*-
"""
把 SVG 工具图标渲染成 PNG（16/32/64），供工具箱 UI 嵌入资源与 CUIx 菜单使用。
SVG 源文件在 src/CadToolbox/Resources/svg/，改图标只改 SVG，重跑本脚本。

用法（仓库根目录）：
    python tools/render_icons.py
依赖（任一即可）：
    pip install cairosvg        # 推荐
    或系统装 resvg / rsvg-convert / ffmpeg（含 librsvg）命令行
输出：src/CadToolbox/Resources/<name>-16.png / -32.png / -64.png
"""
import os
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SVG_DIR = os.path.join(ROOT, "src", "CadToolbox", "Resources", "svg")
OUT_DIR = os.path.join(ROOT, "src", "CadToolbox", "Resources")
SIZES = (16, 32, 64)


def render_cairosvg(svg_path, png_path, size):
    import cairosvg
    cairosvg.svg2png(url=svg_path, write_to=png_path,
                     output_width=size, output_height=size)


def render_cli(tool, svg_path, png_path, size):
    if tool == "resvg":
        cmd = ["resvg", "-w", str(size), "-h", str(size), svg_path, png_path]
    elif tool == "ffmpeg":  # ffmpeg 自带 librsvg 解码器
        cmd = ["ffmpeg", "-y", "-hide_banner", "-loglevel", "error",
               "-i", svg_path, "-vf", f"scale={size}:{size}:flags=lanczos",
               "-frames:v", "1", png_path]
    else:  # rsvg-convert
        cmd = ["rsvg-convert", "-w", str(size), "-h", str(size),
               svg_path, "-o", png_path]
    subprocess.run(cmd, check=True)


def main():
    try:
        import cairosvg  # noqa: F401
        method = "cairosvg"
    except ImportError:
        method = next((t for t in ("resvg", "rsvg-convert", "ffmpeg")
                       if shutil.which(t)), None)
    if method is None:
        print("没有可用的 SVG 渲染器，请先安装：pip install cairosvg")
        sys.exit(1)

    svgs = sorted(f for f in os.listdir(SVG_DIR) if f.endswith(".svg"))
    if not svgs:
        print(f"{SVG_DIR} 下没有 SVG 文件")
        sys.exit(1)

    for svg in svgs:
        name = svg[:-4]
        for size in SIZES:
            out = os.path.join(OUT_DIR, f"{name}-{size}.png")
            if method == "cairosvg":
                render_cairosvg(os.path.join(SVG_DIR, svg), out, size)
            else:
                render_cli(method, os.path.join(SVG_DIR, svg), out, size)
            print(f"{name}-{size}.png")
    print(f"完成：{len(svgs)} 个图标 × {len(SIZES)} 尺寸（{method}）")
    print("之后重跑 python tools/build_cuix.py 生成带新图标的菜单。")


if __name__ == "__main__":
    main()
