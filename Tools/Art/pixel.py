"""python3 pixel.py <out> <width> <height> <colours> <pictures...>   Makes rendered pictures look like the drawn ones: big hard pixels, few flat colours, nothing half clear."""
import os, sys
from PIL import Image
out, W, H, N = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4]); os.makedirs(out, exist_ok=True)
for f in sys.argv[5:]:
    im = Image.open(f).convert('RGBA'); w, h = im.size; k = min(w / W, h / H); im = im.crop(((w - W * k) / 2, (h - H * k) / 2, (w + W * k) / 2, (h + H * k) / 2))
    # Mostly the pixel in the middle, so lines stay black; a little of the others, so nothing gets lost.
    near, soft = im.resize((W, H), Image.NEAREST), im.resize((W, H), Image.BOX); small = Image.blend(near, soft, .35); a = soft.getchannel('A').point(lambda v: 255 if v > 120 else 0)
    flat = small.convert('RGB').quantize(N, Image.MEDIANCUT, dither=Image.NONE).convert('RGB').convert('RGBA'); flat.putalpha(a); name = os.path.splitext(os.path.basename(f))[0]
    clear = Image.new('RGBA', (W, H)); clear.paste(flat, (0, 0), a); clear.save(os.path.join(out, name + '.png'), optimize=True)
