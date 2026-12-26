from pathlib import Path
import numpy as np
import struct,json
from scipy.ndimage import gaussian_filter
doc={'asset':{'version':'2.0','generator':'Cat Cursor Win - Doro neutral mesh export'},"scene":0,"scenes":[{"nodes":[0]}],
     "nodes":[{"name":"Doro 3D","children":[1,2]},{"name":"Head","children":[]},{"name":"Body","children":[]}],
     'meshes':[],'accessors':[],'bufferViews':[],
     'materials':[{'name':'Pink rose | illustrated','pbrMetallicRoughness':{'baseColorTexture':{'index':0},'metallicFactor':0,'roughnessFactor':.82}},
        {'name':'Ivory','pbrMetallicRoughness':{'baseColorFactor':[.971,.961,.992,1],'metallicFactor':0,'roughnessFactor':.86}}],
     'images':[{'bufferView':0,'mimeType':'image/png'}],'textures':[{'source':0,'sampler':0}],
     'samplers':[{'magFilter':9729,'minFilter':9987,'wrapS':33071,'wrapT':33071}]}
buf=bytearray()
def view(b,target=None):
    while len(buf)%4:buf.append(0)
    item=dict(buffer=0,byteOffset=len(buf),byteLength=len(b))
    if target:item['target']=target
    doc['bufferViews'].append(item)
    buf.extend(b)
    return len(doc['bufferViews'])-1
def accessor(a,typ):
    code=5125 if typ=='SCALAR' else 5126
    z=np.ascontiguousarray(a,dtype='<u4' if code==5125 else '<f4')
    assert np.isfinite(z).all()
    d={'bufferView':view(z.tobytes(),34963 if code==5125 else 34962),'count':len(z),'type':typ,'componentType':code}
    if typ=='VEC3':d.update(min=z.min(axis=0).tolist(),max=z.max(axis=0).tolist())
    doc['accessors'].append(d);return len(doc['accessors'])-1
view(Path('map261.png').read_bytes())
def mesh(name,verts,faces,uv=None):
    v=np.array(verts)/84.
    f=np.array(faces)
    assert f.min()>=0 and f.max()<len(v)
    tri=v[f]
    q=np.cross(tri[:,1]-tri[:,0],tri[:,2]-tri[:,0])
    good=(np.linalg.norm(q,axis=1)>1e-12)
    f=f[good];q=q[good]
    if np.sum(np.einsum('ij,ij->i',v[f[:,0]],q))<0:
        f=f[:,::-1]
        q=-q
    _,keys=np.unique(np.round(v,6),axis=0,return_inverse=True)
    keys=keys.ravel()
    normals=np.zeros_like(v)
    for j in range(3):np.add.at(normals,keys[f[:,j]],q)
    normal=normals[keys]
    norm=np.linalg.norm(normal,axis=1)
    normal[norm<1e-15]=(0,1,0)
    normal/=np.linalg.norm(normal,axis=1)[:,None]
    att={'POSITION':accessor(v,'VEC3'),'NORMAL':accessor(normal,'VEC3')}
    if uv is not None:att['TEXCOORD_0']=accessor(uv,'VEC2')
    node=1 if uv is not None else 2
    doc['nodes'][node]['children'].append(len(doc['nodes']))
    doc['nodes'].append({'mesh':len(doc['meshes']),'name':name})
    doc['meshes'].append({'name':name,'primitives':[{'attributes':att,'indices':accessor(f.ravel(),'SCALAR'),'material':0 if uv is not None else 1}]})
with open("mesh261.bin","rb") as file:
    n,=struct.unpack('<i',file.read(4))
    names=['Face','Bob','Fringe','Parting','Left fringe','Left lock','Left tip','Right lock','Right tip','Flyaway','Rose','White bow A','White bow B','White ribbon A','White ribbon B','Violet bow A','Violet bow B','Violet ribbon A','Violet ribbon B','Front knot','Back knot']
    assert len(names)==n
    for i in range(n):
        part,rows,num=struct.unpack('<iii',file.read(12))
        v=np.fromfile(file,'<f8',count=3*rows*num).reshape(rows,num,3)
        v=np.concatenate([v,v[:,:1]],axis=1)
        a=np.arange(rows*(num+1)).reshape(rows,num+1)
        t=a[:-1,:-1].ravel()
        f=np.vstack([np.stack([t,t+num+1,t+1],axis=1),np.stack([t+1,t+num+1,t+num+2],axis=1)])
        uv=np.stack([(a%(num+1))/num,(a//(num+1))/(rows-1)],-1)
        uv=(uv.reshape(-1,2)*372+6+np.array([i%5,i//5])*384)/2048
        mesh(names[i],v.reshape(-1,3),f,uv)
    limbs=np.fromfile(file,'<f8').reshape(4,3,3)*[1,-1,1]
# Surface nets from the renderer's authored torso and tapered joint volumes.
def body(name,ellipsoids,step):
    low=np.min([c-r for c,r in ellipsoids],axis=0)-step*3
    high=np.max([c+r for c,r in ellipsoids],axis=0)+step*3
    x,y,z=np.ogrid[low[0]:high[0]:step,low[1]:high[1]:step,low[2]:high[2]:step]
    grid=np.full((len(x),y.shape[1],z.shape[2]),10.,dtype=np.float32)
    for c,r in ellipsoids:
        b=(np.sqrt(((x-c[0])/r[0])**2+((y-c[1])/r[1])**2+((z-c[2])/r[2])**2)-1)*min(r)
        if r[0]>9:
            grid[:]=np.minimum(grid,b)-np.maximum(1-np.abs(grid-b)/2,0)**2*.5
        else: np.minimum(grid,b,out=grid)
    grid=gaussian_filter(grid,1.32)
    indices=np.arange(grid.size).reshape(grid.shape)
    delta=np.array(indices.strides)//indices.itemsize
    center=np.zeros((grid.size,3))
    count=np.zeros(grid.size,dtype=int)
    faces=[]
    for j in range(3):
        ca,cb=delta[(j+1)%3],delta[(j+2)%3]
        a=np.array(np.nonzero(np.diff(grid<0,axis=j))).T
        link=indices[tuple(a.T)]
        va=grid.ravel()[link];vb=grid.ravel()[link+delta[j]]
        surface=a.astype(float)
        surface[:,j]+=va/(va-vb)
        corners=np.stack([link,link-ca,link-ca-cb,link-cb],axis=1)
        for corner in corners.T:
            np.add.at(center,corner,surface);np.add.at(count,corner,1)
        corners[va>0]=corners[va>0,::-1]
        faces.extend([corners[:,[0,1,2]],corners[:,[0,2,3]]])
    filled=count>0
    v=low+step*center[filled]/count[filled,None]
    f=(np.cumsum(filled)-1)[np.vstack(faces)]
    mesh(name,v,f)
def limb(i):
    a,k,b=limbs[i]
    ctrl=2*k-(a+b)*.5
    arm=i<2
    r0,r1=(4.7,3.48) if arm else (7.65,3.29)
    return [((1-t)**2*a+2*t*(1-t)*ctrl+t*t*b,np.full(3,r0+(r1-r0)*t**(1 if arm else 1.92))) for t in np.linspace(0,1,24)]
ell=[(np.array([0,y,0]),np.array([a,b,c])) for y,a,b,c in [(21,17.75,10.6,12.95),(25.232,17.35,14.5,12.55),(17.4,17.1,6.3,11.85),(32.708,15.45,11.9,11),(37.2,13.6,9.3,9.8)]]
body('Torso and legs',ell+limb(2)+limb(3),.55)
body('Left arm',limb(0),.36);body('Right arm',limb(1),.36)
while len(buf)%4:buf.append(0)
doc['buffers']=[{'byteLength':len(buf)}]
s=json.dumps(doc,ensure_ascii=False,separators=(',',':')).encode('utf-8')
s+=b' '*((-len(s))%4)
Path('Doro-v2.6.1.glb').write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(buf)+len(s),len(s),0x4e4f534a)+s+struct.pack('<II',len(buf),0x004e4942)+buf)
print('meshes',len(doc['meshes']),'vertices',sum(doc['accessors'][p['primitives'][0]['attributes']['POSITION']]['count'] for p in doc['meshes']))
