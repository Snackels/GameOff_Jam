import sys, os
from PIL import Image, ImageFilter

def flat_rgb(rgb, colors, scale, median, passes):
    w, h = rgb.size
    if scale <= 0:
        scale = max(2, min(w, h) // 100)
    sw, sh = max(8, w // scale), max(8, h // scale)
    small = rgb.resize((sw, sh), Image.LANCZOS)
    for _ in range(passes):
        small = small.filter(ImageFilter.MedianFilter(median))
    pal = small.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, kmeans=6, dither=Image.Dither.NONE)
    q = pal.convert("RGB").filter(ImageFilter.ModeFilter(3))
    big = q.resize((w, h), Image.BICUBIC)
    out = big.quantize(palette=pal, dither=Image.Dither.NONE).convert("RGB")
    return out.filter(ImageFilter.ModeFilter(7))

def flatten(src, dst, colors, scale, median, passes, tile):
    im = Image.open(src).convert("RGBA")
    r, g, b, a = im.split()
    rgb = Image.merge("RGB", (r, g, b))
    w, h = im.size
    if tile:
        big = Image.new("RGB", (w * 3, h * 3))
        for i in range(3):
            for j in range(3):
                big.paste(rgb, (i * w, j * h))
        q = flat_rgb(big, colors, scale, median, passes).crop((w, h, 2 * w, 2 * h))
        a2 = a
    else:
        q = flat_rgb(rgb, colors, scale, median, passes)
        sc = scale if scale > 0 else max(2, min(w, h) // 100)
        a2 = a.resize((max(8, w // sc), max(8, h // sc)), Image.LANCZOS).resize((w, h), Image.BICUBIC)
        a2 = a2.filter(ImageFilter.MedianFilter(5)).point(lambda v: 255 if v > 120 else 0)
    Image.merge("RGBA", (*q.split(), a2)).save(dst)

if __name__ == "__main__":
    src_root, dst_root = sys.argv[1], sys.argv[2]
    colors, scale, median, passes = int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6])
    only = set(sys.argv[7:])
    for dp, _, fs in os.walk(src_root):
        for f in fs:
            if not f.lower().endswith(".png") or (only and f not in only):
                continue
            s = os.path.join(dp, f)
            rel = os.path.relpath(s, src_root)
            d = os.path.join(dst_root, rel)
            os.makedirs(os.path.dirname(d), exist_ok=True)
            flatten(s, d, colors, scale, median, passes, os.path.basename(dp) == "ground")
            print(rel)
