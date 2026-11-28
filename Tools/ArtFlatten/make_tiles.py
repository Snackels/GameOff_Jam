import os, sys
from PIL import Image

T = 256

def boxes(im, min_size=16):
    a = im.split()[3]
    w, h = im.size
    px = a.load()
    cols = [any(px[x, y] > 8 for y in range(0, h, 2)) for x in range(w)]
    spans = []
    x = 0
    while x < w:
        if cols[x]:
            s = x
            while x < w and cols[x]:
                x += 1
            spans.append((s, x))
        x += 1
    out = []
    for x0, x1 in spans:
        rows = [any(px[x, y] > 8 for x in range(x0, x1, 2)) for y in range(h)]
        y = 0
        while y < h:
            if rows[y]:
                s = y
                while y < h and rows[y]:
                    y += 1
                if x1 - x0 >= min_size and y - s >= min_size:
                    out.append((x0, s, x1, y))
            y += 1
    out.sort(key=lambda b: (b[1] // 40, b[0]))
    return out

def sheet(blocks, cols_px):
    rows = []
    row, rw, rh = [], 0, 0
    for img in blocks:
        if rw + img.width > cols_px and row:
            rows.append((row, rh))
            row, rw, rh = [], 0, 0
        row.append(img)
        rw += img.width
        rh = max(rh, img.height)
    if row:
        rows.append((row, rh))
    H = sum(h for _, h in rows)
    out = Image.new("RGBA", (cols_px, H), (0, 0, 0, 0))
    y = 0
    for r, h in rows:
        x = 0
        for img in r:
            out.paste(img, (x, y))
            x += img.width
        y += h
    return out

def main(env, dst):
    os.makedirs(dst, exist_ok=True)
    g = lambda p: Image.open(os.path.join(env, p)).convert("RGBA")
    ground = [g("ground/cobble_tile_A.png").resize((512, 512), Image.LANCZOS),
              g("ground/cobble_tile_B.png").resize((512, 512), Image.LANCZOS),
              g("ground/stone_floor_big.png").resize((512, 512), Image.LANCZOS),
              g("ground/stone_floor_tile.png").resize((256, 256), Image.LANCZOS)]
    sheet(ground, 1792).save(os.path.join(dst, "ground_tiles.png"))

    variants = []
    cv = g("ground/cobble_variants.png")
    for b in boxes(cv):
        variants.append(cv.crop(b).resize((512, 512), Image.LANCZOS))
    fb = g("cathedral/floor_tiles_big.png")
    for b in boxes(fb):
        variants.append(fb.crop(b).resize((512, 512), Image.LANCZOS))
    fs = g("cathedral/floor_tiles_small.png")
    small = [fs.crop(b).resize((256, 256), Image.LANCZOS) for b in boxes(fs)]
    big_sheet = sheet(variants, 512 * 4)
    small_sheet = sheet(small, 256 * 6)
    W = max(big_sheet.width, small_sheet.width)
    fv = Image.new("RGBA", (W, big_sheet.height + small_sheet.height), (0, 0, 0, 0))
    fv.paste(big_sheet, (0, 0))
    fv.paste(small_sheet, (0, big_sheet.height))
    fv.save(os.path.join(dst, "floor_variants.png"))
    print("variants", len(variants), "small", len(small))

    def wall(img, rows_n):
        bb = img.getbbox()
        img = img.crop(bb)
        h = rows_n * T
        w = max(T, round(img.width * h / img.height / T) * T)
        return img.resize((w, h), Image.LANCZOS)
    tomb = g("cathedral/wall_tomb_big.png").crop((200, 170, 1420, 1060))
    walls = [wall(g("cathedral/brick_wall_strips.png"), 3),
             wall(g("cathedral/wall_bones.png"), 2),
             wall(tomb, 4)]
    W = max(w.width for w in walls)
    out = Image.new("RGBA", (W, sum(w.height for w in walls)), (0, 0, 0, 0))
    y = 0
    for w in walls:
        out.paste(w, (0, y))
        print("wall", w.size)
        y += w.height
    out.save(os.path.join(dst, "wall_tiles.png"))

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
