import sys,base64,math
font=base64.b64encode(open(sys.argv[1],'rb').read()).decode()
def extr(txt,x,y,size,depth,fill,side,ls=0,rim=16):
    o=f'<g font-family="F" font-size="{size}" letter-spacing="{ls}" stroke-linejoin="round" paint-order="stroke">'
    # dark outline of the whole block, then the side, then the face
    for i in range(depth,-1,-3): o+=f'<text x="{x+i*0.55:.1f}" y="{y+i}" fill="#5A2018" stroke="#5A2018" stroke-width="{rim+30}">{txt}</text>'
    for i in range(depth,0,-2): 
        c=side[0] if i>depth*0.0 else side[1]
        o+=f'<text x="{x+i*0.55:.1f}" y="{y+i}" fill="{c}" stroke="{c}" stroke-width="{rim}">{txt}</text>'
    o+=f'<text x="{x}" y="{y}" fill="{fill}" stroke="{fill}" stroke-width="{rim}">{txt}</text>'
    return o+'</g>'
def awning(x,y,w,h,n):
    d=70; s=w/n; o=''
    o+=f'<path d="M{x+d} {y} H{x+w-d} L{x+w} {y+h} H{x} Z" fill="#5A2018" stroke="#5A2018" stroke-width="30" stroke-linejoin="round"/>'
    for i in range(n): 
        xa=x+i*s; o+=f'<path d="M{xa} {y+h-2} h{s} v26 a{s/2} {s/2} 0 0 1 {-s} 0 z" fill="#5A2018" stroke="#5A2018" stroke-width="30" stroke-linejoin="round"/>'
    tw=(w-2*d)/n
    for i in range(n):
        a=x+d+i*tw; b=x+i*s; col=['#EF5B4C','#FFF8EA'][i%2]; dk=['#CB4033','#EAD6B4'][i%2]
        o+=f'<path d="M{a:.1f} {y} h{tw:.1f} L{b+s:.1f} {y+h} H{b:.1f} Z" fill="{col}"/>'
        o+=f'<path d="M{b:.1f} {y+h-1} h{s:.1f} v26 a{s/2:.1f} {s/2:.1f} 0 0 1 {-s:.1f} 0 z" fill="{dk}"/>'
    o+=f'<path d="M{x+d} {y} H{x+w-d} l6 12 H{x+d-6} z" fill="#fff" opacity=".45"/>'
    return o
def cup(cx,cy):
    # an isometric floor tile (2:1) with thickness, saucer, cup, coffee, steam
    W,H,T=250,125,46; o='<g>'
    o+=f'<path d="M{cx-W} {cy} L{cx} {cy-H} L{cx+W} {cy} V{cy+T} L{cx} {cy+H+T} L{cx-W} {cy+T} Z" fill="#5A2018" stroke="#5A2018" stroke-width="36" stroke-linejoin="round"/>'
    o+=f'<path d="M{cx-W} {cy} L{cx} {cy+H} V{cy+H+T} L{cx-W} {cy+T} Z" fill="#2F8577"/><path d="M{cx+W} {cy} L{cx} {cy+H} V{cy+H+T} L{cx+W} {cy+T} Z" fill="#246A60"/>'
    for i in range(4):
        for j in range(4):
            x=cx+(i-j)*W/4; y=cy-H+(i+j)*H/4
            o+=f'<path d="M{x} {y} l{W/4} {H/4} l{-W/4} {H/4} l{-W/4} {-H/4} z" fill="{["#FFF8EA","#5DBFAE"][(i+j)%2]}"/>'
    y=cy-6
    o+=f'<ellipse cx="{cx+14}" cy="{y+22}" rx="150" ry="75" fill="#1E4F48" opacity=".28"/>'
    o+=f'<ellipse cx="{cx}" cy="{y+10}" rx="142" ry="71" fill="#D9B98A"/><ellipse cx="{cx}" cy="{y}" rx="142" ry="71" fill="#FFFBF2"/><ellipse cx="{cx}" cy="{y+4}" rx="100" ry="50" fill="#F1DDBE"/>'
    t=y-150
    # handle
    o+=f'<path d="M{cx+92} {t+44} c92 -22 104 88 -16 84" fill="none" stroke="#5A2018" stroke-width="58" stroke-linecap="round"/>'
    body=f'M{cx-116} {t} C{cx-116} {t+110} {cx-74} {t+172} {cx} {t+172} C{cx+74} {t+172} {cx+116} {t+110} {cx+116} {t} Z'
    o+=f'<path d="{body}" fill="#5A2018" stroke="#5A2018" stroke-width="30" stroke-linejoin="round"/><ellipse cx="{cx}" cy="{t}" rx="131" ry="73" fill="#5A2018"/>'
    o+=f'<path d="M{cx+92} {t+44} c92 -22 104 88 -16 84" fill="none" stroke="#D94A3C" stroke-width="30" stroke-linecap="round"/>'
    o+=f'<clipPath id="b"><path d="{body}"/></clipPath><path d="{body}" fill="#EF5B4C"/><g clip-path="url(#b)"><path d="M{cx+30} {t} h120 v200 h-190 c50 -20 74 -110 70 -200z" fill="#CB4033"/><path d="M{cx-98} {t+40} c4 50 22 84 44 104" stroke="#FF9A8B" stroke-width="16" stroke-linecap="round" fill="none"/></g>'
    o+=f'<ellipse cx="{cx}" cy="{t}" rx="116" ry="58" fill="#FFFBF2"/><ellipse cx="{cx}" cy="{t+5}" rx="98" ry="46" fill="#6B3A22"/><ellipse cx="{cx}" cy="{t+12}" rx="84" ry="36" fill="#8A4F2C"/>'
    o+=f'<path d="M{cx} {t+30} c-52 -16 -46 -42 -20 -40 c12 1 18 8 20 13 c2 -5 8 -12 20 -13 c26 -2 32 24 -20 40z" fill="#FFE9C7"/>'
    for dx,h,op in((-44,96,1),(6,134,1),(54,90,1)):
        p=f'M{cx+dx} {t-52} c-34 {-h*.33:.0f} 34 {-h*.62:.0f} 0 {-h}'
        o+=f'<path d="{p}" fill="none" stroke="#5A2018" stroke-width="42" stroke-linecap="round"/>'
    for dx,h,op in((-44,96,1),(6,134,1),(54,90,1)):
        p=f'M{cx+dx} {t-52} c-34 {-h*.33:.0f} 34 {-h*.62:.0f} 0 {-h}'
        o+=f'<path d="{p}" fill="none" stroke="#FFFBF2" stroke-width="18" stroke-linecap="round"/>'
    return o+'</g>'
b=''
b+=awning(110,40,1330,150,13)
b+=extr('Isometric',165,488,286,40,'#FFFBF2',['#E3B877','#C9924A'],2,14)
b+=extr('Cafe',150,872,470,62,'#FFC94D',['#EF5B4C','#C23A2D'],2,20)
b+=cup(1478,742)
open(sys.argv[2],'w').write(f'<!doctype html><style>@font-face{{font-family:F;src:url(data:font/ttf;base64,{font})}}html,body{{margin:0;background:{sys.argv[3]}}}svg{{display:block}}</style><svg xmlns="http://www.w3.org/2000/svg" width="2048" height="1024" viewBox="0 8 1960 980">{b}</svg>')
