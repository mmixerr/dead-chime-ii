from PIL import ImageFont
from pathlib import Path
import numpy as np, struct
glyphs=''.join(chr(i) for i in range(32,127))+''.join(chr(i) for i in range(1040,1104))+'Ёё«»“”•…—–’×№°−'
atlas=np.zeros((2048,2048),dtype='uint8')
atlas[:15,:15]=255
x,y,top=18,5,20
meta=[]
for family,size,wt in [('GolosText',68,520),('CormorantGaramond',146,620)]:
 f=ImageFont.truetype(str(Path('type')/(family+'.ttf')),size=size)
 f.set_variation_by_axes([wt])
 for ch in glyphs:
    mask,offset=f.getmask2(ch,mode='L',anchor='ls')
    w,h=mask.size
    if x+w+8>2048:x=6;y+=top+7;top=1
    top=max(h,top)
    if w*h>0:atlas[y:y+h,x:x+w]=np.asarray(mask).reshape(h,w)
    meta.append(struct.pack('<ii7f',ord(ch),size,x,y,w,h,offset[0],offset[1],f.getlength(ch)))
    x+=w+9
 print(family,y+top)
assert y+top<2047
Path('GameV2/Assets/Resources/Type/Glyphs.bytes').write_bytes(struct.pack('<i',len(meta))+b''.join(meta)+atlas.tobytes())
