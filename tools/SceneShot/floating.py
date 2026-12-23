"""Finds things that hang in the air: python3 floating.py scene.json   (scene.json from Shot.cs)
Splits every model into its loose pieces, joins the ones that touch (2 cm) and lists each group that never reaches the ground.
Normal: a person in mid-step, steam, food crumbs. The bought KayKit houses are skipped (their window panes sit free inside)."""
import bpy,json,sys,os,math,re
import numpy as np
from mathutils import Matrix,Vector
from mathutils.bvhtree import BVHTree
H=os.path.dirname(os.path.abspath(__file__)); src=open(os.path.join(H,'draw.py')).read()
D=json.load(open(sys.argv[1]));
RES=os.path.join(H,'..','..','Assets','_Game','Resources')
bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene; col=sc.collection
def sw(v): return Vector((v[0],v[2],v[1]))
a=src.index('def load('); b=src.index('def put(')
exec(src[a:b])
TOL=.02
items=[]
for it in D['items']:
    mw=world(it['m'])
    if 'verts' in it or 'building_' in (it.get('model') or ''): continue
    if 'bones' in it:   # a person, in the pose of this moment (already in the world)
        names,back,ps=person(it['model']); mw=Matrix(); ms=[]
        for base,_,v,w in ps: me=base.copy(); pose(it,me,v,w,names,back); ms.append(me)
    else: ms=[prim(it['model'][1:])] if it['model'].startswith('*') else [m for m,_ in model(it['model'])]
    vs=[];fs=[]
    for me in ms:
        o=len(vs); vs+= [mw@v.co for v in me.vertices]; fs+=[tuple(o+k for k in p.vertices) for p in me.polygons]
    if not vs: continue
    # loose parts by welded position
    par={}
    def f(x):
        while par[x]!=x: par[x]=par[par[x]]; x=par[x]
        return x
    key=[tuple(round(c,4) for c in v) for v in vs]
    for k in key: par.setdefault(k,k)
    for p in fs:
        r=f(key[p[0]])
        for q in p[1:]: par[f(key[q])]=r
    parts={}
    for p in fs: parts.setdefault(f(key[p[0]]),[]).append(p)
    who='People' in it['model'] or 'Characters' in it['model']
    if who: parts={0:fs}
    for P in parts.values():
        idx=sorted({q for p in P for q in p}); mp={q:n for n,q in enumerate(idx)}; V=[vs[q] for q in idx]
        lo=[min(v[c] for v in V) for c in range(3)]; hi=[max(v[c] for v in V) for c in range(3)]
        items.append(dict(name=it['name'],lo=lo,hi=hi,V=V,F=[tuple(mp[q] for q in p) for p in P],t=None))
n=len(items); g=list(range(n))
def F(x):
    while g[x]!=x: g[x]=g[g[x]]; x=g[x]
    return x
def tree(i):
    if i['t'] is None: i['t']=BVHTree.FromPolygons(i['V'],i['F'])
    return i['t']
def inside(t,p):
    c=0;o=p.copy()
    for _ in range(20):
        h=t.ray_cast(o,Vector((.123,.456,.88)).normalized())
        if h[0] is None: break
        c+=1;o=h[0]+Vector((.123,.456,.88)).normalized()*1e-4
    return c%2==1
def touch(a,b):
    if any(a['lo'][c]>b['hi'][c]+TOL or b['lo'][c]>a['hi'][c]+TOL for c in range(3)): return False
    ta,tb=tree(a),tree(b)
    if ta.overlap(tb): return True
    for x,t in ((a,tb),(b,ta)):
        st=max(1,len(x['V'])//400)
        for v in x['V'][::st]:
            if t.find_nearest(v,TOL)[0] is not None: return True
    return inside(tb,a['V'][0]) or inside(ta,b['V'][0])
ground=[k for k in range(n) if items[k]['lo'][2]<=.09]   # a restaurant's floor lies 8 cm up
for k in ground: g[F(k)]=F(ground[0])
order=sorted(range(n),key=lambda k:items[k]['lo'][0])
for x in range(n):
    i=order[x]
    for y in range(x+1,n):
        j=order[y]
        if items[j]['lo'][0]>items[i]['hi'][0]+TOL: break
        if F(i)!=F(j) and touch(items[i],items[j]): g[F(i)]=F(j)
base=F(ground[0]); out={}
for k in range(n):
    if F(k)!=base: out.setdefault(F(k),[]).append(k)
print('==',os.path.basename(sys.argv[1]),n,'pieces')
for ks in out.values():
    lo=[min(items[k]['lo'][c] for k in ks) for c in range(3)];hi=[max(items[k]['hi'][c] for k in ks) for c in range(3)]
    names=sorted({items[k]['name'] for k in ks})
    print('FLOAT',names[:6],'x %.2f..%.2f y %.2f..%.2f z %.2f..%.2f'%(lo[0],hi[0],lo[2],hi[2],lo[1],hi[1]))
