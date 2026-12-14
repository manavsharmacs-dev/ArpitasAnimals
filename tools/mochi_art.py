#!/usr/bin/env python3
import sys
from pixelkit import Canvas, ellipse_mask, interior, rgb, sparkle, heart, write_character, load_registry, GROUND

OUT=rgb('#30252A'); FUR=rgb('#9A8D8D'); HI=rgb('#C8BABA'); SHD=rgb('#6E5B62'); CRM=rgb('#F3E1C3'); EYE=rgb('#211822'); WHT=rgb('#FFFFFF'); PNK=rgb('#E99AA5'); STRIPE=rgb('#5B4650'); YARN=rgb('#D96A82')
PALETTES={
 'default':{},
 'tuxedo':{'#9a8d8d':'#3F3A43','#c8baba':'#F2EFF0','#6e5b62':'#24212A','#f3e1c3':'#FFF9E8'},
 'orange_tabby':{'#9a8d8d':'#C77B49','#c8baba':'#E4A56B','#6e5b62':'#8A4D32','#5b4650':'#7B452F'},
 'void':{'#9a8d8d':'#302D3D','#c8baba':'#4B465B','#6e5b62':'#211E2C','#f3e1c3':'#AFA6C2','#211822':'#D6B85A'},
}

def draw(dy=0, eyes='open', pose=0, extra=None):
    cv=Canvas(); cx,cy=31,31+dy
    body=ellipse_mask(cx-2,cy+5,12,8); cv.fill(body,FUR,OUT); inner=interior(body)
    belly=ellipse_mask(cx,cy+7,7,5); cv.fill(belly&inner,CRM)
    for x in (23,28,34): cv.pattern(x,cy-3,['OO','OO','O.'],{'O':STRIPE},clip=inner)
    head=ellipse_mask(cx+7,cy-3,9,8); cv.fill(head,FUR,OUT); hin=interior(head)
    cv.pattern(cx+1,cy-10,['OO...OO','OB...BO','.OO.OO.'],{'O':OUT,'B':FUR})
    if eyes=='closed': cv.pattern(cx+3,cy-4,['EE'],{'E':EYE},clip=hin); cv.pattern(cx+10,cy-4,['EE'],{'E':EYE},clip=hin)
    else: cv.pattern(cx+3,cy-6,['EEE','EWE','EEE'],{'E':EYE,'W':WHT},clip=hin); cv.pattern(cx+10,cy-6,['EEE','EWE','EEE'],{'E':EYE,'W':WHT},clip=hin)
    cv.pattern(cx+5,cy+1,['PP'],{'P':PNK},clip=hin); cv.pattern(cx+13,cy-1,['OOO','.OO'],{'O':OUT})
    cv.pattern(cx-7,GROUND-5,['OOO','O.O','OOO'],{'O':OUT}); cv.pattern(cx+5,GROUND-5,['OOO','O.O','OOO'],{'O':OUT})
    if pose==1: cv.pattern(cx+13,cy+7,['OOO','O.O','OOO'],{'O':OUT})
    if pose==2: cv.pattern(cx+15,cy+2,['OOO','OYO','OOO'],{'O':OUT,'Y':YARN})
    if extra: extra(cv)
    return cv.image()

CLIPS={
 'idle':[dict(),dict(dy=1),dict(dy=1,eyes='closed'),dict()],
 'sleep':[dict(eyes='closed'),dict(eyes='closed',dy=1),dict(eyes='closed'),dict(eyes='closed')],
 'happy':[dict(extra=lambda c:sparkle(c,48,15)),dict(dy=-1),dict(extra=lambda c:sparkle(c,48,15)),dict(dy=1),dict(),dict()],
 'curious':[dict(dy=-1),dict(dy=-2,extra=lambda c:sparkle(c,49,14)),dict(dy=-1),dict()],
 'startled':[dict(dy=1),dict(dy=2),dict(dy=1),dict()],
 'pet_reaction':[dict(extra=lambda c:heart(c,47,14)),dict(dy=-1,extra=lambda c:heart(c,50,12)),dict(extra=lambda c:heart(c,53,14)),dict()],
 'blink':[dict(eyes='closed'),dict(eyes='closed'),dict(eyes='open')],
 'walk':[dict(pose=0),dict(dy=1,pose=1),dict(pose=0),dict(dy=1,pose=1),dict(pose=0),dict(dy=1,pose=1),dict(pose=0),dict(dy=1,pose=1)],
 'run':[dict(dy=1,pose=1),dict(dy=2,pose=2),dict(dy=1,pose=1),dict(dy=2,pose=2),dict(dy=1,pose=1),dict(dy=2,pose=2),dict(dy=1,pose=1),dict(dy=2,pose=2)],
 'sit':[dict(eyes='open'),dict(eyes='closed'),dict(eyes='open'),dict()],
 'loaf':[dict(eyes='open'),dict(eyes='closed'),dict(eyes='open'),dict()],
 'stretch':[dict(dy=1,pose=1),dict(dy=2,pose=1),dict(dy=1,pose=1),dict(),dict(dy=1),dict()],
 'swipe':[dict(pose=1),dict(pose=1,dy=-1),dict(pose=1),dict()],
 'pounce':[dict(dy=0,pose=2),dict(dy=1,pose=2),dict(dy=2,pose=2),dict(dy=1,pose=2),dict(dy=0,pose=2),dict()],
}
if __name__=='__main__':
    write_character('mochi',{n:[draw(**f) for f in fs] for n,fs in CLIPS.items()},PALETTES,load_registry(),anchor_x=30.5,preview='--preview' in sys.argv)
