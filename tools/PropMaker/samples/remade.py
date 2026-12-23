import sys;sys.path.insert(0,'/home/user/look')
import re
src=open('WORK/thumbs.py').read()
import bpy,math,os
from mathutils import Vector
import props
part,parts=int(sys.argv[1]),int(sys.argv[2]);only=sys.argv[3:] 
tail=src[src.index('    bpy.context.view_layer.update()'):];tail='\n'.join(l[4:] for l in tail.split('\n')).replace('=300','=420').replace('samples=24','samples=32')
for i,(k,f) in enumerate(props.REMADE.items()):
    if i%parts!=part or (only and k not in only): continue
    bpy.ops.wm.read_factory_settings(use_empty=True);props._m.clear();f().done(k);out='WORK/out/new_'+k+'.png';exec(tail)
