"""Local handoff data checks. No Unity installation or third-party packages needed."""
from pathlib import Path
from hashlib import sha256
import struct, math, json, re
R=Path(__file__).resolve().parent
A=R/'Assets/LastConvoy'
P=A/'Resources/ConvoyLayers'
def read_json(path):
    return json.loads(path.read_text(encoding='utf-8'))
def size(path):
    with path.open('rb') as handle:
        header=handle.read(24)
    assert header[:8]==b'\x89PNG\r\n\x1a\n', path
    return struct.unpack('>II',header[16:24])
def require(condition,issue):
    if not condition: raise ValueError(issue)
manifest=R/'SHA256SUMS.txt'
if manifest.exists():
    entries=manifest.read_text(encoding='utf-8').splitlines()
    for line in entries:
        digest,name=line.split('  ',1)
        require(sha256((R/name).read_bytes()).hexdigest()==digest,'Different file: '+name)
    print('Verified contents:',len(entries))
atlas=read_json(P/'Catalog.json')
require(size(P/'Parts.png')==(atlas['width'],atlas['height'])==(2048,1552),'Parts size')
require(size(P/'BatFX.png')==(2016,1904) and size(P/'SweeperFX.png')==(2048,1280),'FX size')
pieces={p['key'] for p in atlas['entries']}
require(len(pieces)==len(atlas['entries'])==219 and len(atlas['guns'])==6,'Catalog')
for part in atlas['entries']:
    for x,w,px,d in [('x','w','px','width'), ('y','h','py','height')]:
        require(0<=part[x]<=atlas[d]-part[w] and 0<=part[px]<=part[w],part['key'])
types='scarf tail thigh shin knee shoe coat bag head arm cuff glove gun drum'.split()
for file,stride,count,bat in [('Skeleton.bytes',452,2304,False),('Bat.bytes',548,1016,True)]:
    data=(P/file).read_bytes()
    require(len(data)==stride*count,file+' length')
    for i in range(count):
        pos=i*stride
        if bat:
            trail,impact=struct.unpack_from('<hh',data,pos)
            require(-1<=trail<264 and (impact==-1 or 264<=impact<300 and (impact-264)%12<11),'FX index')
            pos+=4
        n=4 if bat else 16
        require(all(map(math.isfinite,struct.unpack_from('<%df'%n,data,pos))),'nonfinite coordinates')
        pos+=4*n
        for channel in range(22):
            t,slot,image,side=struct.unpack_from('<4B',data,pos)
            pos+=4
            require(t<13 and slot<6 and side<3,'channel')
            if bat or t<9:
                require(all(map(math.isfinite,struct.unpack_from('<5f',data,pos))),'transform')
                pos+=20
            ids=([5] if bat else range(5)) if slot==5 else ([2] if types[t]=='tail' else range(4))
            for variant in ids:
                key='%s_%d_%d'%(types[t],variant,image)
                require(key in pieces,key)
        require(pos==(i+1)*stride,'unexpected stride')
    print(file, count, 'poses')
frames=0
for stem in ('Trucker','Scarecrow','Hound','Foreman'):
    bank=read_json(A/'Enemies'/(stem+'.json'))
    n,c=bank['size'],bank['columns']
    w,h=size(A/'Enemies'/(stem+'.png'))
    require(0<=bank['pivot']<n and w==n*c and bank['ppu']==64,stem)
    rows=0
    for clip in bank['clips']:
        require(clip['row']==rows and clip['count']>0 and clip['duration']>0,stem)
        frames+=clip['count']
        rows+=math.ceil(clip['count']/c)
    require(n*rows==h,stem+' height')
require(frames==572,'frame count')
require(size(A/'World/Route07.png')==(1672,941),'map')
cuts=read_json(A/'World/AtlasRects.json')['entries']
require(len(cuts)==12,'rect count')
for box in cuts:
    w,h=size(A/'World'/(box['sheet']+'.png'))
    x,y,c,d=box['topLeftXYWH']
    require(0<=x<=w-c and 0<=y<=h-d and [x,h-y-d,c,d]==box['unityXYWH'],box['name'])
icons=read_json(A/'Items/IconIndex.json')['icons']
require(len(icons)==32 and all(size(A/'Items'/i['file'])==(32,32) for i in icons),'Item icons')
require(len(list(A.rglob('*.png')))==49,'PNG count')
for page in R.rglob('*.md'):
    for link in re.findall(r'\]\(([^)]+)\)',page.read_text(encoding='utf-8')):
        require((page.parent/link).exists(),link)
for file in re.findall(r'"(Reference/[^"]+?\.(?:png|jpg))"',(R/'ART_BOARD.html').read_text(encoding='utf-8')):
    require((R/file).is_file(),file)
print('OK | 219 parts, 572 enemy frames, 12 crops, 32 icons, 49 Unity textures. Data only, no Unity runtime test.')
