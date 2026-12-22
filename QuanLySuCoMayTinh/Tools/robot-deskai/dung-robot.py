# Dựng robot DeskAI trong Blender rồi xuất GLB.
# blender --background --factory-startup --python dung-robot.py -- <thư mục ra> [render]
# Toạ độ viết theo hệ của web (x phải, y lên, z về phía người xem); hàm W() đổi sang hệ Blender.
import bpy, bmesh, sys, math, os
from math import sin, cos, pi, copysign
from mathutils import Vector, Matrix
args = sys.argv[sys.argv.index('--')+1:]
OUT = args[0]; RENDER = 'render' in args
bpy.ops.wm.read_factory_settings(use_empty=True)
W = lambda p: Vector((p[0], -p[2], p[1]))

# ---------- vật liệu ----------
def material(name, rgb, rough, metal=0, coat=0, glow=0, alpha=1):
    m = bpy.data.materials.new(name)
    try: m.use_nodes = True
    except Exception: pass
    b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    lin = [((c/255+.055)/1.055)**2.4 if c > 10 else c/255/12.92 for c in rgb]
    b.inputs['Base Color'].default_value = (*lin, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    b.inputs['Coat Weight'].default_value = coat
    b.inputs['Coat Roughness'].default_value = .06
    if glow:
        b.inputs['Emission Color'].default_value = (*lin, 1)
        b.inputs['Emission Strength'].default_value = glow
    if alpha < 1: b.inputs['Alpha'].default_value = alpha
    return m
MAT = {
    'vo':    material('vo',   (238,243,251), .30, coat=.7),
    'xanh':  material('xanh', (10,84,232),   .26, coat=1),
    'cao_su':material('cao_su',(17,30,66),   .55),
    'kinh':  material('kinh', (6,12,34),     .07, coat=1),
    'sang':  material('sang', (98,250,255),  .5, glow=3.2),
    'thep':  material('thep', (196,208,226), .22, metal=1),
    'thau_kinh': material('thau_kinh', (170,240,255), .03, alpha=.22),
}

# ---------- khớp ----------
JOINT = {}
def joint(name, parent=None, at=(0,0,0)):
    e = bpy.data.objects.new(name, None); bpy.context.collection.objects.link(e)
    e.empty_display_size = .15
    if parent: e.parent = JOINT[parent]
    e.location = W(at); JOINT[name] = e; PARTS[name] = []
PARTS = {}

def add(joint_name, verts, faces, mat, bevel=0, seg=3, angle=35):
    me = bpy.data.meshes.new(joint_name+'_'+mat)
    me.from_pydata([W(v) for v in verts], [], faces); me.materials.append(MAT[mat])
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(me.name, me); bpy.context.collection.objects.link(ob)
    ob.parent = JOINT[joint_name]
    me.shade_smooth()
    if bevel:
        b = ob.modifiers.new('Bevel','BEVEL'); b.width = bevel; b.segments = seg
        b.limit_method = 'ANGLE'; b.angle_limit = math.radians(angle); b.harden_normals = True
    PARTS[joint_name].append(ob); return ob

# ---------- khối cơ bản ----------
def move(v, at, rot=(0,0,0)):
    m = Matrix.Rotation(rot[2],3,'Z') @ Matrix.Rotation(rot[1],3,'Y') @ Matrix.Rotation(rot[0],3,'X')
    return [tuple(m @ Vector(p) + Vector(at)) for p in v]
def sup(j, mat, r, at=(0,0,0), n=2.0, N=14, rot=(0,0,0)):
    """Khối siêu ellipsoid: n=2 là ellipsoid, n lớn thì vuông bo góc."""
    vs, fs = [], []
    for ax in range(3):
        for s in (-1,1):
            base = len(vs)
            for i in range(N+1):
                for k in range(N+1):
                    a, b = math.tan((i/N-.5)*pi/2), math.tan((k/N-.5)*pi/2)
                    d = [0,0,0]; d[ax] = s; d[(ax+1)%3] = a; d[(ax+2)%3] = b
                    q = sum(abs(d[c]/r[c])**n for c in range(3))**(-1/n)
                    vs.append([c*q for c in d])
            for i in range(N):
                for k in range(N):
                    q = base+i*(N+1)+k; fs.append((q,q+1,q+N+2,q+N+1))
    return add(j, move(vs,at,rot), fs, mat)
def lathe(j, mat, prof, at=(0,0,0), rot=(0,0,0), seg=40, bevel=.02, scale=(1,1)):
    """Tiện tròn quanh trục y; prof là [(bán kính, y)] từ dưới lên."""
    vs, fs = [], []
    for r,y in prof:
        for i in range(seg): vs.append((r*cos(2*pi*i/seg)*scale[0], y, r*sin(2*pi*i/seg)*scale[1]))
    for a in range(len(prof)-1):
        for i in range(seg): k=(i+1)%seg; fs.append((a*seg+i, a*seg+k, (a+1)*seg+k, (a+1)*seg+i))
    if prof[0][0] > 1e-4: fs.append(tuple(range(seg)))
    if prof[-1][0] > 1e-4: fs.append(tuple((len(prof)-1)*seg+i for i in range(seg)))
    return add(j, move(vs,at,rot), fs, mat, bevel)
def spline(pts, n):
    P = [Vector(p) for p in pts]; P = [2*P[0]-P[1]]+P+[2*P[-1]-P[-2]]; out=[]
    for i in range(1,len(P)-2):
        for k in range(n):
            t=k/n; a,b,c,d=P[i-1:i+3]
            out.append(.5*((2*b)+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t**3))
    return out+[P[-2]]
def sweep(j, mat, pts, section, n=10, closed=False, up=(0,0,1), taper=None):
    """Quét một tiết diện kín dọc đường cong; hai đầu bịt kín."""
    path = [Vector(p) for p in pts] if closed else spline(pts,n)
    L=len(path); m=len(section); vs=[]; fs=[]
    for i,p in enumerate(path):
        a,b = (path[i-1],path[(i+1)%L]) if closed else (path[max(i-1,0)],path[min(i+1,L-1)])
        t=(b-a).normalized(); u=Vector(up); s=t.cross(u).normalized(); u=s.cross(t)
        k = taper(i/(L-1)) if taper else 1
        vs += [tuple(p+s*x*k+u*y*k) for x,y in section]
    for i in range(L if closed else L-1):
        for q in range(m): a=i*m+q; b=i*m+(q+1)%m; c=((i+1)%L)*m; fs.append((a,b,c+(q+1)%m,c+q))
    if not closed: fs += [tuple(range(m)), tuple((L-1)*m+q for q in range(m))]
    return add(j, vs, fs, mat)
circle = lambda r,m=14: [(r*cos(2*pi*i/m), r*sin(2*pi*i/m)) for i in range(m)]
def rrect(w,h,n=5,m=28):
    f=lambda c,e: copysign(abs(c)**(2/e),c)
    return [(w*f(cos(2*pi*i/m),n), h*f(sin(2*pi*i/m),n)) for i in range(m)]
def caps(j, mat, a, b, ra, rb, seg=20):
    """Viên nang thuôn từ a tới b."""
    A,B=Vector(a),Vector(b); d=B-A; L=d.length; prof=[]
    for i in range(7): t=pi/2*(1-i/6); prof.append((ra*cos(t), -ra*sin(t)))
    for i in range(1,7): t=i/6; e=t*t*(3-2*t); prof.append((ra+(rb-ra)*e, L*t))
    for i in range(1,7): t=pi/2*i/6; prof.append((rb*cos(t), L+rb*sin(t)))
    prof[0]=(0,prof[0][1]); prof[-1]=(0,prof[-1][1])
    q=Vector((0,1,0)).rotation_difference(d.normalized()); vs,fs=[],[]
    for r,y in prof:
        for i in range(seg): vs.append(tuple(q@Vector((r*cos(2*pi*i/seg),y,r*sin(2*pi*i/seg)))+A))
    for k in range(len(prof)-1):
        for i in range(seg): h=(i+1)%seg; fs.append((k*seg+i,k*seg+h,(k+1)*seg+h,(k+1)*seg+i))
    return add(j, vs, fs, mat)

# ---------- cây khớp ----------
HEAD_Y=.80; SH=(.93,-.95,.02); UP=.56; FORE=.58
joint('robot'); joint('than','robot'); joint('dau','robot',(0,HEAD_Y,0))
for side,s in (('T',-1),('P',1)):                      # T: bên trái màn hình, P: bên phải
    joint('vai'+side,'robot',(s*SH[0],SH[1],SH[2]))
    joint('khuyu'+side,'vai'+side,(0,-UP,0)); joint('tay'+side,'khuyu'+side,(0,-FORE,0))
    joint('ngon'+side,'tay'+side,(0,-.15,.02))
joint('kinhlup','tayP',(0,-.10,.13))

# ---------- đầu ----------
A,B,C,NN = 1.42,1.10,1.0,3.0
front = lambda x,y: C*max(0,1-abs(x/A)**NN-abs(y/B)**NN)**(1/NN)
sup('dau','vo',(A,B,C),n=NN,N=26)
def visor(mat, w, h, cy, lift, edge, rings=12, seg=88, n=3.8):
    ring=rrect(w,h,n,seg); vs=[(0,cy,front(0,cy)+lift)]; fs=[]
    for r in range(1,rings+1):
        t=sin(pi/2*r/rings)
        for x,y in ring: X,Y=x*t,y*t+cy; vs.append((X,Y,front(X,Y)+edge+(lift-edge)*(1-t**14)))
    for i in range(seg): fs.append((0,1+i,1+(i+1)%seg))
    for r in range(rings-1):
        for i in range(seg): a=1+r*seg; k=(i+1)%seg; fs.append((a+i,a+seg+i,a+seg+k,a+k))
    return add('dau',vs,fs,mat)
visor('kinh',1.07,.745,-.01,.055,-.03)
sweep('dau','cao_su',[(x*1.0,y-.01,front(x,y-.01)+.004) for x,y in rrect(1.085,.76,3.8,96)],circle(.042,10),closed=True)
for s in (-1,1):
    R=(0,0,-s*pi/2)                                    # trục tiện quay ra hai bên tai
    lathe('dau','cao_su',[(.50,0),(.60,.05),(.60,.17),(.52,.22)],(s*1.27,0,0),R,bevel=.035)
    lathe('dau','xanh',[(.55,0),(.62,.03),(.62,.16),(.50,.27),(.30,.30)],(s*1.46,0,0),R,bevel=.045)
    lathe('dau','cao_su',[(.29,0),(.29,.02)],(s*1.752,0,0),R,bevel=.008)
    lathe('dau','sang',[(.235,0),(.235,.018),(.175,.018),(.175,0)],(s*1.768,0,0),R,bevel=0)
band=[(1.60*cos(t),.10+1.33*sin(t),0) for t in [pi*(.07+.86*i/12) for i in range(13)]]
sweep('dau','xanh',band,rrect(.055,.19,4,20),n=4)
pad=[(1.51*cos(t),.10+1.245*sin(t),0) for t in [pi*(.32+.36*i/6) for i in range(7)]]
sweep('dau','cao_su',pad,rrect(.055,.15,3,18),n=5,taper=lambda u:min(1,.35+5*min(u,1-u)))
sweep('dau','cao_su',[(-1.60,-.30,.30),(-1.52,-.58,.66),(-1.20,-.80,.98),(-.78,-.90,1.08)],circle(.042,12),n=10,up=(0,1,.2))
sup('dau','cao_su',(.20,.125,.125),(-.66,-.915,1.09),n=2.3,N=8,rot=(0,.12,-.05))
lathe('dau','xanh',[(.128,-.02),(.128,.02)],(-.80,-.905,1.08),(0,0,pi/2),seg=24,bevel=.01)

# gáy: nắp thông gió ba khe
gz=front(0,.05)
sup('dau','cao_su',(.40,.27,.05),(0,.05,-gz+.005),n=5,N=10)
for q in (-1,0,1): sup('dau','sang' if q==0 else 'xanh',(.26,.032,.03),(0,.05+q*.125,-gz-.035),n=4,N=6)
# mặt: từng nét là một khớp riêng để web co giãn khi chớp mắt, cười
Z=lambda x,y: front(x,y)+.058
for side,s in (('T',-1),('P',1)):
    x,y=s*.43,.10
    joint('mat'+side,'dau',(x,y,Z(x,y))); sup('mat'+side,'sang',(.098,.215,.03),n=4.5,N=16,rot=(0,s*.09,0))
    joint('vui'+side,'dau',(x,y-.02,Z(x,y)+.005))
    sweep('vui'+side,'sang',[(-.15,-.07,-s*-.012),(-.085,.055,0),(0,.10,0),(.085,.055,0),(.15,-.07,s*-.012)],circle(.047,12),n=8)
    for x in (-.15,.15): sup('vui'+side,'sang',(.047,.047,.047),(x,-.07,0),N=4)
joint('mieng','dau',(0,-.30,Z(0,-.30)))
sweep('mieng','sang',[(-.18,.055,-.004),(-.10,-.025,0),(0,-.055,0),(.10,-.025,0),(.18,.055,-.004)],circle(.040,12),n=8)
for x in (-.18,.18): sup('mieng','sang',(.040,.040,.040),(x,.055,-.004),N=4)

# ---------- thân ----------
for i,(r,y) in enumerate([(.36,-.30),(.33,-.375),(.36,-.45)]):
    lathe('than','cao_su',[(r-.05,-.036),(r,-.02),(r,.02),(r-.05,.036)],(0,y,0),bevel=.012,seg=36)
BA,BB,BC,BN,BY=.90,.80,.78,2.45,-1.25
bodyz=lambda x,y: BC*max(0,1-abs(x/BA)**BN-abs((y-BY)/BB)**BN)**(1/BN)
sup('than','vo',(BA,BB,BC),(0,BY,0),n=BN,N=20)
lathe('than','xanh',[(.40,-.05),(.50,-.03),(.47,.045),(.38,.06)],(0,-.515,0),bevel=.02)
def girdle(y,mat,sec,grow):                            # vòng ôm theo tiết diện thân
    k=max(0,1-abs((y-BY)/BB)**BN)**(1/BN); f=lambda c: copysign(abs(c)**(2/BN),c)
    sweep('than',mat,[(BA*k*f(cos(t))*grow,y,BC*k*f(sin(t))*grow) for t in [2*pi*i/72 for i in range(72)]],sec,closed=True,up=(0,1,0))
girdle(-1.70,'xanh',rrect(.035,.062,3,16),1.0)
girdle(-.93,'cao_su',circle(.0085,6),1.001)
lathe('than','cao_su',[(.30,-.13),(.46,-.07),(.52,.06)],(0,-2.02,0),bevel=.02)
lathe('than','sang',[(.05,-.02),(.27,-.02),(.27,.02),(.05,.02)],(0,-2.155,0),bevel=0)
# biểu tượng máy tính trên ngực
cy=-1.25; cz=bodyz(0,cy)
sup('than','xanh',(.33,.235,.055),(0,cy+.06,cz+.012),n=6,N=8)
sup('than','kinh',(.282,.185,.03),(0,cy+.063,cz+.052),n=7,N=8)
sup('than','xanh',(.038,.07,.03),(0,cy-.205,cz+.01),n=5,N=4)
sup('than','xanh',(.135,.026,.035),(0,cy-.285,cz+.002),n=5,N=6)
joint('nhip','than',(0,cy+.063,cz+.084))
sweep('nhip','sang',[(-.21,0,0),(-.10,0,0),(-.055,.09,0),(.006,-.095,0),(.056,.04,0),(.088,0,0),(.21,0,0)],circle(.0155,8),n=5)

# ---------- tay ----------
for side,s in (('T',-1),('P',1)):
    v,k,h,n='vai'+side,'khuyu'+side,'tay'+side,'ngon'+side
    sup(v,'xanh',(.265,.265,.265),N=9)
    caps(v,'vo',(0,-.20,0),(0,-.44,0),.195,.205)
    sup(k,'xanh',(.205,.205,.205),N=8)
    caps(k,'vo',(0,-.18,0),(0,-.40,0),.185,.245)
    lathe(k,'xanh',[(.20,-.055),(.25,-.04),(.25,.04),(.23,.055)],(0,-.545,0),seg=32,bevel=.014)
    sup(h,'vo',(.205,.19,.15),(0,-.11,0),n=2.5,N=9)
    for i,(x,l) in enumerate([(-.122,.15),(0,.185),(.122,.155)]):
        caps(n,'vo',(x,-.035,0),(x*1.12,-.05-l,.015),.071,.064,14)
    caps(h,'vo',(-s*.14,-.08,.04),(-s*.285,-.19,.09),.072,.064,14)

# ---------- kính lúp ----------
caps('kinhlup','xanh',(0,.17,0),(0,-.24,0),.052,.047,16)
lathe('kinhlup','thep',[(.036,-.36),(.036,-.24)],seg=16,bevel=.006)
ringc=(0,-.72,0); RR=.37
sweep('kinhlup','thep',[(RR*cos(t),ringc[1]+RR*sin(t),0) for t in [2*pi*i/56 for i in range(56)]],rrect(.036,.062,4,16),closed=True)
lathe('kinhlup','thau_kinh',[(RR-.02,-.008),(RR-.02,.008)],ringc,(pi/2,0,0),seg=48,bevel=0)

# ---------- gộp theo khớp, nướng bóng che (AO) vào màu đỉnh ----------
ctx=bpy.context; meshes={}
for name,obs in PARTS.items():
    if not obs: continue
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs: o.select_set(True)
    ctx.view_layer.objects.active=obs[0]
    bpy.ops.object.convert(target='MESH')
    if len(obs)>1: bpy.ops.object.join()
    o=ctx.view_layer.objects.active; o.name='m_'+name; meshes[name]=o
sc=ctx.scene
sc.render.engine='CYCLES'; sc.cycles.samples=96; sc.cycles.device='CPU'
sc.world=bpy.data.worlds.new('w'); sc.world.light_settings.distance=.75
arm=lambda n: n[:3] in('vai','tay') or n[:4]in('khuy','ngon') or n=='kinhlup'
for name,o in meshes.items():
    ca=o.data.color_attributes.new('Color','BYTE_COLOR','CORNER'); o.data.color_attributes.active_color=ca
    if name[:3] in('mat','vui','mie','nhi'):
        for d in ca.data: d.color=(1,1,1,1)
        continue
    for m,x in meshes.items(): x.hide_render = m!=name and (arm(m) or arm(name))
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); ctx.view_layer.objects.active=o
    sc.render.bake.target='VERTEX_COLORS'
    bpy.ops.object.bake(type='AO')
    for d in ca.data:                                  # giữ bóng nhẹ, tránh bẩn ở mặt trong
        c=d.color[0]; c=.42+.58*min(1,c*1.12); d.color=(c,c,c,1)
for x in meshes.values(): x.hide_render=False
tris=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes.values()); print('TAM GIAC',tris)

os.makedirs(OUT,exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
kw=dict(filepath=OUT+'/robot-deskai.glb',export_format='GLB',export_yup=True,export_apply=True,export_texcoords=False,export_animations=False,export_cameras=False,export_lights=False)
props=bpy.ops.export_scene.gltf.get_rna_type().properties.keys()
if 'export_vertex_color' in props: kw['export_vertex_color']='ACTIVE'
if 'export_all_vertex_colors' in props: kw['export_all_vertex_colors']=False
bpy.ops.export_scene.gltf(**kw)
print('GLB',os.path.getsize(OUT+'/robot-deskai.glb'))

# ---------- cảnh chụp trong Blender ----------
for n in('vuiT','vuiP','kinhlup'):
    for o in [JOINT[n],*JOINT[n].children_recursive]: o.hide_render=True; o.hide_set(True)
def zrot(n,a): JOINT[n].rotation_euler=(0,-a,0)        # quay quanh z của web
zrot('vaiT',-.42); zrot('khuyuT',-.10); zrot('vaiP',1.85); zrot('khuyuP',.55)
JOINT['robot'].rotation_euler=(.04,0,.31); JOINT['dau'].rotation_euler=(.03,-.09,.05)
def lamp(at,size,power,col):
    l=bpy.data.lights.new('den','AREA'); l.size=size; l.energy=power; l.color=col
    o=bpy.data.objects.new('den',l); ctx.collection.objects.link(o); o.location=W(at)
    o.rotation_euler=(W((0,-.4,0))-o.location).to_track_quat('-Z','Y').to_euler()
lamp((4,6,6),4,900,(1,.98,.95)); lamp((-6,2,2),3,420,(.45,.78,1)); lamp((3,-3,-4),3,420,(.3,.85,1))
cam=bpy.data.cameras.new('cam'); cam.sensor_fit='VERTICAL'; cam.angle=math.radians(30); co=bpy.data.objects.new('cam',cam); ctx.collection.objects.link(co)
co.location=W((0,0,11)); co.rotation_euler=(pi/2,0,0); sc.camera=co
sc.world.color=(.16,.30,.62); sc.view_settings.view_transform='Standard'
bpy.ops.wm.save_as_mainfile(filepath=OUT+'/robot-deskai.blend')
if RENDER:
    sc.render.resolution_x=1200; sc.render.resolution_y=1110; sc.render.film_transparent=True
    sc.cycles.samples=64; sc.cycles.use_denoising=True
    try:
        pr=ctx.preferences.addons['cycles'].preferences; pr.compute_device_type='OPTIX'; pr.get_devices()
        for d in pr.devices: d.use=d.type!='CPU'
        sc.cycles.device='GPU'
    except Exception as e: print('CPU',e)
    sc.render.filepath=OUT+'/render-blender.png'; bpy.ops.render.render(write_still=True)
