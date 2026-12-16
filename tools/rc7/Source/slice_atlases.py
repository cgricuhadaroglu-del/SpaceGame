"""Extract the authored atlases, with consistent anchors for animated families."""
from pathlib import Path
from PIL import Image
import numpy as np
import json, shutil
root=Path(__file__).resolve().parent.parent
source=root/'art'; output=root/'assets196';output.mkdir(exist_ok=True)
families={'ships':(4,6),'portraits':(6,6),'icons':(6,6),'planets':(4,3),
          **{x:(4,4) for x in ('crew','fx','glow','jets','parts','rocks','rooms','world')}}
frames={}
for name,(cols,rows) in families.items():
    im=Image.open(source/f'{name}.png').convert('RGBA')
    directory=output/name; directory.mkdir(exist_ok=True); records=[]
    for row in range(rows):
        for col in range(cols):
            i=row*cols+col
            tile=im.crop((round(col*im.width/cols),round(row*im.height/rows),
                          round((col+1)*im.width/cols),round((row+1)*im.height/rows)))
            arr=np.array(tile)
            # Remove faint background residue left by atlas generation; retain soft VFX.
            cutoff=6 if name in ('glow','fx','jets') else 17
            arr[:,:,3][arr[:,:,3]<cutoff]=0
            tile=Image.fromarray(arr)
            if name not in ('crew','fx','glow','rooms','portraits'):
                # Keep the visible authored art, removing only transparent margin.
                bbox=Image.fromarray((arr[:,:,3] > (24 if name in ('jets',) else 42)).astype('uint8')).getbbox()
                if bbox:
                    p=4
                    tile=tile.crop((max(0,bbox[0]-p),max(0,bbox[1]-p),
                                 min(tile.width,bbox[2]+p),min(tile.height,bbox[3]+p)))
            # Separate images avoid atlas bleed during rotation and filtering.
            if not tile.getchannel('A').getbbox(): raise ValueError(f'Empty {name}/{i}')
            path=directory/f'{i:02}.png';tile.save(path,optimize=True)
            records.append({'index':i,'file':f'{name}/{i:02}.png','width':tile.width,'height':tile.height})
    frames[name]=records
shutil.copyfile(source/'sky.png',output/'sky.png')
frames['sky']=[{'index':0,'file':'sky.png','width':1672,'height':941}]
(output/'frames.json').write_text(json.dumps(frames,indent=2))
print('Authored frames:',sum(map(len,frames.values())))
