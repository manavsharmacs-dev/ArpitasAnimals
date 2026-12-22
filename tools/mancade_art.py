"""Generates the rough P0 Mancade sprites. Pure stdlib (no Pillow here). Run from the repo root: python3 -I tools/mancade_art.py
Palette: cottage_room.png outline/wood/rose/gold + arcade-only screen colours."""
import zlib, struct, os
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'src', 'App', 'Art', 'mancade')
def C(h): return (int(h[1:3],16), int(h[3:5],16), int(h[5:7],16), 255)
LINE=C('#3a2630'); DARK=C('#2a1a1e'); WOOD=C('#b5764a'); WOODD=C('#8a5232'); WOODL=C('#cb8f5c')
ROSE=C('#e4697a'); GOLD=C('#e0a93c'); CREAM=C('#fff7ea'); RED=C('#b8283e'); REDL=C('#d9495c')
NIGHT=C('#2a1830'); MID=C('#4a2850'); GLOW=C('#ff9ec0'); LOCK=C('#f0e2da'); LOCKL=C('#c8aaa0'); LOCKT=C('#aa8c82')
BANANA=C('#ffe08a'); T=(0,0,0,0)

class Img:
    def __init__(s,w,h): s.w,s.h=w,h; s.p=[[T]*w for _ in range(h)]
    def px(s,x,y,c):
        if 0<=x<s.w and 0<=y<s.h: s.p[y][x]=c
    def rect(s,x,y,w,h,c):
        for j in range(y,y+h):
            for i in range(x,x+w): s.px(i,j,c)
    def blit(s,o,ox,oy):
        for j in range(o.h):
            for i in range(o.w):
                if o.p[j][i][3]: s.px(ox+i,oy+j,o.p[j][i])
def png(img,path):
    raw=b''.join(b'\x00'+b''.join(bytes(p) for p in row) for row in img.p)
    def ch(t,d): c=struct.pack('>I',len(d))+t+d; return c+struct.pack('>I',zlib.crc32(t+d)&0xffffffff)
    open(path,'wb').write(b'\x89PNG\r\n\x1a\n'+ch(b'IHDR',struct.pack('>IIBBBBB',img.w,img.h,8,6,0,0,0))+ch(b'IDAT',zlib.compress(raw,9))+ch(b'IEND',b''))
def strip(frames):
    s=Img(sum(f.w for f in frames),frames[0].h); x=0
    for f in frames: s.blit(f,x,0); x+=f.w
    return s
def heart(img,x,y,c):  # 5x4 heart
    for dx,dy in [(0,0),(1,0),(3,0),(4,0),(0,1),(1,1),(2,1),(3,1),(4,1),(1,2),(2,2),(3,2),(2,3)]: img.px(x+dx,y+dy,c)
def hearts8(full):
    im=Img(8,8); rows=["01100110","11111111","11111111","11111111","01111110","00111100","00011000","00000000"]
    for y,r in enumerate(rows):
        for x,ch in enumerate(r):
            if ch=='1': im.px(x,y,(RED if full else LOCKL))
    # outline
    for y in range(8):
        for x in range(8):
            if im.p[y][x][3]==0 and any(0<=x+a<8 and 0<=y+b<8 and im.p[y+b][x+a][3] for a,b in [(1,0),(-1,0),(0,1),(0,-1)]): im.px(x,y,LINE)
    if full: im.px(2,1,REDL); im.px(1,1,CREAM)
    return im

# ---------- cabinet: 26x35 cell = Cabinet.Bounds (104x140 at 4x) in CottageUi's 960x600 room ----------
CW,CH=26,35
def cabinet(screen=NIGHT,icon=GLOW,lights=(GOLD,REDL),press=False,flash=False,popheart=False,banana=False):
    im=Img(CW,CH); b=Img(24,34)
    for y in range(34):
        for x in range(24):
            if 1<=x<=22 and 1<=y<=33 and not (y==1 and (x<3 or x>20)): b.px(x,y,WOOD)
    for y in range(2,33): b.px(2,y,WOODL); b.px(21,y,WOODD)
    f=[[b.p[y][x][3]>0 for x in range(24)] for y in range(34)]
    for y in range(34):
        for x in range(24):
            if not f[y][x] and any(0<=x+a<24 and 0<=y+c<34 and f[y+c][x+a] for a,c in [(1,0),(-1,0),(0,1),(0,-1)]): b.px(x,y,LINE)
    b.rect(3,2,18,5,RED)                                    # marquee
    for i,x in enumerate(range(4,20,2)): b.px(x,2,lights[i%2]); b.px(x,6,lights[(i+1)%2])
    for x in range(8,16): b.px(x,4,GOLD if x%2==0 else CREAM)   # stand-in for the MANCADE lettering
    b.rect(3,7,18,1,LINE)
    b.rect(3,8,18,12,DARK); b.rect(5,9,14,10,CREAM if flash else screen)   # bezel + 14x10 screen
    if banana:
        for x,y in [(15,11),(15,12),(14,13),(14,14),(13,15),(12,16),(11,16),(10,15),(9,14),(14,12),(13,14),(12,15),(11,15),(10,14),(15,13),(13,13)]: b.px(x,y,BANANA)
        b.px(15,10,GOLD); b.px(9,13,GOLD)
    else:
        heart(b,9,12,icon)
    b.rect(3,21,18,5,ROSE); b.rect(3,26,18,1,LINE)         # control panel
    b.px(7,24,LINE); b.px(7,23,RED); b.px(7,22 if not press else 23,RED); b.px(6,24,LINE); b.px(8,24,LINE)
    by=24 if press else 23
    b.rect(13,by,2,2,RED); b.rect(17,by,2,2,GOLD)
    b.rect(3,27,18,5,WOODD); b.rect(9,28,6,3,DARK); b.rect(11,29,2,1,GOLD); b.px(11,30,ROSE); b.px(12,30,ROSE)  # coin door
    b.rect(3,32,18,1,LINE)
    if popheart: heart(b,10,22,GLOW)
    im.blit(b,1,1)
    return im
def sheets():
    d={}
    d['cabinet-idle']=strip([cabinet(banana=True,screen=NIGHT)])
    d['cabinet-glow']=strip([cabinet(screen=s,icon=i,lights=l) for s,i,l in [(NIGHT,GLOW,(GOLD,REDL)),(C('#3a2040'),GLOW,(REDL,GOLD)),(MID,CREAM,(GOLD,REDL)),(C('#3a2040'),GLOW,(REDL,GOLD))]])
    d['cabinet-hover']=strip([cabinet(screen=MID,icon=CREAM,lights=(GOLD,GOLD)),cabinet(screen=NIGHT,icon=GLOW,lights=(GOLD,REDL))])
    d['cabinet-activated']=strip([cabinet(flash=True,press=True),cabinet(screen=MID,icon=CREAM,press=True,popheart=True),cabinet(screen=NIGHT,icon=GLOW,popheart=True),cabinet(screen=MID,icon=GLOW)])
    d['cabinet-return']=strip([cabinet(screen=NIGHT,icon=MID),cabinet(screen=NIGHT,icon=GLOW),cabinet(screen=MID,icon=GLOW,lights=(GOLD,REDL))])
    d['heart-full']=hearts8(True); d['heart-empty']=hearts8(False)
    # padlock 12x12
    pl=Img(12,12)
    for x,y in [(3,1),(4,0),(5,0),(6,0),(7,0),(8,1),(2,2),(9,2),(2,3),(9,3),(2,4),(9,4)]: pl.px(x,y,LOCKT)
    pl.rect(1,5,10,7,LOCKT); pl.rect(2,6,8,5,LOCKL); pl.rect(5,7,2,2,LOCKT); pl.px(5,9,LOCKT); pl.px(6,9,LOCKT)
    d['padlock']=pl
    # card 9-slice: 4 states x 24x24 (8px corners)
    def card(fill,border,thick):
        im=Img(24,24)
        for y in range(24):
            for x in range(24):
                if (x in(0,23) and y in(0,23)): continue
                e=min(x,y,23-x,23-y)
                im.px(x,y, border if e<thick else fill)
        for cx,cy in [(0,0),(23,0),(0,23),(23,23)]: pass
        # round corners: clear 1px corner and soften
        for x,y in [(0,0),(23,0),(0,23),(23,23)]: im.px(x,y,T)
        return im
    d['card-9slice']=strip([card(MID,LINE,1),card(MID,GLOW,2),card(C('#5a3060'),GOLD,2),card(LOCK,LOCKL,1)])
    return d
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True)
    for n,i in sheets().items(): png(i,os.path.join(OUT,n+'.png')); print(n,i.w,i.h)
