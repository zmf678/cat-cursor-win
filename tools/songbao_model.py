"""Songbao. A shared authoring mesh for the desktop rasterizer and Blender.
Coordinates: X across, Y up, Z forward. 80 units is about 40 cm.
Run with CPython to rebuild assets, or Blender -b -P tools/songbao_model.py -- destination.
"""
import math, struct, sys
from pathlib import Path
from math import pi, cos, sin, sqrt, atan2
base=Path(__file__).resolve().parents[1]
meshes=[]
inks=[]
def vadd(p,q): return tuple(x+y for x,y in zip(p,q))
def mul(p,s): return tuple(x*s for x in p)
def sub(p,q): return vadd(p,mul(q,-1))
def mix(p,q,t): return vadd(mul(p,1-t),mul(q,t))
def cross(a,b): return a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]
def unit(v): return mul(v,1/max(1e-10,sqrt(sum(x*x for x in v))))
def sp(a,e): return math.copysign(abs(a)**e,a)
def clamp(a):return min(1,max(a,0))
def smooth(a): return clamp(a)**2*(3-2*clamp(a))
def add(name,group,color,points,faces,soft=False):
    if isinstance(color,str): color=[color]*len(faces)
    idx=[]
    for col in color:
        if col not in inks: inks.append(col)
        idx.append(1+inks.index(col))
    assert len(faces)==len(idx)
    meshes.append((name,group,points,faces,idx,soft))
def rings(name,group,color,sections,soft=True):
    # 'sections' run along a centreline. Each ring has identical winding.
    n=len(sections[0])
    v=[p for a in sections for p in a]
    faces=[]; colors=[]
    def face(f,j,i):
        faces.append(f)
        colors.append(color if isinstance(color,str) else color(j,i))
    for j in range(len(sections)-1):
        for i in range(n):
            a=j*n+i;b=j*n+(i+1)%n
            face((a,b,b+n,a+n),j,i)
    face(tuple(reversed(range(n))),0,0)
    face(tuple(range(len(v)-n,len(v))),len(sections)-2,0)
    add(name,group,colors,v,faces,soft)
def oval(name,g,col,center,size,n=12,m=7,exp=1,rot=0):
    rows=[]
    for j in range(m+1):
        b=(j/m-.5)*(pi-.073)
        r=abs(cos(b))**exp; y=sp(sin(b),exp)*size[1]
        row=[]
        for i in range(n):
            a=2*pi*i/n
            x=r*sp(cos(a),exp)*size[0];z=r*sp(sin(a),exp)*size[2]
            row.append(vadd(center,(x*cos(rot)-y*sin(rot),x*sin(rot)+y*cos(rot),z)))
        rows.append(row)
    rings(name,g,col,rows)
def tube(name,g,c,pts,rad,n=6):
    sections=[]; u=None
    for i,p in enumerate(pts):
        axis=unit(sub(pts[min(len(pts)-1,i+1)],pts[max(0,i-1)]))
        if u is None: u=(0,0,1) if abs(axis[2])<.88 else (0,1,0)
        v=unit(cross(axis,u));u=unit(cross(v,axis))
        r=rad if isinstance(rad,(int,float)) else rad[i]
        sections.append([vadd(p,vadd(mul(u,r*cos(a*2*pi/n)),mul(v,r*sin(a*2*pi/n)))) for a in range(n)])
    rings(name,g,c,sections)
def strip(name,g,c,polygon,vec):
    rings(name,g,c,[polygon,[vadd(p,vec) for p in polygon]],False)
def line(name,g,c,p,q,r,n=6):tube(name,g,c,[p,q],r,n)
def box(name,g,c,center,half):
    x,y,z=center;w,h,d=half
    strip(name,g,c,[(x-w,y-h,z-d),(x+w,y-h,z-d),(x+w,y+h,z-d),(x-w,y+h,z-d)],(0,0,2*d))
def curve(pts,n=5):
    s=[]
    for i in range(len(pts)-1):
        a,b,c,d=pts[max(i-1,0)],pts[i],pts[i+1],pts[min(len(pts)-1,i+2)]
        for j in range(n):
            t=j/n
            s.append(tuple(.5*(2*y+t*(-x+z+t*(2*x-5*y+4*z-w+t*(-x+3*y-3*z+w)))) for x,y,z,w in zip(a,b,c,d)))
    return s+[pts[-1]]
def convex(name,g,c,pts,apex,back):
    n=len(pts)
    f=[(n,i,(i+1)%n) for i in range(n)]+[(n+1,(i+1)%n,i) for i in range(n)]
    add(name,g,c if isinstance(c,str) else [c[i%len(c)] for i in range(n)]*2,pts+[apex,back],f)
def star(name,g,pt,r,rot=0,depth=.27):
    pts=[]
    for i in range(10):
        a=i*pi/5+rot;d=r if i%2==0 else r*.464
        pts.append(vadd(pt,(d*sin(a),d*cos(a),0)))
    convex(name,g,['ffeaba','e7ad56','ffda82','c68843','fbc964','af723f','ffda81','edb759','fff1b8','e7a453'],pts,
        vadd(pt,(0,0,depth*r)),vadd(pt,(0,0,-depth*r)))
# Deliver the actual crayon marks as UVs, not a vector approximation.
# Reference registration: three-quarter camera, 16.65 px per model unit.
# The board thickness, creases and flaps are real geometry, including their reverse faces.
textures={}
U=16.65
ca,sa=cos(.75),sin(.75)
pc,ps=cos(.086),sin(.086)
hc,hs=cos(.251),sin(.251)
nx=1071-U*sa*13.6
ny=1600-U*(37.25*pc-13.6*ca*ps)
W=15.8;front=28;rear=-.8;top=61.9
def projected(x,y,z):return (nx+U*(ca*x-sa*(z-13.6)),ny-U*(hc*(y-37.25)+hs*(x*sa+(z-13.6)*ca)))
def reverse(u,v,z):
    x=((u-nx)/U+sa*(z-13.6))/ca
    y=37.25+((ny-v)/U-hs*(x*sa+(z-13.6)*ca))/hc
    return x,y,z
def side(u,v,x):
    z=13.6+(x*ca-(u-nx)/U)/sa
    return reverse(u,v,z)
def uvmesh(name,group,v,f,uv,paint='debc7d',soft=False):
    assert name not in textures and len(v)==len(uv)
    textures[name]=uv;add(name,group,paint,v,f,soft)
def board(name,rows,uv,inner,paint):
    n=len(rows[0]);h=len(rows)
    verts=[v for r in rows for v in r]
    count=len(verts)
    back=[vadd(v,inner) for v in verts]
    faces=[]
    for j in range(h-1):
        for i in range(n-1):
            a=n*j+i
            faces.append((a,a+1,a+n+1,a+n))
    faces+=[tuple(p+count for p in reversed(f)) for f in faces]
    loop=list(range(n))+[n*i+n-1 for i in range(1,h)]+[n*(h-1)+i for i in range(n-2,-1,-1)]+[n*i for i in range(h-2,0,-1)]
    for i,a in enumerate(loop):
        b=loop[i-1]
        faces.append((a,b,b+count,a+count))
    pix=[v for r in uv for v in r]
    uvmesh(name,1,verts+back,faces,pix+pix,paint)
# From the real silhouette. The central fold jogs around the cloud, then
# wrinkles again just below the smile. The two panels use the same hinge line.
# left, center, right, depth delta in model units
levels=[
 (570,644,947,558,1266,659,0),
 (571,660,951,576,1266,673,.06),
 (572,755,970,675,1259,793,.16),
 (573,780,974,699,1259,818,.04),
 (574,789,954,709,1258,824,-.71),
 (575,801,966,722,1265,834,-.14),
 (576,817,952,735,1265,841,-.49),
 (580,869,955,855,1259,893,-.09),
 (577,879,955,897,1260,900,-.06),
 (575,894,961,909,1262,905,-.36),
 (581,902,954,918,1263,910,-.04),
 (582,932,953,931,1269,928,-.02),
 (583,948,951,944,1275,954,-.13),
 (584,958,950,948,1275,959,-.31)]
xf=[0,.055,.137,.178,.254,.343,.466,.593,.678,.786,.88,.953,1]
xs=[0,.048,.115,.28,.465,.648,.812,.918,.98,1]
fr=[];fruv=[];ri=[];riuv=[]
def panels(A,B,C,d,edge=None):
    F=[];G=[];Fuv=[];Guv=[]
    B=(948+(B[0]-948)*.21,B[1])
    d*=.53
    center=reverse(*B,28+d)
    for i,t in enumerate(xf):
        u,v=mix(A,B,t)
        if edge:v=edge[i]
        elif len(fr)<2:v-=4.0*sin(pi*t)
        z=28+d*t+.28*sin(pi*t)+.09*sin(t*2*pi)
        F.append(reverse(u,v,z))
        Fuv.append((u+(2.2 if i==0 else 0),v+(3 if not fr else -3 if edge else 0)))
    for i,t in enumerate(xs):
        u,v=mix(B,C,t)
        if len(ri)<2:v-=5.4*sin(pi*t)
        x=15.90+(center[0]-15.90)*math.exp(-18*t)+.14*sin(pi*t)
        if t>.8 and 3<=len(ri)<=8:x-=.27
        x=mix((x,),(reverse(u,v,-.48)[0],),smooth((t-.77)/.23))[0]
        G.append(side(u,v,x))
        Guv.append((u-(3 if i==len(xs)-1 else 0),v+(3 if not ri else -3 if edge else 0)))
    fr.append(F);ri.append(G);fruv.append(Fuv);riuv.append(Guv)
for a,b,c,d,e,f,k in levels:panels((a,b),(c,d),(e,f),k)
panels((584,1025),(949,979),(1275,972),-.08,[1025,1004,975,985,1000,1017,955,993,1014,953,962,974,979])
board('Smile panel',fr,fruv,(0,0,-.43),'967058')
board('Sun panel',ri,riuv,(-.46,0,0),'dfb87a')
# The second reference is mirrored. Reuse its sun on the unseen opposite cheek.
left=[]
for i,r in enumerate(ri):
    q=[]
    for j,(x,y,z) in enumerate(r):
        t=xs[j];A=fr[i][0]
        q.append((A[0]*(1-t)-15.85*t-.2*sin(pi*t),y+(A[1]-r[0][1])*(1-t),
            z+(A[2]-r[0][2])*(1-t)))
    left.append(q)
board('Far sun panel',left,riuv,(.43,0,0),'ddbc81')
# Close the top along the actual, uneven front edge.
rearRow=[mix(left[0][-1],ri[0][-1],t) for t in xf]
lid=fr[0]+rearRow
nv=len(xf)
add('Carton lid',1,'dfbd87',lid+[vadd(p,(0,-.44,0)) for p in lid],
    [(i,i+1,nv+i+1,nv+i) for i in range(nv-1)]+
    [(i+2*nv,i+3*nv,i+3*nv+1,i+2*nv+1) for i in range(nv-1)]+
    [(i,i+2*nv,i+2*nv+1,i+1) for i in range(nv-1)]+
    [(i+nv,i+nv+1,i+3*nv+1,i+3*nv) for i in range(nv-1)]+
    [(0,nv,3*nv,2*nv),(nv-1,3*nv-1,4*nv-1,2*nv-1)])
# A real parcel-tape fold at the back of the carton.
r0=left[0][-1];r1=ri[0][-1];r2=ri[-1][-1];r3=left[-1][-1]
rings('Reverse panel',1,'c19b70',[[L[-1],R[-1],vadd(R[-1],(0,0,.41)),vadd(L[-1],(0,0,.41))] for L,R in zip(left,ri)],False)
zback=r0[2]
strip('Packing tape',1,'eec994',[(-2.4,58.18,-.54),(2.4,58.18,-.54),(2.4,59.38,27.82),(-2.4,59.38,27.82)],(0,-.28,0))
box('Tape fold',1,'d6ae80',(0,56.75,zback-.03),(2.4,1.42,.08))
# Outboard crease angles, wavy edge of the corrugated board.
lip=[];luv=[]
for i,p in enumerate(ri[-1]):
    t=xs[i]
    u,v=mix((1107,1070),(1377,1057),t)
    z=p[2]-3.44+1.28*t
    lip.append(reverse(u,v,z))
    luv.append((u+3-7*t,v-4))
board('Open flap',[ri[-1],lip],[riuv[-1],luv],(0,-.46,0),'ebcb94')
farLip=[(-x,y,z) for x,y,z in lip]
farLip[0]=vadd(left[-1][0],(-8.32,-5.83,0))
farLip[-1]=vadd(left[-1][-1],(-8.32,-5.57,0))
for i,t in enumerate(xs):farLip[i]=mix(farLip[0],farLip[-1],t)
rings('Distant flap',1,'af8f70',[[a,b,vadd(b,(0,-.41,0)),vadd(a,(0,-.41,0))] for a,b in zip(left[-1],farLip)],False)
for row in [lip,farLip]:
    tube('Flute edge',1,'8a6248',[vadd(p,(0,-.27,0)) for p in row],.23)
    tube('Corrugation',1,'efd49d',[vadd(mix(row[0],row[-1],i/40),(.155 if row==lip else -.155,-.12-.28*(i%2),0)) for i in range(41)],.083,4)
# The pointed hat uses the original diagonal paper stripes. Angular UVs run
# around both sides of a true cone and stay attached as the box turns.
hatrows=[];hatUV=[]
for j in range(10):
    t=j/9
    r=.49+8.97*(1-t)
    row=[]
    for i in range(36):
        a=i*2*pi/36
        v=(-1.96*t+r*cos(a),58.12+20.48*t,13.5+.14*t+r*sin(a))
        row.append(v)
        u,y=projected(*v)
        y=clamp((y-329)/(574-329))*245+329
        cx=891+(y-328)*.079
        radius=min(125,5+(y-328)*.438)
        u=cx+cos(a+.75)*(radius-.5)
        hatUV.append((u,min(y,550+abs(u-945)*.145)))
    hatrows.append(row)
rings('Striped party hat',1,'fa929b',hatrows)
textures['Striped party hat']=hatUV
# The original illustration supplies the hand-painted eye, cut edges and ink.
# One smooth continuous stuffed body, including the soft bend up to the tail tip.
# The radius changes along a spline. An invisible joint line inside the torso
# blends the animated tail into the rump instead of attaching a rigid cone.
spine=[(24.5,29.4,.4,.45),(22,27.7,8.6,8.45),(16.2,25.2,13.25,14.38),(7.2,22.46,14.2,13.31),(-3.3,21.38,13.08,12),(-12,20.32,12.35,10.79),(-19,19.36,9.57,9.41),(-26,18.56,7.59,7.59),(-33,18.51,6.25,5.63),(-39,19.45,4.61,4.17),(-46,22.11,2.83,2.62),(-51,25.91,1.24,1.54),(-53,28.52,.23,.29)]
tail_shape=curve(spine,3)
def tring(row,t):
    z,y,w,h=row
    return (w*cos(t), y+h*sin(t),z)
rings('Stuffed dinosaur',7,'4a663d',[[tring(row,i*pi/12) for i in range(24)] for row in tail_shape])
# Carry the fuzzy boundary of the original lime patch around the haunch,
# keeping the underside, tail and chest in the darker dyed fabric.
cloth=[]
for j,(z,y,w,h) in enumerate(tail_shape):
    for i in range(24):
        a=i*pi/12
        highlight=abs(cos(a-.29))**1.82*smooth((j-7.2)/3.4)*smooth((22-j)/4.5)
        cloth.append((1179+9*math.sin(a+j*.38),1396-177*highlight+6*sin(a*3)))
textures['Stuffed dinosaur']=cloth
for s in (-1,1):
    row=[tring(r,(-.46 if s==1 else pi+.46)) for r in tail_shape]
    for i in range(4,len(row)-2):
        a,b=row[i],row[i+1]
        line('Stitches',7,'2f4428',mix(a,b,.07),mix(a,b,.78),.13,5)
# Dimensional fabric spines, shaded gutter at the roots.
def seam_height(z):
    a,b=min(zip(tail_shape,tail_shape[1:]),key=lambda p:abs((p[0][0]+p[1][0])*.5-z))
    return mix(a,b,(z-a[0])/(b[0]-a[0]))
# Root of every felt spike is inside the actual tail, including the narrow tip.
for j,(z,h,shift) in enumerate([(-11.5,4.76,2),(-17.2,4.96,1.93),(-23.7,4.63,1.3),(-30.8,4.39,.49),(-37.55,4.32,-.19),(-44.45,3.46,-1.51)]):
    a=4.1 if j==0 else 5.19 if j<3 else 4.68
    _,y,w,r=seam_height(z)
    def root(p):
        _,cy,_,radius=seam_height(p)
        return (0,cy+radius*.46,p)
    width=min(1.7,w*.34)
    convex('Felt spine',7,['6b653c','454529','8b7f53'],[root(z+a),(0,y+r+h,z-shift),root(z-a)],(width,y+r*.76,z),(-width,y+r*.76,z))
# A single folded cloth label sewn into the underside near the tail tip.
a=[(1.75,22.05,-47.6),(2.52,19.94,-44.95),(2.38,17.18,-47.52),(1.74,19.75,-50.11)]
strip('Fabric tag',7,'f5ebd7',a,(.20,-.1,0))
for j in range(3):
    line('Tag mark',7,'836c6a',vadd(mix(a[0],a[1],.27+j*.19),(.24,-.61,-.58)),vadd(mix(a[3],a[2],.27+j*.19),(.28,.35,.35)),.12,5)
def limb(i):
    sign=1 if i%2==0 else -1
    arm=i<2
    group=i+3;hip=12.24 if arm else -7.85
    profile=[(27.37,11.15,0,.56),(25.61,11.5,0,3.47),(22.25,12.37,.39,4.74),
        (16.86,13.19,.73,4.71),(11.08,13.53,1.84,5.83),(7.9,13.65,2.55,6.05),(5.38,13.77,2.93,5.49),(3.69,13.8,3.1,4.21),(2.91,13.8,3.23,.7)]
    if not arm:profile=[(y*1.05-2.71,x-1.75,-z*1.14,r*.99) for y,x,z,r in profile]
    rows=[]
    for y,x,d,r in curve(profile,2):
        def section(a):
            return sign*x+cos(a)*r*1.065,y,hip+d+sin(a)*r*1.077+(.57 if arm else -1.49)*smooth((14-y)/10)
        rows.append([section(k*2*pi/16) for k in range(16)])
    # UV stations for the three visible stuffed feet on the original sheet.
    # Mirror onto the concealed side, keeping painted highlights on the cloth.
    label=('Front paw' if arm else 'Hind paw')+str(i)
    hand=[(1083,1178,10),(1091,1204,46),(1087,1243,76),(1084,1322,67),
          (1067,1412,83),(1053,1466,97),(1046,1525,80),(1043,1564,42),(1043,1572,10)]
    far=[(797,1279,10),(796,1300,40),(787,1341,52),(764,1381,76),
         (748,1441,87),(742,1480,89),(736,1515,72),(734,1546,41),(735,1552,10)]
    foot=[(1275,1282,8),(1278,1303,27),(1280,1330,51),(1295,1385,67),
          (1309,1456,81),(1321,1507,90),(1338,1557,67),(1342,1582,37),(1344,1589,7)]
    stations=curve((hand if i==0 else far) if arm else foot,2)
    textures[label]=[(x+w*cos(k*2*pi/16+.75),y) for x,y,w in stations for k in range(16)]
    rings(label,group,
        lambda j,k:('8daa4e' if j>=13 or (k in (7,8) if sign==1 else k in (0,15)) else 'bcc761') if arm else ('87a755' if j>13 else 'a8b655'),rows)
    if arm:
        for j in range(-1,2):
            x=sign*13.8+j*3.5;z=hip+5.4-abs(j)*.85
            convex('Cloth claw',group,['9d845e','565036','867650','574d36'],[(x+1.99,4.97,z),(x,4.97,z+2.11),(x-1.99,4.97,z),(x,4.97,z-2.11)],(x,5.8,z),(x+j*.38,.08+abs(j)*.89,z+1.31))
for i in range(4):limb(i)
# The visible neck is bottle green behind the torn edge of the carton.
oval('Neck insert',0,'45683b',(0,35.68,14.34),(13.15,8.4,11.93),20,10,.8)
# Sailor collar. Two panels flare down over the shoulders. Stripes follow the fabric.
def collar(a,t):
    f=cos(a);off=abs(sin(a))
    h=31.2-3.12*(1-f)/2-2.05*off
    low=23.09+5*(1-f)/2+2.4*off+4.3*math.exp(-a*a*22)-4.35*math.exp(-((abs(a)-.39)/.37)**2)
    rx=13.32+(5.36+.47*off)*t
    rz=12.88+(3.46+2.81*max(0,-f))*t
    return (rx*sin(a),h+7.41+(low-h-7.41)*t+.74*sin(pi*t),13.23+rz*f)
for s in (-1,1):
    rows=[]
    for a in [0,.10,.23,.39,.55,.76,.95,1.17,1.38,1.57,1.76,1.97,2.24,2.47,2.76,pi]:
        seq=[collar(s*a,t) for t in (0,.29,.69,.742,.81,.858,1)]
        rows.append(seq+[vadd(p,(-s*.24*abs(sin(a)),-.32,-.4*cos(a))) for p in reversed(seq)])
    rings('Sailor collar',0,lambda j,k: ('e2d290' if k in (2,4) else '294e5a' if k<2 else '78a0a2' if k<6 else '1e3b4b'),rows)
    tube('Bias trim',0,'213e51',[r[6] for r in rows],.226)
# A pair of stuffed satin loops, pinch pleats and tapered ends below the gold pin.
for s in (-1,1):
    rows=[]
    for x,y,h,d in [(0,31,.71,.41),(1.8,31,2,1.55),(4.35,31.14,3.23,2.01),(6.85,31,4.26,2.41),(7.92,31,3.49,1.93),(8.24,31.04,1.64,.66)]:
        rows.append([(s*x,y+h*sp(cos(a*pi/6),.74),29.05+sin(a*pi/6)*d-x*.018) for a in range(12)])
    label='Amethyst ribbon'+str(s)
    stations=[(743,1082,3),(742,1080,18),(736,1080,37),(716,1084,49),(705,1090,42),(700,1103,19)] if s<0 else [(858,1081,4),(862,1079,18),(874,1072,46),(904,1073,58),(917,1081,50),(925,1093,23)]
    textures[label]=[(x,y-r*sp(cos(a*pi/6),.74)) for x,y,r in stations for a in range(12)]
    rings(label,2,lambda j,i:'584174' if i<4 else '412c54',rows)
    tube('Pleat',2,'382748',[(s*1.55,31,30.42),(s*3.9,31.99,30.88),(s*5.36,32.35,31.05)],[.35,.36,.05])
    tube('Satin edge',2,'876696',[(s*3.78,33.8,29.9),(s*5.72,34.6,29.34),(s*6.85,35.04,29.39)],[.1,.15,.07])
    r=[(s*1.24,31,29.25),(s*6.44,21.46,29.3),(s*2.55,20.1,29.94),(s*.38,29.4,30)]
    strip('Bow tails',2,'65416f' if s==-1 else '513465',r,(0,0,-.64))
oval('Knot',2,'482e60',(0,31,30.28),(2.5,2.75,1.37))
star('Wish pin',2,(0,31.28,32.01),3.47,-.126,.4)
# Give the stuffed bow room to project past the two diagonal collar panels.
for _,kind,points,*rest in meshes:
    if kind==2:
        for k,(x,y,z) in enumerate(points):
            points[k]=(x*.997,31+(y-31)*1.063,z+.26)
# Nearer hips, short plush trunk, curved tail and off-centre knot.
for name,kind,points,*rest in meshes:
    for i,(x,y,z) in enumerate(points):
        if kind==7:
            k=smooth((-z+4)/30)
            fall=2.54*smooth((-z+7)/23)-1.46*smooth((-z-35)/15)
            points[i]=(x+5.48*k,y-fall,z+6.95*smooth((-z+3)/26))
        if kind==2:
            a=.38
            points[i]=(x*cos(a)+(z-14.1)*sin(a),y+2.55,14.1-x*sin(a)+(z-14.1)*cos(a))
        if name=='Sailor collar' or name=='Bias trim':
            a=.30*smooth((z-8)/15)
            points[i]=(x*cos(a)+(z-14.1)*sin(a),y+1.77,14.1-x*sin(a)+(z-14.1)*cos(a))
# The toy is a separate 3D prop for drags. Its pivot is at the origin.
oval('Cone core',10,'82452e',(0,0,0),(6.47,8.94,6.47))
for j in range(5):
    y=-6.1+j*3.2;r=(4.22,5.68,6.07,5.44,3.38)[j]
    for i in range(7):
        a=(i+.5*(j%2))*2*pi/7
        def lobe(dx,dy,dr):return (cos(a)*(r+dr)+dx*sin(a),y+dy,sin(a)*(r+dr)-dx*cos(a))
        convex('Cone scales',10,['f2b563','c5783d','ad6037','d4904b'],[lobe(0,2.61,.31),lobe(2.74,.29,-.09),lobe(0,-2.48,-.89),lobe(-2.74,.3,-.09)],lobe(0,.04,1.62),lobe(0,0,-2))
line('Stalk',10,'724433',(0,7,0),(1,10.19,0),.79)
oval('Leaf',10,'93b956',(3.21,9,0),(3.25,1.25,1.18),10,5,1,.29)

# Ear clipping keeps the concave teeth and flap shapes identical in both exporters.
def tris(v,f):
    if len(f)==3:return [tuple(f)]
    if len(f)==4:return [(f[0],f[1],f[2]),(f[2],f[3],f[0])]
    q=list(f);out=[]
    norm=(0,0,0)
    for i in range(len(q)):norm=vadd(norm,cross(v[q[i-1]],v[q[i]]))
    def turn(a,b,c):
        d=cross(sub(v[b],v[a]),sub(v[c],v[a]))
        return sum(x*y for x,y in zip(d,norm))
    while len(q)>3:
        for k,b in enumerate(q):
            a,c=q[k-1],q[(k+1)%len(q)]
            if turn(a,b,c)<1e-10:continue
            if any(min(turn(a,b,j),turn(b,c,j),turn(c,a,j))>=-1e-9 for j in q if j not in (a,b,c)):continue
            out.append((a,b,c));q.pop(k);break
        else:
            return [(f[0],f[i-1],f[i]) for i in range(2,len(f))]
    return out+[tuple(q)]
def write_mesh():
    path=base/'assets/Songbao/Songbao.mesh'
    path.parent.mkdir(exist_ok=True,parents=True)
    verts=[];faces=[]
    for name,group,v,f,ids,_ in meshes:
        # Normalize winding once per closed piece to enable back-face culling.
        triangles=[(*tri,idx) for face,idx in zip(f,ids) for tri in tris(v,face)]
        volume=sum(sum(x*y for x,y in zip(v[a],cross(v[b],v[c]))) for a,b,c,_ in triangles)
        for a,b,c,idx in triangles:
            if volume<0:b,c=c,b
            faces.append(struct.pack('<HHHB',a+len(verts),b+len(verts),c+len(verts),idx))
        uv=textures.get(name,[(0,0)]*len(v))
        assert len(uv)==len(v)
        verts.extend(struct.pack('<fffBff',*p,group,*st) for p,st in zip(v,uv))
    assert len(inks)<128 and len(verts)<65536
    with path.open('wb') as output:
        output.write(struct.pack('<4siii',b'SB02',len(inks),len(verts),len(faces)))
        for c in inks:output.write(struct.pack('<I',int(c,16)))
        output.writelines(verts);output.writelines(faces)
    print('Songbao',len(meshes),'parts',len(inks),'colors',len(verts),'vertices',len(faces),'triangles')
if __name__=='__main__' and 'bpy' not in sys.modules:write_mesh()
