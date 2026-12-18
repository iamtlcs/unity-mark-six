"""Blender 5.2 - editable studio and small indexed geometry stream for Unity.
Dimensions in metres, Y depth in Blender. Run in a clean background process.
"""
import bpy, bmesh, math, struct, collections
from pathlib import Path
from math import sin,cos,pi,tau,radians
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
root=Path(__file__).resolve().parent
colors={'Pearl':'f2ede5','Inox':'a8abaf','Trim':'a68759','Chrome':'888789','Carbon':'242530',
'Lamp':'fff6de','Ruby':'ff253c','Blue':'a7beff','Casing':'3f4555','Floor':'ab9d92','Wall':'d2c4ae',
'Logo':'131822','Crystal':'abcbea','Globe':'b7d5ee','Piston':'b72734','Gate':'ced1d5','Blank':'eeeeee'}
mats={}
for name,h in colors.items():
    m=bpy.data.materials.new(name)
    m.diffuse_color=tuple((c/255)**2.2 for c in bytes.fromhex(h)) + (.13 if name in ('Globe','Crystal') else 1,)
    m.metallic=.88 if name in ('Inox','Chrome','Trim') else .08
    m.roughness=.19
    mats[name]=m
def group(name):
    global section
    section=bpy.data.collections.new(name)
    bpy.context.scene.collection.children.link(section)
def finish(ob,name,mat,bevel=0):
    ob.name=name
    for c in list(ob.users_collection): c.objects.unlink(ob)
    section.objects.link(ob)
    ob.data.materials.append(mats[mat])
    for p in ob.data.polygons: p.use_smooth=True
    if bevel:
        b=ob.modifiers.new('Soft machined edge','BEVEL')
        b.width=bevel
        b.segments=4
        b.harden_normals=True
        ob.modifiers.new('Panel normals','WEIGHTED_NORMAL')
    return ob
def box(name,mat,x,y,z,w,d,h,b=.012):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,z))
    ob=bpy.context.object
    for v in ob.data.vertices:
        v.co.x*=w; v.co.y*=d; v.co.z*=h
    return finish(ob,name,mat,b)
def drum(name,mat,x,y,z,r,h,b=.008,front=False,top=None):
    bpy.ops.mesh.primitive_cone_add(vertices=128 if r>.25 else 32,radius1=r,radius2=r if top==None else top,depth=h,location=(x,y,z),rotation=(pi/2 if front else 0,0,0))
    return finish(bpy.context.object,name,mat,b)
def sweep(name,mat,r,width,depth,center=(0,0,0),front=True,start=0,end=360,b=.002,pipe=False):
    n=max(12,int((end-start)*.6))
    points=[];faces=[]
    for i in range(n+1):
        a=radians(start+(end-start)*i/n)
        for j in range(12 if pipe else 4):
            if pipe: t,q=width*cos(j*pi/6),width*sin(j*pi/6)
            else: t,q=width*(-.5 if j<2 else .5),depth*(-.5 if j in [0,3] else .5)
            u,v=(r+t)*sin(a),(r+t)*cos(a)
            points.append(Vector(center)+Vector((u,q,v) if front else (u,v,q)))
    l=12 if pipe else 4
    for i in range(n):
        for j in range(l):
            a=i*l+j; c=i*l+(j+1)%l
            faces.append([a,a+l,c+l,c])
    faces.extend([list(range(l)),list(range(n*l,n*l+l))])
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(points,[],faces)
    bm=bmesh.new(); bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:])
    bm.to_mesh(mesh); bm.free()
    return finish(bpy.data.objects.new(name,mesh),name,mat,0 if pipe else b)
group('01 • Sound stage')
drum('Floor','Floor',0,0,-4.2,17,.2)
for z,h,r,mat in [(1.08,5.6,9,'Wall'),(-1.79,.14,8.9,'Blue'),(-2,.28,9,'Carbon'),(-2.25,.22,8.93,'Pearl'),(-2.55,.38,9,'Casing'),(-2.84,.2,8.9,'Inox'),(-3.28,.68,9,'Carbon'),(-3.58,.06,8.92,'Ruby'),(-3.86,.5,9,'Inox'),(4,.27,8.74,'Trim'),(4.8,1.4,9,'Carbon')]:
    sweep('Cyclorama',mat,r,.26,h,(0,-4.9,z),False,-102,102,.019)
for z in [2.72,-.92]:
    sweep('Inlay','Trim',8.85,.035,.022,(0,-4.9,z),False,-96,96)
for a in range(-63,64,9):
    x,y=8.52*sin(radians(a)),8.52*cos(radians(a))-4.9
    drum('Housing','Chrome',x,y,3.87,.16,.07)
    drum('Downlight','Lamp',x,y,3.826,.123,.04)
for x in [-5.8,5.8,-3.94]:
    box('Wing','Carbon',x,2.3,.15,2.72 if x==-3.94 else .61,1,8.5,.145)
    for s in [-1,1]:
        box('Light pipe','Blue',x+s*(1.11 if x==-3.94 else .19),1.788,.15,.024,.024,8.36,.007)
drum('Marquee','Casing',-3.94,1.57,.15,1.27,.52,.052,True)
drum('Marquee lip','Trim',-3.94,1.292,.15,1.235,.06,.02,True)
drum('Medallion','Logo',-3.94,1.24,.15,1.207,.076,.021,True)
sweep('Halo','Lamp',1.249,.014,.012,(-3.94,1.319,.15))
group('02 • Plinth')
drum('Shell','Inox',0,0,-3.015,1.34,2.11,.055,top=1.15)
for z,r,h,m in [(-4.035,1.39,.13,'Carbon'),(-3.93,1.352,.03,'Trim'),(-2.2,1.19,.062,'Chrome'),(-2.1,1.18,.1,'Carbon'),(-2.02,1.29,.065,'Chrome'),(-1.95,1.76,.115,'Crystal'),(-1.945,1.35,.103,'Casing'),(-1.895,1.37,.038,'Inox')]:
    drum('Turntable',m,0,0,z,r,h)
# The rear bearing supports the two shoes and leaves a gap behind the front race.
# Its frontmost edge is at -0.52, behind the race's rear lip at -0.57.
for z,r,h,mat in [(-1.824,.90,.106,'Carbon'),(-1.742,.86,.065,'Chrome'),
                  (-1.638,.76,.158,'Inox'),(-1.545,.62,.037,'Inox')]:
    drum('Offset bearing',mat,0,.38,z,r,h)
sweep('Scarlet edge','Ruby',1.75,.048,.058,(0,0,-1.98),False,b=.012)
sweep('Edge specular','Lamp',1.764,.024,.009,(0,0,-1.949),False)
for a in range(0,360,15):
    drum('Socket','Chrome',1.28*sin(radians(a)),1.28*cos(radians(a)),-1.87,.027,.019)
group('03 • Pneumatic chamber')
bpy.ops.mesh.primitive_uv_sphere_add(segments=120,ring_count=80,radius=1.5)
finish(bpy.context.object,'Blown acrylic','Globe')
sweep('Joining seam','Crystal',1.51,.04,.052,b=.008)
for s in [-1,1]:
    box('Rear cradle','Crystal',s*.67,.76,-1.23,.145,.24,1.22)
    box('Rear shoe','Chrome',s*.67,.76,-1.797,.21,.32,.095)
    box('Pivot','Inox',s*.67,.76,-.755,.18,.32,.16)
for a in range(0,360,20):
    drum('Air port','Chrome',.424*sin(radians(a)),.424*cos(radians(a)),-1.499,.055,.073)
    drum('Nozzle','Carbon',.424*sin(radians(a)),.424*cos(radians(a)),-1.464,.036,.012,.003)
sweep('Manifold','Inox',.31,.31,.06,(0,0,-1.529),False,b=.009)
sweep('Intake rim','Chrome',.173,.036,.03,(0,0,-1.514),False)
sweep('Air diffuser','Crystal',.30,.26,.018,(0,0,-1.504),False)
sweep('Guide','Crystal',.154,.012,2.87,(0,0,.055),False)
for s in [-1,1]:
    drum('Guide edge','Crystal',s*.158,0,.052,.01,2.84,.002)
for z in [-1.459,1.39]:
    sweep('Coupling','Chrome',.159,.024,.042,(0,0,z),False)
drum('Elevator','Piston',0,0,-2.86,.105,2.95)
sweep('Seat','Piston',.115,.039,.036,(0,0,-1.38),False)
drum('Seat face','Piston',0,0,-1.387,.116,.02,.003)
group('04 • Loading magazine')
# Five open acrylic tubes with a common retracting floor. The final tube
# has the same height but only carries balls 41–49.
for i in range(5):
    x=(i-2)*.274
    sweep('Tube %d'%(i+1),'Crystal',.130,.008,2.46,(x,.46,2.625),False,b=.0015)
    for z in (1.405,3.845):
        sweep('Collar','Inox',.131,.010,.012,(x,.46,z),False,b=.002)
for y in [.308,.612]:
    box('Latch bar','Inox',0,y,1.358,1.46,.022,.032,.005)
box('Cover','Crystal',0,.46,3.869,1.464,.344,.028,.008)
box('Release','Gate',0,.46,1.382,1.40,.29,.019,.004)
for s in [-1,1]:
    box('Bracket','Crystal',s*.717,.46,1.16,.046,.20,.54)
    box('Support','Crystal',s*.717,.46,2.63,.035,.265,2.46,.005)
    for z in [1.358,3.842]:
        drum('Cap screw','Chrome',s*.716,.303,z,.024,.037,.004,True)
group('05 • Twin delivery tracks')
for r,w,d,y,m in [(1.81,.09,.32,-.745,'Pearl'),(1.809,.078,.018,-.578,'Chrome'),(1.811,.068,.022,-.916,'Inox'),(1.667,.286,.02,-.59,'Crystal'),(1.664,.279,.014,-.906,'Crystal')]:
    # Feed opening on the rear acrylic wall.
    opening=5.5 if m=='Crystal' and y>-.7 else 0
    sweep('Race',m,r,w,d,(0,y,0),start=opening,end=360-opening,b=.006)
for y in [-.92,-.584]:
    for r in [1.527,1.772]:
        opening=5.5 if y>-.7 else 0
        sweep('Guard','Chrome',r,.011,0,(0,y,0),start=opening,end=360-opening,pipe=True)
for a in range(0,360,15):
    x,z=sin(radians(a)),cos(radians(a))
    drum('Stud','Chrome',x*1.812,-.933,z*1.812,.021,.027,.004,True)
    if a%45==0:
        if a!=180: box('Clamp','Crystal',x*1.806,-.41,z*1.806,.091,1.17,.117).rotation_euler.y=radians(a)
        drum('Stud','Carbon',x*1.812,-.952,z*1.812,.01,.012,.002,True)
box('Separator','Chrome',0,-.745,-1.659,.029,.319,.26)
# The bridge is tangent to the underside of a ball at the rail crown.
box('Transfer','Crystal',0,-.429,1.497,.33,.528,.048)
for s in [-1,1]:
    box('Switch','Crystal',s*.15,-.22,1.667,.017,.57,.28,.007)
group('06 • Numbered ball blank')
bpy.ops.mesh.primitive_uv_sphere_add(segments=48,ring_count=32,radius=1)
finish(bpy.context.object,'Ball','Blank').hide_set(True)
bpy.context.view_layer.update()
bpy.ops.wm.save_as_mainfile(filepath=str(root/'Studio.blend'),compress=True)
# Group by assembly and finish. Export split normals after bevel modifiers.
dg=bpy.context.evaluated_depsgraph_get()
data=collections.defaultdict(lambda: ({},[]))
for o in bpy.context.scene.objects:
    mat=o.data.materials[0].name
    name=o.users_collection[0].name.split()[0]+'_'+mat
    table,indices=data[name]
    ev=o.evaluated_get(dg)
    me=ev.to_mesh()
    verts=[ev.matrix_world @ v.co for v in me.vertices]
    ns=me.corner_normals
    rot=ev.matrix_world.to_3x3()
    for t in me.loop_triangles:
        for vi,li in zip(t.vertices,t.loops):
            p=verts[vi];n=rot @ ns[li].vector
            k=(p.x,p.z,p.y,n.x,n.z,n.y)
            indices.append(table.setdefault(k,len(table)))
    ev.to_mesh_clear()
with open(root.parent/'Assets/Resources/Studio.bytes','wb') as f:
    f.write(struct.pack('<I',len(data)))
    for name,(table,indices) in data.items():
        f.write(struct.pack('B',len(name))+name.encode()+struct.pack('<II',len(table),len(indices)))
        for v in table:f.write(struct.pack('<6f',*v))
        f.write(struct.pack('<%dI'%len(indices),*indices))
print('STUDIO OK',len(data))
