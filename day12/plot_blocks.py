"""Expand every room once (5x5 mundane rooms) and show how the left border connects to the right border.

Colors: black = wall, white = free, light green = free cell on some left->right walk,
dark green = cell on some shortest left->right path.
Usage: python plot_blocks.py [input_file ...]   (default: test_input.txt and input.txt)
"""
import sys
from collections import deque
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

BLACK, WHITE, LIGHT, DARK, GRID = (0, 0, 0), (255, 255, 255), (150, 220, 150), (0, 130, 0), (170, 170, 220)
INF = 1 << 60


def parse(path):
    blocks = [b for b in Path(path).read_text(encoding="utf-8-sig").replace("\r", "").split("\n\n") if b.strip()]
    rooms = {}
    for i in range(0, len(blocks), 3):
        name = blocks[i].strip().split('"')[1]
        rooms[name] = ([l for l in blocks[i + 1].split("\n") if l], [l for l in blocks[i + 2].split("\n") if l])
    return rooms


def expand_once(rooms, name):
    rec, _ = rooms[name]
    mun = {k: np.array([list(l) for l in v[1]]) for k, v in rooms.items()}
    return np.concatenate([np.concatenate([mun[ch] for ch in row], axis=1) for row in rec], axis=0) == "."


def bfs(free, sources):
    h, w = free.shape
    dist = np.full((h, w), INF, dtype=np.int64)
    queue = deque()
    for s in sources:
        dist[s] = 0
        queue.append(s)
    while queue:
        r, c = queue.popleft()
        for nr, nc in ((r, c + 1), (r + 1, c), (r, c - 1), (r - 1, c)):
            if 0 <= nr < h and 0 <= nc < w and free[nr, nc] and dist[nr, nc] == INF:
                dist[nr, nc] = dist[r, c] + 1
                queue.append((nr, nc))
    return dist


def count_shortest(free, dist_left, sources):
    # number of shortest paths from any left opening to every cell, processed in BFS-layer order
    h, w = free.shape
    counts = np.zeros((h, w), dtype=object)
    for s in sources:
        counts[s] = 1
    cells = sorted(zip(*np.nonzero(dist_left < INF)), key=lambda p: dist_left[p])
    for r, c in cells:
        if dist_left[r, c] == 0:
            continue
        counts[r, c] = sum(counts[nr, nc] for nr, nc in ((r, c + 1), (r + 1, c), (r, c - 1), (r - 1, c))
                           if 0 <= nr < h and 0 <= nc < w and dist_left[nr, nc] == dist_left[r, c] - 1)
    return counts


def analyse(free):
    h, w = free.shape
    left = [(r, 0) for r in range(h) if free[r, 0]]
    right = [(r, w - 1) for r in range(h) if free[r, w - 1]]
    dl, dr = bfs(free, left), bfs(free, right)
    best = min([dl[p] for p in right] + [INF])
    spans = (dl < INF) & (dr < INF)
    shortest = spans & (dl + dr == best)
    # opening-to-opening distances
    matrix = []
    for s in left:
        d = bfs(free, [s])
        matrix.append([int(d[t]) if d[t] < INF else None for t in right])
    total = None
    if best < INF:
        total = int(sum(count_shortest(free, dl, left)[p] for p in right if dl[p] == best))
    return dict(left=left, right=right, best=best, spans=spans, shortest=shortest, matrix=matrix, paths=total)


def render(free, info, room_size, scale):
    h, w = free.shape
    img = np.zeros((h, w, 3), dtype=np.uint8)
    img[free] = WHITE
    img[info["spans"]] = LIGHT
    img[info["shortest"]] = DARK
    image = Image.fromarray(img).resize((w * scale, h * scale), Image.NEAREST)
    draw = ImageDraw.Draw(image)
    for k in range(room_size, h, room_size):
        draw.line([(0, k * scale), (w * scale, k * scale)], fill=GRID)
        draw.line([(k * scale, 0), (k * scale, h * scale)], fill=GRID)
    return image


def report(name, info, h):
    mid = h // 2
    rows = lambda cells: [r for r, _ in cells]
    connected_left = sorted({r for i, (r, _) in enumerate(info["left"]) if any(v is not None for v in info["matrix"][i])})
    connected_right = sorted({info["right"][j][0] for j in range(len(info["right"])) if any(row[j] is not None for row in info["matrix"])})
    lines = [f"Room {name}: left openings (rows) {rows(info['left'])}, right openings {rows(info['right'])}"]
    if info["best"] >= INF:
        lines.append("  no left->right path at all")
        return lines
    lines.append(f"  shortest left->right = {info['best']}, number of distinct shortest paths = {info['paths']}")
    lines.append(f"  left openings that reach the right border: {connected_left}")
    lines.append(f"  right openings reachable from the left border: {connected_right}")
    lines.append(f"  middle row is {mid}; connected openings away from the middle: "
                 f"left {[r for r in connected_left if r != mid]}, right {[r for r in connected_right if r != mid]}")
    lines.append("  opening-to-opening distances (rows = left openings, cols = right openings, - = no path):")
    for r, row in zip(rows(info["left"]), info["matrix"]):
        lines.append(f"    left {r:>3}: " + " ".join("-" if v is None else str(v) for v in row))
    return lines


def main():
    here = Path(__file__).parent
    inputs = [Path(a) for a in sys.argv[1:]] or [here / "test_input.txt", here / "input.txt"]
    for path in inputs:
        if not path.exists():
            continue
        rooms = parse(path)
        out = here / "blocks" / path.stem
        out.mkdir(parents=True, exist_ok=True)
        report_lines, images = [], []
        for name in rooms:
            free = expand_once(rooms, name)
            size = len(rooms[name][1])
            info = analyse(free)
            scale = max(3, 600 // free.shape[0])
            image = render(free, info, size, scale)
            image.save(out / f"room_{name if name.isalnum() else ord(name)}{'_upper' if name.isupper() else ''}.png")
            images.append(image)
            report_lines += report(name, info, free.shape[0]) + [""]
        (out / "report.txt").write_text("\n".join(report_lines), encoding="utf-8")
        if len(images) <= 6:
            pad = 10
            sheet = Image.new("RGB", (sum(i.width for i in images) + pad * (len(images) + 1), max(i.height for i in images) + 2 * pad), (120, 120, 120))
            x = pad
            for image in images:
                sheet.paste(image, (x, pad))
                x += image.width + pad
            sheet.save(out / "all_rooms.png")
        print(f"{path.name}: wrote {len(images)} rooms to {out}")


if __name__ == "__main__":
    main()
