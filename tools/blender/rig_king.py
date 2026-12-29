"""Rigs and weight-paints the king (model: "Assassins Creed Altair" by milo.melton, CC BY 4.0).
Run: blender --background --python rig_king.py     Writes King.fbx, King_Sword.fbx and King_rigged.blend next to this file's OUT folder."""
import bpy, os, numpy as np
from mathutils import Vector, Matrix
SRC=r'D:\Unity\VR Project\Character\New-character\gltf-file\scene.gltf'; OUT=r'D:\Unity\VR Project\Character\King'; os.makedirs(OUT+r'\Textures',exist_ok=True)
K=1.85/126.775      # model units -> metres, 1.85 m tall
bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.gltf(filepath=SRC)
src={o.name:o for o in bpy.context.scene.objects if o.type=='MESH'}

def ss(v,a,b):
    t=np.clip((v-a)/(b-a),0,1); return t*t*(3-2*t)

# ---------- skeleton, model units, his left is +X, he looks along -Y ----------
J={'root':((0,0,0),(0,8,0),None),'pelvis':((0,.5,68),(0,.5,75),'root'),'spine_01':((0,.5,75),(0,0,84),'pelvis'),'spine_02':((0,0,84),(0,0,94),'spine_01'),
   'spine_03':((0,0,94),(0,1.5,107.5),'spine_02'),'neck_01':((0,1.5,107.5),(0,.2,113.5),'spine_03'),'Head':((0,.2,113.5),(0,.2,126),'neck_01'),
   'scabbard':((15.3,-.5,70),(22,12,18),'pelvis')}
for s,x in (('l',1),('r',-1)):
    def b(n,h,t,p): J[n]=((h[0]*x,h[1],h[2]),(t[0]*x,t[1],t[2]),p)
    b('clavicle_'+s,(2,.5,105.5),(14.5,1.2,104),'spine_03'); b('upperarm_'+s,(14.5,1.2,104),(30,2.2,102),'clavicle_'+s)
    b('lowerarm_'+s,(30,2.2,102),(45.8,-1.1,101.2),'upperarm_'+s); b('hand_'+s,(45.8,-1.1,101.2),(51.3,-3,101),'lowerarm_'+s)
    for f,pts in {'index':[(51.4,-5.3,101),(55.2,-5.5,100.5),(57.1,-5.7,99.8),(58.9,-6,98.3)],'middle':[(51.6,-3.8,101.3),(55.8,-3.8,100.6),(57.4,-3.9,99.8),(58.9,-4.3,97)],
                  'ring':[(51.4,-2.1,101.1),(55.4,-2.1,100.3),(56.8,-2.3,99.4),(58,-2.6,96.8)],'pinky':[(50.6,-.3,100.4),(54.3,-.2,99.6),(55.8,-.4,98.8),(57.2,-.7,96.8)],
                  'thumb':[(46.8,-4,99.6),(49.6,-5.3,98.1),(52,-5.6,97.2),(54.6,-5.6,96.2)]}.items():
        for i in range(3): b(f'{f}_0{i+1}_{s}',pts[i],pts[i+1],'hand_'+s if i==0 else f'{f}_0{i}_{s}')
    b('thigh_'+s,(6.6,.5,65),(7.1,.4,36),'pelvis'); b('calf_'+s,(7.1,.4,36),(7.1,2.6,7.5),'thigh_'+s)
    b('foot_'+s,(7.1,2.6,7.5),(7.3,-5.5,1.6),'calf_'+s); b('ball_'+s,(7.3,-5.5,1.6),(7.5,-11.3,1.6),'foot_'+s)
    for n,y in (('f',-10.5),('b',9.5)):
        pts=[(6.6,.5,65),(7.1,.4,36),(7.5,y*.8,23),(8,y*1.15,12)]      # hip and knee in the same place as the leg's, so the cloth folds with it
        for i in range(3): b(f'robe_{n}{s}_0{i+1}',pts[i],pts[i+1],'pelvis' if i==0 else f'robe_{n}{s}_0{i}')
arm=bpy.data.armatures.new('King_Rig'); rig=bpy.data.objects.new('King_Rig',arm); bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT')
for n,(h,t,p) in J.items():
    e=arm.edit_bones.new(n); e.head=Vector(h)*K; e.tail=Vector(t)*K
    if p: e.parent=arm.edit_bones[p]
bpy.ops.object.mode_set(mode='OBJECT')

# ---------- weights, from the position of each vertex ----------
def body(P):
    """torso, arms and head"""
    x,y,z=abs(P[:,0]),P[:,1],P[:,2]; L=P[:,0]>=0; W={}
    arm_=ss(x,10.5,19)*np.maximum(ss(z,91,99),ss(x,14,19)); rest=1-arm_
    cl=rest*.7*ss(x,4,12)*ss(z,97,104); rest=rest-cl
    head=ss(z,110.5,115.5); neck=ss(z,105.5,110.5)*(1-ss(x,6,11))
    s3=ss(z,90,98); s2=ss(z,80,88); s1=ss(z,72,78)
    W['Head']=rest*neck*head; W['neck_01']=rest*neck*(1-head); r=rest*(1-neck)
    W['spine_03']=r*s3; W['spine_02']=r*(1-s3)*s2; W['spine_01']=r*(1-s3)*(1-s2)*s1; W['pelvis']=r*(1-s3)*(1-s2)*(1-s1)
    el=ss(x,26.5,33.5); wr=ss(x,43.8,47.6)
    for s,m in (('l',L),('r',~L)):
        W['clavicle_'+s]=cl*m; W['upperarm_'+s]=arm_*(1-el)*m; W['lowerarm_'+s]=arm_*el*(1-wr)*m; W['hand_'+s]=arm_*el*wr*m
    return W
def glove(P):
    """the hand part of the glove also follows the first finger bones"""
    W=body(P); x,y=abs(P[:,0]),P[:,1]
    for s,m in (('l',P[:,0]>=0),('r',P[:,0]<0)):
        h=W['hand_'+s]; k=ss(x,50.2,53.4); th=ss(-y,3.6,5.2)*ss(-P[:,2],-99.8,-98.4)*ss(x,46.4,49)
        c={'index':-5.4,'middle':-3.8,'ring':-2.1,'pinky':-.3}; g={f:np.exp(-((y-v)/.75)**2)+1e-9 for f,v in c.items()}; tot=sum(g.values())
        for f in c: W[f'{f}_01_{s}']=h*(1-th)*k*g[f]/tot
        W['thumb_01_'+s]=h*th*(1-ss(x,49,51)); W['thumb_02_'+s]=h*th*ss(x,49,51); W['hand_'+s]=h*(1-th)*(1-k)
    return W
def leg(P):
    x,y,z=P[:,0],P[:,1],P[:,2]; W={}; hip=1-ss(z,60,70); kn=1-ss(z,32,40); an=1-ss(z,5.5,10); to=ss(-y,4,7)*an; l=ss(x,-1.5,1.5)
    W['pelvis']=1-hip
    for s,m in (('l',l),('r',1-l)):
        W['thigh_'+s]=hip*m*(1-kn); W['calf_'+s]=hip*m*kn*(1-an); W['foot_'+s]=hip*m*kn*an*(1-to); W['ball_'+s]=hip*m*kn*an*to
    return W
def robe(P):
    x,y,z=P[:,0],P[:,1],P[:,2]; W={}; a=1-ss(z,62,76); m2=1-ss(z,30,42); m3=1-ss(z,18,27); l=ss(x,-2.5,2.5); f=ss(-y,-4.5,4.5)
    W['pelvis']=1-a
    for s,m in (('l',l),('r',1-l)):
        for n,q in (('f',f),('b',1-f)):
            w=a*m*q; W[f'robe_{n}{s}_01']=w*(1-m2); W[f'robe_{n}{s}_02']=w*m2*(1-m3); W[f'robe_{n}{s}_03']=w*m3
    return W
def coat(P):
    A,B=body(P),robe(P); low=P[:,2]<74; return {k:np.where(low,B.get(k,0),A.get(k,0))*np.ones(len(P)) for k in {**A,**B}}
def finger(P):
    s='l' if P[:,0].mean()>0 else 'r'; c=P.mean(0)*[1 if s=='l' else -1,1,1]
    f='thumb' if c[0]<54.8 and c[2]<98.2 and c[1]<-4.5 else min({'index':-5.7,'middle':-3.9,'ring':-2.2,'pinky':-.45}.items(),key=lambda t:abs(t[1]-c[1]))[0]
    x=abs(P[:,0]); a,b_=[abs(J[f'{f}_0{i}_{s}'][0][0]) for i in (2,3)]; u=ss(x,a-.7,a+.7); v=ss(x,b_-.6,b_+.6)
    print('FINGER',s,f,len(P)); return {f'{f}_01_{s}':1-u,f'{f}_02_{s}':u*(1-v),f'{f}_03_{s}':u*v}
def solid(bone): return lambda P:{bone:np.ones(len(P))}
def rigid(fn): return lambda P:{k:np.full(len(P),v[0]) for k,v in fn(P.mean(0)[None]).items()}

def islands(o,P):
    key={}; idx=[key.setdefault(tuple(np.round(p,3)),len(key)) for p in P]; par=list(range(len(key)))
    def f(a):
        while par[a]!=a: par[a]=par[par[a]]; a=par[a]
        return a
    for q in o.data.polygons:
        v=[idx[i] for i in q.vertices]
        for a in v[1:]: par[f(a)]=f(v[0])
    g={}
    for i,k in enumerate(idx): g.setdefault(f(k),[]).append(i)
    return [np.array(v) for v in g.values()]
def plan(name,P,isl):
    """which rule paints this loose piece; None removes it"""
    q=P[isl]; n=len(isl); size=(q.max(0)-q.min(0)).max(); c=q.mean(0)
    if name=='Torso_Fingers_0': return None if n<50 else finger
    if name=='Torso_Hands_0.001': return None                     # hidden blade
    if name=='Torso_Hands_0': return glove if n>1000 else solid('lowerarm_l' if c[0]>0 else 'lowerarm_r') if abs(c[0])<48 else rigid(glove)
    if name=='Torso_Shirt_0.001' or name=='Torso_Hood_0' or name=='Torso__0': return body
    if name in('Torso_Eyes_0',): return solid('Head')
    if name=='Torso_rai_0': return body
    if name=='Torso_SmallSword_0': return solid('spine_03')
    if name=='Torso_Sword_0.001' or name=='Torso_Sword_0': return solid('scabbard')
    if name=='Torso_Boots_0': return leg if n>500 else rigid(leg)
    if name=='Torso_Pants_0': return robe if n>800 else leg
    if name=='Torso_Shirt_0':
        if n>1900: return coat
        if q[:,2].min()>104 : return solid('spine_03')
        if n==443: return solid('pelvis')
        return body if size>14 else rigid(body)
    raise Exception(name)

out=[]; sword=None
for name,o in src.items():
    M=o.matrix_world.copy(); P=np.array([M@v.co for v in o.data.vertices]); W={}; drop=[]; add=None
    for isl in islands(o,P):
        r=plan(name,P,isl)
        if r is None: drop+=isl.tolist(); continue
        for k,v in r(P[isl]).items(): W.setdefault(k,np.zeros(len(P)))[isl]=v
        if name=='Torso_Fingers_0' and len(isl)==103: add=isl      # his right ring finger, mirrored for the left hand
    if not W: continue
    A=np.array([W[k] for k in W]).T; keep=np.argsort(-A,1)[:,4:]; np.put_along_axis(A,keep,0,1); A[A<.01]=0; sm=A.sum(1); bad=[i for i in np.where(sm<1e-6)[0] if i not in set(drop)]; assert not bad,(name,len(bad)); A/=np.maximum(sm,1e-9)[:,None]
    me=o.data; me.transform(M); me.transform(Matrix.Scale(K,4)); me.update()
    n=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(n)
    for j,k in enumerate(W):
        if A[:,j].max()<=0: continue
        g=n.vertex_groups.new(name=k)
        for i in np.where(A[:,j]>0)[0]: g.add([int(i)],float(A[i,j]),'REPLACE')
    parts=[n]
    if add is not None:
        c=n.copy(); c.data=me.copy(); bpy.context.scene.collection.objects.link(c); s=set(add.tolist())
        import bmesh; bm=bmesh.new(); bm.from_mesh(c.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[v for v in bm.verts if v.index not in s],context='VERTS')
        for v in bm.verts: v.co.x*=-1
        bmesh.ops.reverse_faces(bm,faces=bm.faces); bm.to_mesh(c.data); bm.free()
        for g in c.vertex_groups:
            if g.name.startswith('ring') and g.name.endswith('_r'): g.name=g.name[:-1]+'l'
        for g in list(c.vertex_groups):
            if not (g.name.startswith('ring') and g.name[-1]=='l' and not g.name.endswith('.001')) : pass
        parts.append(c)
    if drop:
        import bmesh; bm=bmesh.new(); bm.from_mesh(n.data); bm.verts.ensure_lookup_table(); bmesh.ops.delete(bm,geom=[bm.verts[i] for i in drop],context='VERTS'); bm.to_mesh(n.data); bm.free()
    if name=='Torso_Sword_0': sword=n
    else: out+=[p for p in parts if len(p.data.vertices)]
for o in list(bpy.context.scene.objects):
    if o is not rig and o not in out and o is not sword: bpy.data.objects.remove(o)
# neck cloth has no picture of its own
for m in bpy.data.materials:
    m.name={'material':'Face','Torso__0':'Neck'}.get(m.name,m.name)
    if hasattr(m,'surface_render_method'): m.surface_render_method='DITHERED'
bpy.ops.object.select_all(action='DESELECT')
for o in out: o.select_set(True)
bpy.context.view_layer.objects.active=out[0]; bpy.ops.object.join(); king=bpy.context.view_layer.objects.active; king.name='King_Body'; king.data.name='King_Body'
sword.name='King_SwordSheathed'; sword.data.name='King_SwordSheathed'
for o in (king,sword):
    o.parent=rig; m=o.modifiers.new('Armature','ARMATURE'); m.object=rig
    for g in list(o.vertex_groups):
        if g.name not in arm.bones: print('UNKNOWN GROUP',g.name)
tri=lambda o:(o.data.calc_loop_triangles(),len(o.data.loop_triangles))[1]
print('KING tris',tri(king),'verts',len(king.data.vertices),'sword',tri(sword),'bones',len(arm.bones),'materials',[m.name for m in king.data.materials])
cnt=[len([g for g in v.groups if g.weight>0]) for v in king.data.vertices]; tot=[sum(g.weight for g in v.groups) for v in king.data.vertices]
print('WEIGHTS unweighted',cnt.count(0),'max bones per vertex',max(cnt),'sum range',round(min(tot),3),round(max(tot),3))
bpy.context.scene.unit_settings.system='METRIC'
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT+r'\King_rigged.blend')
kw=dict(use_selection=True,add_leaf_bones=False,bake_anim=False,mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_UNITS',path_mode='STRIP')
bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in (rig,king,sword)]
bpy.ops.export_scene.fbx(filepath=OUT+r'\King.fbx',object_types={'ARMATURE','MESH'},**kw)
# the drawn sword: origin in the middle of the grip, blade straight up
h=sword.copy(); h.data=sword.data.copy(); h.name='King_Sword'; h.parent=None; h.modifiers.clear(); h.vertex_groups.clear(); bpy.context.scene.collection.objects.link(h); h.matrix_world=Matrix.Identity(4)
P=np.array([v.co for v in h.data.vertices])/K; bl=min(islands(h,P),key=len); Q=P[bl]; tip=Q[Q[:,2]<20].mean(0); top=Q[Q[:,2]>67].mean(0); d=(tip-top)/np.linalg.norm(tip-top)
along=(P-top)@d; print('SWORD along',along.min().round(1),along.max().round(1)); gr=top+d*along.min()*.5
R=Vector(d).rotation_difference(Vector((0,0,1))).to_matrix().to_4x4()
h.data.transform(R@Matrix.Translation(-Vector(gr)*K)); h.data.update()
print('SWORD size',[round(x,2) for x in h.dimensions])
bpy.ops.object.select_all(action='DESELECT'); h.select_set(True); bpy.context.view_layer.objects.active=h
bpy.ops.export_scene.fbx(filepath=OUT+r'\King_Sword.fbx',object_types={'MESH'},**kw)
for i in bpy.data.images:
    if i.size[0]:
        n=i.name.replace('material_','Face_'); i.filepath_raw=OUT+r'\Textures\T_King_'+n.split('.')[0]+('.png' if n.endswith('png') else '.jpg'); i.file_format='PNG' if n.endswith('png') else 'JPEG'; i.save()
