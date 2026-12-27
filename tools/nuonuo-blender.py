from pathlib import Path
import bpy,bmesh,math,mathutils
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=str(Path("Nuonuo.glb").resolve()))
scene=bpy.context.scene
scene.render.engine='CYCLES';scene.cycles.samples=8;scene.cycles.use_denoising=False
scene.render.resolution_x=820;scene.render.resolution_y=944;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.view_settings.view_transform='Standard'
world=bpy.data.worlds.new('暖白背景');scene.world=world;world.use_nodes=True
world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.972,.938,.914,1)
bpy.context.view_layer.update()
objects=[o for o in scene.objects if o.type=='MESH']
empties=[o for o in scene.objects if o.type=='EMPTY']
assert len(objects)>=24
pos={e.name:e.matrix_world.translation.copy() for e in empties}
groups={o:o.parent.name for o in objects}
for o in objects:
    mat=o.matrix_world.copy()
    o.parent=None;o.matrix_world=mathutils.Matrix.Identity(4);o.data.transform(mat)
    bm=bmesh.new();bm.from_mesh(o.data)
    bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00000045)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    if bm.calc_volume(signed=True)<0:bmesh.ops.reverse_faces(bm,faces=list(bm.faces))
    holes=[x for x in bm.edges if not x.is_manifold]
    if holes:print('OPEN',o.name,len(holes))
    bm.to_mesh(o.data);bm.free();o.data.update()
    for poly in o.data.polygons:poly.use_smooth=True
for e in empties:bpy.data.objects.remove(e,do_unlink=True)
mat=objects[0].active_material;mat.name='糯糯 | 绘制色'
tex=next(n for n in mat.node_tree.nodes if n.type=='TEX_IMAGE')
image=tex.image
if not image.packed_file:image.pack()
image.name='糯糯 • 4096'
mat.node_tree.nodes.clear()
tree=mat.node_tree
tex=tree.nodes.new('ShaderNodeTexImage');tex.image=image;tex.location=(-340,0)
em=tree.nodes.new('ShaderNodeEmission');em.location=(30,0)
out=tree.nodes.new('ShaderNodeOutputMaterial');out.location=(270,0)
tree.links.new(tex.outputs['Color'],em.inputs['Color']);tree.links.new(em.outputs[0],out.inputs[0])
rig_data=bpy.data.armatures.new("Nuonuo controls")
rig=bpy.data.objects.new("糯糯 | 姿态骨架",rig_data);scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig;rig.select_set(True)
rig_data.display_type='STICK'
rig.show_in_front=False
bpy.ops.object.mode_set(mode='EDIT')
bones={}
def bone(name,start,end,parent=None):
    b=rig_data.edit_bones.new(name)
    b.head=start;b.tail=end
    if parent:b.parent=bones[parent]
    bones[name]=b
bone('Root',(0,0,0),(0,0,.105))
bone('Spine',pos['Spine'],pos['Head'],'Root')
bone('Head',pos['Head'],pos['Head']+Vector((0,0,.36)),'Spine')
bone('Hair',pos['Head']+Vector((0,.12,.16)),pos['Head']+Vector((0,.17,-.22)),'Head')
for suffix,sign in [('.L',1),('.R',-1)]:
    a=pos['Arm'+suffix]
    bone('Arm'+suffix,a,a+Vector((.047*sign,-.018,-.258)),'Spine')
    bone('Leg'+suffix,pos['Leg'+suffix],pos['Foot'+suffix],'Spine')
    bone('Foot'+suffix,pos['Foot'+suffix],pos['Foot'+suffix]+Vector((0,-.064,-.027)),'Leg'+suffix)
bpy.ops.object.mode_set(mode='OBJECT')
for o in objects:
    name=groups[o]
    o.parent=rig
    group=o.vertex_groups.new(name=name)
    if name=='Hair':
        support=o.vertex_groups.new(name='Head')
        for v in o.data.vertices:
            w=min(1,max(0,(.75-v.co.z)/.43))
            group.add([v.index],w,'REPLACE');support.add([v.index],1-w,'REPLACE')
    else:
        group.add(list(range(len(o.data.vertices))),1,'REPLACE')
    o.modifiers.new("糯糯","ARMATURE").object=rig
# Outline only the complete figure, never the seams between overlapping locks.
scene.render.use_freestyle=True
fs=bpy.context.view_layer.freestyle_settings
ls=fs.linesets[0] if len(fs.linesets) else fs.linesets.new("Contour")
ls.select_crease=False;ls.select_border=False;ls.select_silhouette=False
ls.select_contour=False;ls.select_external_contour=True;ls.select_material_boundary=False
if ls.linestyle is None:ls.linestyle=bpy.data.linestyles.new("Contour")
ls.linestyle.color=(.075,.098,.105)
ls.linestyle.thickness=1.45
cam=bpy.data.cameras.new('正交镜头');camera=bpy.data.objects.new('正面',cam);scene.collection.objects.link(camera);scene.camera=camera
cam.type='ORTHO';cam.ortho_scale=1.15
def at(angle):
    camera.location=(4*math.sin(angle),-4*math.cos(angle),.497)
    camera.rotation_euler=(Vector((0,0,.497))-camera.location).to_track_quat('-Z','Y').to_euler()
at(0)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_perspective='CAMERA'
        area.spaces.active.overlay.show_overlays=False
        area.spaces.active.shading.type='SOLID'
        area.spaces.active.shading.color_type='TEXTURE'
        area.spaces.active.shading.light='FLAT'
for obj in scene.objects:obj.select_set(False)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
scene.render.filepath="//Nuonuo.png";scene.render.fps=60
bpy.ops.wm.save_as_mainfile(filepath=str(Path('Nuonuo.blend').resolve()),compress=True)
print('PASS:', len(objects),len(rig_data.bones),image.packed_file.size)
for name,theta in [('front',0),('side',-.8),('back',math.pi)]:
    at(theta)
    scene.render.filepath=str(Path('rig-'+name+'.png').resolve())
    bpy.ops.render.render(write_still=True)
