"""Build with blender -b --factory-startup -P tools/export_songbao.py -- output_directory."""
from pathlib import Path
import sys, json, math
import bpy, bmesh
from mathutils import Vector
from math import sin,cos,pi
sys.path.insert(0,str(Path(__file__).parent))
import songbao_model as model

if not bpy.app.background:raise RuntimeError("Run the exporter in background mode")
output=Path(sys.argv[sys.argv.index('--')+1]).resolve()
output.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.name="松宝 · 超棒贴纸"
scene.unit_settings.system='METRIC'
def xyz(pt):return (pt[0]*.005,-pt[2]*.005,pt[1]*.005)
def color(hexrgb):
    t=[c/255 for c in bytes.fromhex(hexrgb)]
    return tuple(c/12.92 if c<.04045 else ((c+.055)/1.055)**2.4 for c in t)+(1,)
def newcol(name):
    c=bpy.data.collections.new(name);scene.collection.children.link(c)
    return c
puppet=newcol('01    Songbao  |  松宝')
accessories=newcol('02    Pinecone  |  互动松果')
stage=newcol('03    Portrait  |  展示灯光')
materials=[]
for i,ink in enumerate(model.inks):
    mat=bpy.data.materials.new('SB %02d  ·  %s'%(i+1,ink.upper()))
    mat.diffuse_color=color(ink);mat.use_nodes=True
    p=mat.node_tree.nodes.get("Principled BSDF")
    p.inputs["Base Color"].default_value=mat.diffuse_color
    p.inputs["Roughness"].default_value=.79
    p.inputs["Specular IOR Level"].default_value=.19
    materials.append(mat)
portrait=bpy.data.images.load(str(model.base/'assets/Songbao/Songbao.png'))
portrait.pack()
ink=bpy.data.materials.new('Songbao | Original painted surfaces')
ink.use_nodes=True
nodes=ink.node_tree.nodes; links=ink.node_tree.links
p=nodes.get('Principled BSDF')
p.inputs['Roughness'].default_value=.86
p.inputs["Specular IOR Level"].default_value=.05
image=nodes.new('ShaderNodeTexImage');image.image=portrait;image.location=(-480,230)
links.new(image.outputs['Color'],p.inputs['Base Color'])
materials.append(ink)
arm=bpy.data.armatures.new("松宝骨架")
rig=bpy.data.objects.new('Songbao | Pose',arm)
puppet.objects.link(rig)
bpy.context.view_layer.objects.active=rig
rig.select_set(True)
bpy.ops.object.mode_set(mode='EDIT')
def bone(name,head,end,parent=None):
    b=arm.edit_bones.new(name)
    b.head=xyz(head);b.tail=xyz(end)
    if parent:b.parent=arm.edit_bones[parent]
bone('Root',(0,0,0),(0,8,0))
bone('Plush',(0,19,0),(0,31,0),'Root')
bone('Box',(0,37.25,13.6),(0,59,13.6),'Plush')
bone('Bow',(5.53,33.55,27.96),(5.53,37.55,27.96),'Plush')
legs=['Arm.L','Arm.R','Leg.L','Leg.R']
for j,name in enumerate(legs):
    s=1 if j%2==0 else -1; front=j<2
    bone(name,(s*(11.4 if front else 9.92),24 if front else 22,12.24 if front else -7.85),
        (s*13.1,3,15 if front else -11),'Plush')
tails=['Tail.01','Tail.02','Tail.03','Tail.04']
tp=[(0,19,-10),(4,16.6,-19),(5.48,16,-28),(5.48,18,-37),(5.48,27,-46)]
for j,name in enumerate(tails):bone(name,tp[j],tp[j+1],tails[j-1] if j else 'Plush')
bpy.ops.object.mode_set(mode='OBJECT')
rig.show_in_front=False
rig.data.display_type='STICK'
rig.hide_render=True
rig.hide_set(True)
def weights(g,v):
    if g==7:
        u=model.clamp((-v[2]-10)/36)*4;k=min(3,int(u));a=model.smooth(u-k)
        return [(('Plush' if k==0 else tails[k-1]),1-a),(tails[k],a)]
    return [({0:'Plush',1:'Box',2:'Bow',3:'Arm.L',4:'Arm.R',5:'Leg.L',6:'Leg.R',9:'Box',10:'Prop'}[g],1)]
def objname(name,g):
    if g==1:
        if 'Hat' in name or 'hat' in name:return 'Striped party hat'
        if name in model.textures:return name
        if name.startswith('Sun') or name=='Lashes':return 'Sun and clouds'
        if name in ('Flower petals','Leaf','Pollen','Crayon stem'):return 'Red flowers'
        if name in ('Open flap','Flute edge','Corrugation'):return 'Corrugated flaps'
        if name in ('Chalk','Cloud'):return 'Chalk cloud'
        return 'Handmade carton'
    if g==7:return name if name not in ['Tag mark','Fabric tag'] else 'Cloth label'
    if g==2:return 'Lucky star' if name=='Wish pin' else 'Amethyst bow'
    if g==9:return 'Smile'
    if g==10:return 'Pinecone'
    if g==0:return 'Sailor collar'
    return legs[g-3]
buckets={}
for item in model.meshes:buckets.setdefault(objname(item[0],item[1]),[]).append(item)
report={}
for title,objs in buckets.items():
    verts=[];polys=[];props=[];ws=[];st=[]
    for name,g,points,faces,paints,soft in objs:
        offset=len(verts)
        if g==1:
            # The illustration looks slightly upward towards the corner of the box.
            # Apply the same rest rotation as the game camera about the collar joint.
            def tilt(p):
                x,y,z=model.sub(p,(0,37.25,13.6))
                u=model.ca*x-model.sa*z
                d=model.sa*x+model.ca*z
                h=y*cos(.337)+d*sin(.337)
                dep=d*cos(.337)-y*sin(.337)
                return model.ca*u+model.sa*dep,h+37.25,-model.sa*u+model.ca*dep+13.6
            points=[tilt(p) for p in points]
        verts.extend(xyz(p) for p in points)
        st.extend(model.textures.get(name,[(0,0)]*len(points)))
        ws.extend(weights(g,p) for p in points)
        for f,mid in zip(faces,paints):
            for tri in model.tris(points,f):
                polys.append(tuple(offset+x for x in tri));props.append((len(materials)-1 if name in model.textures else mid-1,soft and len(f)<=4))
    mesh=bpy.data.meshes.new(title);mesh.from_pydata(verts,[],polys);mesh.update()
    obj=bpy.data.objects.new(title,mesh)
    (accessories if title=='Pinecone' else puppet).objects.link(obj)
    midx=sorted(set(i for i,_ in props))
    for i in midx:mesh.materials.append(materials[i])
    for poly,(paint,soft) in zip(mesh.polygons,props):
        poly.material_index=midx.index(paint)
        poly.use_smooth=soft
    if any(x>0 for x,y in st):
        uv=mesh.uv_layers.new(name='Original artwork')
        for loop in mesh.loops:
            u,v=st[loop.vertex_index]
            uv.data[loop.index].uv=(u/2048,1-v/2048)
    bm=bmesh.new();bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    holes=sum(1 for e in bm.edges if not e.is_manifold)
    tiny=sum(1 for f in bm.faces if f.calc_area()<1.e-13)
    report[title]=[len(verts),len(polys),holes,tiny]
    bm.to_mesh(mesh);bm.free()
    if holes or tiny:print('Geometry check',title,holes,tiny)
    if title=='Pinecone':
        obj.location=xyz((-25,10,29));obj.hide_render=True;obj.hide_set(True)
        continue
    obj.parent=rig
    groups={b.name:obj.vertex_groups.new(name=b.name) for b in arm.bones}
    for i,links in enumerate(ws):
        for key,w in links:
            if w>0:groups[key].add([i],w,'REPLACE')
    mod=obj.modifiers.new("Songbao | Pose",'ARMATURE')
    mod.object=rig

rig.hide_set(False);rig.hide_render=False
# Bake a closed nod, breath and follow-through to a single action. The desktop
# app instead drives these parts from the four foot targets and input events.
scene.frame_start=1;scene.frame_end=97;scene.render.fps=24
for j in range(33):
    frame=j*3+1;theta=j*pi/16
    wave=sin(theta);breath=1-cos(2*theta)
    beat=max(0,cos(theta-pi))**8
    for b in rig.pose.bones:
        b.rotation_mode='XYZ'
        b.location=(0,0,0)
        b.rotation_euler=(0,0,0)
        if b.name=='Box':b.rotation_euler=(.027*sin(2*theta)+.15*beat,.10*wave,-.056*wave)
        if b.name=='Bow':b.rotation_euler=(.082*sin(2*theta-.5),.042*wave,.068*sin(2*theta))
        if b.name in tails:
            k=tails.index(b.name)
            b.rotation_euler=(.047*sin(2*theta-.44*k),0,.107*sin(theta-.56*k))
        if b.name=='Plush':
            b.location[1]=.0017*breath
            b.keyframe_insert(data_path='location',frame=frame)
        if b.name in legs:
            k=legs.index(b.name)
            b.location[1]=.0017*breath
            b.rotation_euler.x=(.58*beat if k==0 else 0)
            b.keyframe_insert(data_path='location',frame=frame)
        if b.name!='Root':b.keyframe_insert(data_path='rotation_euler',frame=frame)
rig.animation_data.action.name='Songbao | Pinky promise'
scene.frame_set(1)
bpy.ops.object.select_all(action='DESELECT')
for obj in puppet.objects:obj.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.ops.export_scene.gltf(filepath=str(output/'Songbao.glb'),export_format='GLB',use_selection=True,
    export_animations=True,export_skins=True,export_frame_range=True,export_force_sampling=True,
    export_extras=False,export_yup=True,export_animation_mode='ACTIVE_ACTIONS')
def look_at(o,target):o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()
def light(name,loc,energy,size,clr):
    lamp=bpy.data.lights.new(name,'AREA');lamp.energy=energy;lamp.shape='DISK';lamp.size=size;lamp.color=clr
    o=bpy.data.objects.new(name,lamp);stage.objects.link(o);o.location=loc;look_at(o,(0,0,.20))
    o.hide_set(True)
light('Warm window',(-.45,-.81,.92),8.6,.68,(1,.94,.83))
light('Softbox',(.74,-.48,.49),5.6,.86,(.93,.96,1))
light('Honey rim',(.04,.48,.82),11,.46,(1,.87,.68))
camera=bpy.data.cameras.new('Hero');camera.type='ORTHO';camera.ortho_scale=.50
obj=bpy.data.objects.new('Hero',camera);stage.objects.link(obj)
obj.location=(.879,-.926,.311);look_at(obj,(.013,.012,.20));scene.camera=obj;obj.hide_set(True)
scene.world=bpy.data.worlds.new('Vanilla')
scene.world.use_nodes=True
scene.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.76,.71,.73,1)
scene.world.node_tree.nodes.get('Background').inputs['Strength'].default_value=.45
scene.render.engine='CYCLES';scene.cycles.samples=14;scene.cycles.use_denoising=True
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=900;scene.render.resolution_y=900;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.render.film_transparent=True
scene.render.filepath='//Songbao-render.png'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        region=area.spaces.active.region_3d
        region.view_location=(0,0,.20);region.view_distance=.83;region.view_rotation=obj.rotation_euler.to_quaternion()
        region.view_perspective='ORTHO'
        area.spaces.active.overlay.show_overlays=False
        area.spaces.active.shading.color_type='TEXTURE'
        area.spaces.active.shading.light='STUDIO'
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
bpy.context.view_layer.objects.active=rig
bpy.context.preferences.filepaths.save_version=0
scene['Note']='1–97 帧循环，24 fps。松果收在 02 集合，默认隐藏。运行时另由 CatCursorWin 按动作驱动。'
bpy.ops.wm.save_as_mainfile(filepath=str(output/'Songbao.blend'))
(output/'mesh-check.json').write_text(json.dumps(report,indent=2),encoding='utf8')
print('MESH CHECK [vertices, triangles, open edges, degenerate faces]',[sum(row[k] for row in report.values()) for k in range(4)])
bpy.ops.render.render(write_still=True)
