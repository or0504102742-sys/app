from pathlib import Path
from collections import deque
from PIL import Image
import sys

root = Path(sys.argv[1] if len(sys.argv) > 1 else "src/Assets")
for name in ("buds3fe-case.webp", "buds3fe-white.webp"):
    source = root / name
    if not source.exists():
        raise SystemExit(f"Missing artwork: {source}")
    image = Image.open(source).convert("RGBA")
    pixels = image.load()
    width, height = image.size
    seen = bytearray(width * height)
    queue = deque()

    def is_background(x, y):
        r, g, b, _ = pixels[x, y]
        return min(r, g, b) >= 238 and max(r, g, b) - min(r, g, b) <= 24

    # Remove only near-white pixels connected to the image border. This keeps
    # similarly bright details inside the actual earbud/case silhouette.
    for x in range(width):
        for y in (0, height - 1):
            i = y * width + x
            if not seen[i] and is_background(x, y):
                seen[i] = 1
                queue.append((x, y))
    for y in range(height):
        for x in (0, width - 1):
            i = y * width + x
            if not seen[i] and is_background(x, y):
                seen[i] = 1
                queue.append((x, y))

    while queue:
        x, y = queue.popleft()
        pixels[x, y] = (0, 0, 0, 0)
        for nx, ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
            if 0 <= nx < width and 0 <= ny < height:
                i = ny * width + nx
                if not seen[i] and is_background(nx, ny):
                    seen[i] = 1
                    queue.append((nx, ny))

    # Feather a narrow edge fringe to avoid white halos on the dark UI.
    edge = Image.new("L", (width, height), 0)
    ep = edge.load()
    for y in range(height):
        for x in range(width):
            if pixels[x, y][3] == 0:
                continue
            near = False
            for nx, ny in ((x-1,y),(x+1,y),(x,y-1),(x,y+1)):
                if 0 <= nx < width and 0 <= ny < height and pixels[nx, ny][3] == 0:
                    near = True
                    break
            if near:
                r, g, b, a = pixels[x, y]
                if min(r, g, b) > 220 and max(r, g, b) - min(r, g, b) < 30:
                    pixels[x, y] = (r, g, b, 170)

    output = root / (source.stem + ".png")
    image.save(output, "PNG", optimize=True)
    print(f"Prepared transparent artwork: {output} ({width}x{height})")
