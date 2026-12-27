"""Validate GLB and Blender offline reloading, skinning, textures, and motion."""
import json,struct,bpy,sys
from pathlib import Path
out=Path(sys.argv[sys.argv.index('--')+1])
data=(out/'Songbao.glb').read_bytes()
magic,v,length,n,mode=struct.unpack_from('<4sIIII',data)
assert magic==b'glTF' and v==2 and length==len(data)
g=json.loads(data[20:20+n])
assert len(g['skins'])==1 and len(g['skins'][0]['joints'])==12
assert len(g['animations'])==1
assert len(g['images'])==1 and 'bufferView' in g['images'][0]
assert not any('uri' in x for x in g['buffers'])
assert all('skin' in node for node in g['nodes'] if 'mesh' in node)
assert sum(int('baseColorTexture' in m.get('pbrMetallicRoughness',{})) for m in g['materials'])>0
print('GLB',[(k,len(g[k])) for k in ['skins','meshes','images','animations','nodes','materials']])
for fmt in ['blend','glb']:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    if fmt=='blend':bpy.ops.wm.open_mainfile(filepath=str(out/'Songbao.blend'))
    else:bpy.ops.import_scene.gltf(filepath=str(out/'Songbao.glb'))
    scene=bpy.context.scene
    assert any(img.size[0]==2048 and img.size[1]==2048 and (img.packed_file or fmt=='glb') for img in bpy.data.images)
    rigs=[a for a in scene.objects if a.type=='ARMATURE']
    assert len(rigs)==1 and len(rigs[0].pose.bones)==12
    print(fmt,'animation count',len(bpy.data.actions))
    assert len(bpy.data.actions)
    frames=[]
    for frame in (1,25,49,73,97):
        scene.frame_set(frame)
        deps=bpy.context.evaluated_depsgraph_get()
        objs=[a for a in deps.objects if a.type=='MESH' and not a.hide_render]
        verts=[a.matrix_world@v.co for a in objs for v in a.data.vertices]
        assert verts
        lo,hi=min(v.z for v in verts),max(v.z for v in verts)
        print(fmt,frame,'objects',len(objs),'height',round(hi-lo,4))
        assert .36<hi-lo<.46
        frames.append(verts)
    delta=max((x-y).length for x,y in zip(frames[0],frames[2]))
    print('Animated vertex delta m:',delta)
    assert .009<delta<.3
print('PASS real model, 12 joints, packed portrait and animated reload')
