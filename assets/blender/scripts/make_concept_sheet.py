# Composites the turnaround renders into one labelled concept sheet (PIL).
# python make_concept_sheet.py <render dir> <out.png> <triangle count text>
import sys, os
from PIL import Image, ImageDraw, ImageFont
src, out, tris = sys.argv[1], sys.argv[2], sys.argv[3]
F = '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'; FB = '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def font(path, size):
    try: return ImageFont.truetype(path, size)
    except OSError: return ImageFont.load_default(size)  # DejaVu is not installed (e.g. Windows)
f_title, f_lab, f_note = font(FB, 44), font(FB, 26), font(F, 22)
views = [('front', 'FRONT'), ('three_quarter', '3/4'), ('side', 'SIDE'), ('back', 'BACK')]
ims = [Image.open(os.path.join(src, 'golfer_%s.png' % v)) for v, _ in views]
cls = [Image.open(os.path.join(src, 'golfer_%s_close.png' % v)) for v in ('front', 'three_quarter')]
w, h = ims[0].size
ch = h // 2; cls = [c.resize((int(c.width * ch / c.height), ch), Image.LANCZOS) for c in cls]
pad, top, bottom = 30, 130, 170
W = pad + 4 * w + pad + cls[0].width + pad; H = top + h + bottom
sheet = Image.new('RGBA', (W, H), (226, 232, 241, 255)); d = ImageDraw.Draw(sheet)
d.text((pad, 34), 'Long Drive King  |  Golfer concept v1  |  for approval before rigging', font=f_title, fill=(25, 35, 60))
d.text((pad, 92), 'Original character, built procedurally in Blender 5.2.3 LTS. Toon shading with outlines. A-pose, about 1.75 m. Not rigged.', font=f_note, fill=(70, 80, 100))
for i, (im, (_, lab)) in enumerate(zip(ims, views)):
    x = pad + i * w
    d.rounded_rectangle((x + 8, top, x + w - 8, top + h), 18, fill=(206, 216, 231))
    sheet.alpha_composite(im, (x, top))
    d.text((x + 24, top + 14), lab, font=f_lab, fill=(25, 35, 60))
cx = pad + 4 * w + pad
for j, c in enumerate(cls):
    y = top + j * ch
    box = (cx, y + 4, cx + c.width, y + ch - 4)
    d.rounded_rectangle(box, 18, fill=(206, 216, 231))
    layer = Image.new('RGBA', sheet.size, (0, 0, 0, 0)); layer.alpha_composite(c, (cx, y))
    mask = Image.new('L', sheet.size, 0); ImageDraw.Draw(mask).rounded_rectangle(box, 18, fill=255)
    clipped = Image.new('RGBA', sheet.size, (0, 0, 0, 0)); clipped.paste(layer, (0, 0), mask)
    alpha = Image.composite(layer, clipped, mask); sheet.alpha_composite(alpha)
d.text((cx, top - 34), 'FACE CLOSE-UPS', font=f_lab, fill=(25, 35, 60))
pal = [('Cap', '#F5F4F0'), ('Polo', '#D92B2B'), ('Trim', '#F4F1EA'), ('Shorts', '#26324D'), ('Skin', '#EDB58F'),
       ('Hair', '#5B3A24'), ('Shoes', '#F7F7F5'), ('Sole', '#8E98A3'), ('Glove, lead hand', '#FAFAF7')]
y0 = top + h + 30; x = pad
for name, hx in pal:
    d.rounded_rectangle((x, y0, x + 44, y0 + 44), 10, fill=hx, outline=(60, 60, 70), width=2)
    d.text((x + 54, y0 + 9), '%s %s' % (name, hx), font=f_note, fill=(40, 45, 60))
    x += 54 + int(d.textlength('%s %s' % (name, hx), font=f_note)) + 40
d.text((pad, y0 + 74), 'Concept mesh: %s triangles (renders only). The game mesh will be retopologised to about 12-18k triangles with an armature for the swing.' % tris,
       font=f_note, fill=(70, 80, 100))
sheet.convert('RGB').save(out, optimize=True)
print(out, sheet.size)
