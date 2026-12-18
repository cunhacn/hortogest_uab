#!/usr/bin/env python3
# HORTOGEST - SISTEMA DE GESTÃO PESQUEIRA MULTI-EMPRESA
# Copyright (c) Carlos Cunha 2026
"""Logótipo do produto num só passo (PLT-RF-014).

Gera, a partir de UMA imagem (PNG quadrado ≥ 1024 px recomendado, ou SVG), todos os ficheiros de marca:

  web (src/web/public)     logo.svg (usado pelo componente <Logo>), favicon.png, icon-192.png, icon-512.png, manifest.json
  app de bordo/POS         assets/logo.png (ecrã de entrada), icon.png, adaptive-icon.png, splash.png + app.json
  (src/mobile, src/pos)    (ícone do lançador, ícone adaptativo Android e ecrã de arranque)

Uso:
    python3 tools/brand.py caminho/para/logo.png [--name "HortoGest"] [--color "#0B4F6C"] [--background "#F4F7F9"]

O logótipo de cada EMPRESA não passa por aqui: carrega-se na Gestão de Empresas e aparece no ecrã de entrada, no menu
e nas apps depois de escolhida a empresa. Este script define o logótipo por omissão (empresas sem logótipo próprio)
e os ícones das aplicações instaladas, que não podem mudar por empresa.

Requisitos: Pillow (pip install pillow). Para SVG: cairosvg (pip install cairosvg), rsvg-convert ou ImageMagick.
"""
import argparse
import base64
import io
import json
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
WEB = ROOT / "src" / "web" / "public"
APPS = [ROOT / "src" / "mobile", ROOT / "src" / "pos"]

try:
    from PIL import Image
except ImportError:  # pragma: no cover
    sys.exit("Falta o Pillow: pip install pillow")


def rasterize_svg(svg: Path, size: int) -> Image.Image:
    try:
        import cairosvg  # type: ignore
        return Image.open(io.BytesIO(cairosvg.svg2png(url=str(svg), output_width=size, output_height=size))).convert("RGBA")
    except ImportError:
        pass
    for cmd in (["rsvg-convert", "-w", str(size), "-h", str(size), str(svg)],
                ["magick", "-background", "none", "-density", "384", str(svg), "-resize", f"{size}x{size}", "png:-"],
                ["convert", "-background", "none", "-density", "384", str(svg), "-resize", f"{size}x{size}", "png:-"]):
        if shutil.which(cmd[0]):
            r = subprocess.run(cmd, capture_output=True)
            if r.returncode == 0 and r.stdout:
                return Image.open(io.BytesIO(r.stdout)).convert("RGBA")
    sys.exit("Não foi possível converter o SVG: instale cairosvg (pip install cairosvg) ou forneça um PNG 1024×1024.")


def load(src: Path, size: int = 1024) -> Image.Image:
    img = rasterize_svg(src, size) if src.suffix.lower() == ".svg" else Image.open(src).convert("RGBA")
    # quadrado centrado (sem deformar)
    w, h = img.size
    side = max(w, h)
    sq = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    sq.paste(img, ((side - w) // 2, (side - h) // 2))
    return sq.resize((size, size), Image.LANCZOS)


def save_png(img: Image.Image, path: Path, size: int, pad: float = 0.0, bg=None):
    canvas = Image.new("RGBA", (size, size), bg or (0, 0, 0, 0))
    inner = int(size * (1 - 2 * pad))
    canvas.alpha_composite(img.resize((inner, inner), Image.LANCZOS), ((size - inner) // 2, (size - inner) // 2))
    path.parent.mkdir(parents=True, exist_ok=True)
    canvas.save(path, optimize=True)


def hex_rgba(h: str):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (255,)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("image", type=Path)
    ap.add_argument("--name", default=None, help="nome da PWA/manifest (opcional)")
    ap.add_argument("--color", default="#062F40", help="cor do tema (barra do navegador/PWA)")
    ap.add_argument("--background", default="#F4F7F9", help="fundo do ecrã de arranque e do ícone adaptativo")
    a = ap.parse_args()
    if not a.image.exists():
        sys.exit(f"Ficheiro inexistente: {a.image}")
    img = load(a.image)

    # ---------------- web
    svg = a.image if a.image.suffix.lower() == ".svg" else a.image.with_suffix(".svg")
    if svg.exists():                       # versão vetorial (a mesma imagem em .svg ao lado do .png) → nítida em qualquer tamanho
        shutil.copyfile(svg, WEB / "logo.svg")
    else:  # SVG que embebe o PNG: o componente <Logo> usa sempre /logo.svg
        buf = io.BytesIO(); img.resize((512, 512), Image.LANCZOS).save(buf, "PNG", optimize=True)
        b64 = base64.b64encode(buf.getvalue()).decode()
        (WEB / "logo.svg").write_text(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512"><image width="512" height="512" href="data:image/png;base64,{b64}"/></svg>\n', encoding="utf-8")
    save_png(img, WEB / "favicon.png", 64)
    save_png(img, WEB / "icon-192.png", 192)
    save_png(img, WEB / "icon-512.png", 512)
    mf = WEB / "manifest.json"
    m = json.loads(mf.read_text(encoding="utf-8"))
    m["icons"] = [
        {"src": "/icon-192.png", "sizes": "192x192", "type": "image/png", "purpose": "any"},
        {"src": "/icon-512.png", "sizes": "512x512", "type": "image/png", "purpose": "any maskable"},
        {"src": "/logo.svg", "sizes": "any", "type": "image/svg+xml", "purpose": "any"},
    ]
    m["theme_color"] = a.color
    if a.name:
        m["name"] = a.name
    mf.write_text(json.dumps(m, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    # ---------------- apps Expo (bordo e POS)
    bg = hex_rgba(a.background)
    for app in APPS:
        assets = app / "assets"
        save_png(img, assets / "logo.png", 512)
        save_png(img, assets / "icon.png", 1024)
        save_png(img, assets / "adaptive-icon.png", 1024, pad=0.18)          # zona segura do ícone adaptativo (66 %)
        splash = Image.new("RGBA", (1284, 2778), bg)
        logo = img.resize((420, 420), Image.LANCZOS)
        splash.alpha_composite(logo, ((1284 - 420) // 2, (2778 - 420) // 2))
        splash.save(assets / "splash.png", optimize=True)
        cfg_path = app / "app.json"
        cfg = json.loads(cfg_path.read_text(encoding="utf-8"))
        ex = cfg["expo"]
        ex["icon"] = "./assets/icon.png"
        ex["splash"] = {"image": "./assets/splash.png", "resizeMode": "contain", "backgroundColor": a.background}
        ex.setdefault("android", {})["adaptiveIcon"] = {"foregroundImage": "./assets/adaptive-icon.png", "backgroundColor": a.background}
        cfg_path.write_text(json.dumps(cfg, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    print("Marca atualizada:")
    print(f"  web  → {WEB.relative_to(ROOT)}/logo.svg, favicon.png, icon-192.png, icon-512.png, manifest.json")
    for app in APPS:
        print(f"  app  → {app.relative_to(ROOT)}/assets/{{logo,icon,adaptive-icon,splash}}.png + app.json")
    print("Reconstrua o web (npx vite build) e as apps (npx expo prebuild --clean && npx expo run:android) para ver os ícones novos.")


if __name__ == "__main__":
    main()
