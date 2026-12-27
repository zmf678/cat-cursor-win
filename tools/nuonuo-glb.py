"""Write a portable, Y-up Nuonuo model from the app's reference pose."""
import json
import struct
from pathlib import Path
import numpy as np

doc = {
    "asset": {"version":"2.0", "generator":"Cat Cursor Win | Nuonuo"},
    "scene":0, "scenes":[{"nodes":[0]}],
    "nodes":[{"name":"Nuonuo", "children":[]}],
    "meshes":[], "accessors":[], "bufferViews":[],
    "extensionsUsed":["KHR_materials_unlit"],
    "materials":[{"name":"Nuonuo | illustration", "doubleSided":False,
                  "extensions":{"KHR_materials_unlit":{}},
                  "pbrMetallicRoughness":{"baseColorTexture":{"index":0},
                      "roughnessFactor":.91,"metallicFactor":0}}],
    "images":[{"mimeType":"image/png","bufferView":0}],
    "textures":[{"source":0,"sampler":0}],
    "samplers":[{"magFilter":9729,"minFilter":9987,"wrapS":33071,"wrapT":33071}]
}
buf = bytearray()

def view(data, target=None):
    buf.extend(bytes(-len(buf)%4))
    d = {"buffer":0,"byteOffset":len(buf),"byteLength":len(data)}
    if target:
        d["target"]=target
    doc["bufferViews"].append(d)
    buf.extend(data)
    return len(doc["bufferViews"])-1

def acc(values,kind):
    idx=kind=="SCALAR"
    a=np.ascontiguousarray(values,dtype="<u4" if idx else "<f4")
    assert np.all(np.isfinite(a))
    d={"bufferView":view(a.tobytes(),34963 if idx else 34962),
       "componentType":5125 if idx else 5126,"type":kind,"count":len(a)}
    if kind=="VEC3":
        d.update(min=a.min(axis=0).tolist(),max=a.max(axis=0).tolist())
    doc["accessors"].append(d)
    return len(doc["accessors"])-1

def mesh(name, bone, v, rect):
    x,y,dx,dy=rect
    rows,ring=v.shape[:2]
    v=np.concatenate([v,v[:,:1]],axis=1)
    grid=np.arange(v.shape[0]*v.shape[1]).reshape(v.shape[:2])
    a=grid[:-1,:-1].ravel()
    b=a+ring+1
    f=np.vstack([np.stack([a,a+1,b],1),np.stack([b,a+1,b+1],1)])
    uv=(np.stack([(grid%(ring+1))/ring,(grid//(ring+1))/(rows-1)],-1).reshape(-1,2)*[dx,dy]+[x,y])/4096.
    v=v.reshape(-1,3)/scale
    tri=v[f]
    cross=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    keep=np.linalg.norm(cross,axis=1)>1e-11
    f,cross=f[keep],cross[keep]
    volume=np.sum(np.einsum('ij,ij->i',v[f[:,0]],cross))
    if volume<0:
        f=f[:,::-1]
        cross=-cross
    assert abs(volume)>1e-10
    # Accumulate area normals at the shared geometric seam and both poles.
    _,weld=np.unique(np.round(v,7),axis=0,return_inverse=True)
    weld=weld.ravel()
    total=np.zeros_like(v)
    for k in range(3):
        np.add.at(total,weld[f[:,k]],cross)
    normals=total[weld]
    n=np.linalg.norm(normals,axis=1)
    normals[n<1e-12]=(0,1,0)
    normals/=np.linalg.norm(normals,axis=1)[:,None]
    assert np.all((uv>=0)&(uv<=1)) and f.max()<len(v)
    attr={"POSITION":acc(v,"VEC3"),"NORMAL":acc(normals,"VEC3"),"TEXCOORD_0":acc(uv,"VEC2")}
    parent=doc["nodes"][bone+1]
    parent["children"].append(len(doc["nodes"]))
    doc["nodes"].append({"mesh":len(doc["meshes"]),"name":name})
    doc["meshes"].append({"name":name,"primitives":[{"attributes":attr,"indices":acc(f.ravel(),"SCALAR"),"material":0}]})

names=['Head','Hair','Spine','Arm.L','Arm.R','Leg.L','Leg.R','Foot.L','Foot.R']
parents=[2,0,-1,2,2,2,2,5,6]
materials=['Face','Crown','Bangs','Bob','Tip','Outer wave','Back curl A','Back curl B',
           'Blouse','Skirt','Collar','Ribbon','Knot','Red sleeve','Crossed sleeve','Hand','Socks','Shoes','Control','Petticoat']
scale=80.
view(Path('nuonuo-atlas.png').read_bytes())
with open('nuonuo.bin','rb') as source:
    count,=struct.unpack('<i',source.read(4))
    pivot=np.fromfile(source,dtype='<f4',count=27).reshape(9,3).astype(float)
    for name in names:doc['nodes'].append({'name':name,'children':[]})
    for i,parent in enumerate(parents):
        doc['nodes'][parent+1]['children'].append(i+1)
        doc['nodes'][i+1]['translation']=((pivot[i]-(pivot[parent] if parent>=0 else 0))/scale).tolist()
    for i in range(count):
        part,bone,rows,ring,*rect=struct.unpack('<8i',source.read(32))
        points=np.fromfile(source,dtype='<f4',count=rows*ring*3).reshape(rows,ring,3)
        mesh(f'{i+1:02} {materials[part-90]}',bone,points-pivot[bone],rect)
    assert not source.read(1)
buf.extend(bytes(-len(buf)%4))
doc['buffers']=[{'byteLength':len(buf)}]
s=json.dumps(doc,separators=(',',':')).encode()
s+=b' '*(-len(s)%4)
path=Path('Nuonuo.glb')
path.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(s)+len(buf),len(s),0x4e4f534a)+s+
                 struct.pack('<II',len(buf),0x004e4942)+buf)
print(f'{path}: {count} parts, {len(names)} pivot groups, {path.stat().st_size} bytes')
