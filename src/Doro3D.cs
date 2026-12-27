using System;
using System.Drawing;

namespace CatCursorWin.Paw
{
    // An upright rig fitted to the three supplied orthographic views. Character
    // coordinates are translated only after retargeting, including rolls and flips.
    internal sealed partial class Cat
    {
        internal const int Doro = 7, Phoebe = 8, Nuonuo = 9;
        bool Biped { get { return coat == Doro || coat == Phoebe || coat == Nuonuo; } }
        static readonly Axes Upright = new Axes(V.X,new V(0,-1,0),V.Z);
        struct Projected { public float x,y,z,light; public V bind; }
        readonly Projected[] meshA=new Projected[DoroMesh.Ring];
        readonly Projected[] meshB=new Projected[DoroMesh.Ring];
        double bodyFold;
        Axes torso;
        V neckJoint;

        // The same joint is inside both the upper trunk and the skull. Rotate
        // about the nape instead of the centre of the face. As the shoulders
        // fold forward the contact rolls from under the chin toward the occiput.
        void AttachHead(DoroPose v)
        {
            V spine=body.Inverse(chest-hips);
            double bow=Math.Atan2(spine.z,spine.y);
            double bend=Math.Atan2(-spine.x,Math.Sqrt(spine.y*spine.y+spine.z*spine.z));
            torso=body.Turn(0,bow,bend);
            double tuck=v.tuck;
            double tilt=Ease.Mix(p.look.z*.73,-.145-.038*v.brush,v.scratch);
            double nod=p.look.y*.52+v.nod+(coat==Phoebe?.085:0)*v.nap;
            double heading=(.74-.42*v.nap-.28*v.scratch)*p.look.x;
            // Keep the eyes near the horizon even as the back becomes horizontal.
            Axes level=body.Turn(0,.21*bow*(1-tuck),bend);
            face=level.Turn(Ease.Bound(heading,-.77,.77),Ease.Bound(nod,-.32,.34),
                Ease.Bound(tilt,-.245,.245));
            double height=coat==Nuonuo?Math.Min(3.35,spine.Length*.20):
                coat==Phoebe?Math.Min(1.9,spine.Length*.125):8.5;
            neckJoint=chest+torso.up*height;
            double lift=Ease.Mix(coat==Nuonuo?19.95:coat==Phoebe?20.4:15.6,8.4,tuck);
            double forward=Ease.Mix(0,coat==Phoebe?9.4:8.2,tuck);
            head=neckJoint+face.Project(0,lift,forward);
        }

        // Hand targets follow the animated head. A separate elbow target keeps
        // the upper arm outside the cheek, including at intermediate blend weights.
        void FitGestureArm(DoroPose pose,int i,double side)
        {
            double wash=i==0?pose.washL:pose.washR;
            double scratch=i==0?pose.scratch:0;
            double bat=i==0?pose.batL:pose.batR;
            double reach=pose.reach;
            double total=wash+scratch+bat+reach+pose.nap;
            if(total<.00001)return;
            bool phoebe=coat==Phoebe || coat==Nuonuo;
            V target=new V(), elbow=new V();
            if(pose.nap>0)
            {
                V paw=head+face.Project(side*(phoebe?15.9:11.6),-17,phoebe?13:17.8);
                paw.y=-p.offset.y-3.9;
                target+=paw*pose.nap;
                elbow+=(chest+body.Project(side*15.2,-6.5,6.3))*pose.nap;
            }
            if(wash>0)
            {
                double sweep=Ease.Ramp(p.Foot(i).y,35,59);
                double y=(phoebe?-17.2:-13.1)+4.7*sweep;
                double z=(phoebe?15.7:18.6)+3.8*sweep;
                target+=(head+face.Project(side*(13.1-4.8*sweep),y,z))*wash;
                elbow+=(chest+torso.Project(side*16,-7.1,12.6))*wash;
            }
            if(scratch>0)
            {
                double tap=pose.brush;
                target+=(head+face.Project((phoebe?24.7:23.6)-1.6*tap,
                    (phoebe?-9.5:-7.3)+2.5*tap,8.4+1.3*tap))*scratch;
                elbow+=(chest+torso.Project(23.9,-3.7,8.6))*scratch;
            }
            if(bat>0)
            {
                double high=Ease.Ramp(p.Foot(i).y,25.5,49);
                target+=(chest+torso.Project(side*(14+9*high),3+14*high,21.4-3*high))*bat;
                elbow+=(chest+torso.Project(side*(17+5*high),-5+9*high,9.5))*bat;
            }
            if(reach>0)
            {
                target+=(head+face.Project(side*(phoebe?30.5:29.5),-5.4,10.6))*reach;
                elbow+=(chest+torso.Project(side*22.5,2.6,7.1))*reach;
            }
            double weight=Ease.Limit(total)*(1-pose.carry);
            paws[i]=V.Mix(paws[i],target/total,weight);
            knees[i]=V.Mix(knees[i],elbow/total,weight);
        }

        void SolveDoro()
        {
            DoroPose v=p.biped.active?p.biped:DoroPose.Rest();
            if (coat == Phoebe) FitPhoebe(ref v);
            if (coat == Nuonuo) FitNuonuo(ref v);
            bodyFold=v.crouch;
            double curl=Ease.Ramp(Math.Abs(p.pitch),.3,.9);
            double pivot=Ease.Mix(17,23,curl);
            body=Upright.Turn(p.yaw,p.pitch+v.lean,p.roll+v.roll);
            center=Upright.Transform(p.offset+V.Y*(pivot+v.bob));
            center+=body.up*(-pivot);
            hips=center+body.Transform(v.pelvis);
            chest=center+body.Transform(v.shoulders);
            chest+=body.up*((Ease.Bound(p.scale,.9,1.1)-1)*5);
            AttachHead(v);
            // Feet keep their floor contacts while the torso bows to pat or grab.
            Axes stance=Upright.Turn(p.yaw,p.pitch,p.roll+v.roll);
            for (int i=0;i<4;i++)
            {
                double side=(i%2==0?1:-1);
                bool arm=i<2;
                V part=i==0?v.l:i==1?v.r:i==2?v.leftFoot:v.rightFoot;
                V root=arm?chest:hips;
                double breadth = coat == Nuonuo ? (arm ? (i==0?7.85:10.38) : 7.35) : coat == Phoebe ? (arm ? 8.2 : 5.1) : (arm ? 13.6 : 9.4);
                mounts[i]=root+(arm?torso:body).Project(breadth*side,arm?-.7:-2.9,0);
                paws[i]=Upright.Transform(p.offset)+stance.Transform(part-V.Y*pivot)+V.Y*(-pivot);
                if (arm)
                {
                    paws[i]+=new V(0,-v.bob,0);
                    V d=paws[i]-mounts[i];
                    if(d.Length>36 && p.slapL+p.slapR<.01)
                        paws[i]=V.Mix(paws[i],mounts[i]+d.Unit(V.X)*36,.26);
                }
                knees[i]=V.Mix(mounts[i],paws[i],.53)+body.Project(side*(arm?.68:.05),0,arm?-.68:.6);
                if(arm) FitGestureArm(v,i,side);
            }
            double floor=coat==Nuonuo ? Math.Max(hips.y+7.1,head.y+21.6) : coat==Phoebe ? PhoebeFloor() : Math.Max(hips.y+12.3,head.y+22.5);
            for(int i=0;i<4;i++)floor=Math.Max(floor,paws[i].y+3.6);
            double correction=Math.Max(0,floor+p.offset.y);
            V raise=V.Y*(-correction);
            hips+=raise;chest+=raise;neckJoint+=raise;head+=raise;
            for(int i=0;i<4;i++) { paws[i]+=raise;knees[i]+=raise;mounts[i]+=raise; }
            headSize=1;
        }

        void BuildDoro()
        {
            // A continuous pear-shaped trunk. Hands have their own depth so they
            // can pass the cheeks and the fruit without inheriting a cat's forelegs.
            double wide=1/Math.Sqrt(Ease.Bound(p.scale,.89,1.15));
            Oval(hips+body.up*3.6,body,17.75*wide,10.6,12.95,Trunk);
            Oval(V.Mix(hips,chest,.44),body,17.35*wide,14.5,12.55,Trunk);
            Oval(hips,body,17.1*wide,6.3,11.85,Trunk);
            Oval(V.Mix(hips,chest,.86),body,15.45*wide,11.9,11.0,Trunk);
            Oval(chest+torso.up*2,torso,13.6,9.3,9.8,Trunk);
            for(int i=0;i<4;i++)
            {
                bool arm=i<2;
                double a=arm?4.7:7.65,b=arm?3.48:3.29;
                V ctrl=knees[i]*2-(mounts[i]+paws[i])*.5;
                int count=Math.Max(9,(int)(paws[i]-mounts[i]).Length);
                for(int j=0;j<=count;j++)
                {
                    double t=j/(double)count;
                    double r=Ease.Mix(a,b,arm?t:Math.Pow(t,1.92));
                    Ball(V.Quad(mounts[i],ctrl,paws[i],t),(float)r,arm?Leg+i:Tip+i);
                }
            }
            yarnRadius=0;
            if(p.stretch>.06)
            {
                yarnRadius=10.2*Ease.Ramp(p.stretch,.06,.42);
                invYarnR=1/Math.Max(1,yarnRadius);
                yarnPos=Upright.Transform(p.offset)+Upright.Turn(p.yaw,0,0).Project(0,yarnRadius,28);
                BuildMandarin();
            }
            foreach(DoroMesh.Solid part in DoroMesh.Parts) ProjectDoro(part);
        }

        // The fruit occupies the old toy's contact point in the upright rig.
        const byte FruitStem = 12, FruitLeaf = 13;
        internal double FruitRoll;
        Axes fruitAxes, peelAxes;
        V leafMid, leafCross;

        void BuildMandarin()
        {
            double r = yarnRadius * 1.10;
            double rock = .048*(p.biped.l.y-p.biped.r.y);
            // The peel rotates with travel. Keep the flexible stem above
            // the floor, bobbing with the push, so the leaf stays readable.
            peelAxes = Upright.Turn(p.yaw, FruitRoll+rock, 0);
            fruitAxes = Upright.Turn(p.yaw, .44*Math.Sin(FruitRoll)+rock, .16*Math.Sin(FruitRoll));
            Oval(yarnPos, fruitAxes, r, r*.91, r, Yarn);
            if(yarnRadius < 2.8) return;
            V up = fruitAxes.up;
            V dir = (fruitAxes.nose*.72-fruitAxes.side*.69+up*.39).Unit(fruitAxes.nose);
            V side = up.Cross(dir).Unit(fruitAxes.side);
            leafCross = (side*.77+dir.Cross(side)*.64).Unit(side);
            Axes blade = new Axes(dir,dir.Cross(leafCross).Unit(up),leafCross);
            V root = yarnPos + up*(r*1.02);
            root += Upright.up*Math.Max(0,1.6-root.Dot(Upright.up));
            Oval(root, fruitAxes,r*.085,r*.205,r*.085,FruitStem);
            leafMid = root+dir*(r*.4);
            for(int k=0;k<=10;k++)
            {
                double t=k/10.0, bulge=Math.Sin(t*Math.PI);
                V spot=root+dir*(t*r*.95)+up*(r*.11*bulge);
                spot+=Upright.up*Math.Max(0,1.4-spot.Dot(Upright.up));
                Oval(spot,blade,r*.14,r*.10,r*(.055+.248*bulge),FruitLeaf);
            }
        }

        int FruitColor(V point, int id, double shade)
        {
            if(id==FruitStem)return Blend(0x623715,0xbb853f,.48+shade);
            if(id==FruitLeaf)
            {
                double vein=Math.Abs((point-leafMid).Dot(leafCross));
                int green=Blend(0x407628,0xb5de52,.62+shade);
                return Blend(green,0xe1ef84,.64*Ease.Ramp(vein,.58,.08));
            }
            V n=(point-yarnPos)*invYarnR;
            V local=fruitAxes.Inverse(n);
            int peel=Blend(0xe75515,0xffbf38,.54+.97*shade+.08*local.y);
            V skin=peelAxes.Inverse(n);
            double pores=Math.Cos(skin.x*15+skin.z*6)*Math.Cos(skin.y*17-6*skin.x);
            peel=Blend(peel,0xc94b0c,.085*Ease.Ramp(pores,.68,1));
            peel=Blend(peel,0xb44a15,.28*Ease.Ramp(Math.Abs(local.y),.86,1));
            double gloss=Ease.Limit(1-(n.x+.42)*(n.x+.42)*16-(n.y+.54)*(n.y+.54)*33);
            return Blend(peel,0xffefb6,.86*gloss);
        }

        void ProjectDoro(DoroMesh.Solid blob)
        {
            Projected[] a=meshA,b=meshB;
            // Hair tips follow nods, ear impulses and footfall. The bow is weighted
            // below its knot, keeping the knot and rose rigidly fixed to the skull.
            double flick=p.tiltTip*1.45 + (p.earL-p.earR)*1.2 + p.look.z*2;
            for(int row=0;row<blob.rows;row++)
            {
                for (int i=0;i<DoroMesh.Ring;i++)
                {
                    V v=blob.points[row*DoroMesh.Ring+i];
                    if(blob.bone>0 && blob.bone<4)
                    {
                        double t=Ease.Ramp(v.y,9,-21);
                        v.x+=flick*t*(blob.bone==1?.3:1);
                        v.z+=t*(p.spreadL-p.spreadR);
                    }
                    if(blob.bone>=5)
                    {
                        double t=Ease.Ramp(v.y,6,-10);
                        v.x+=flick*t*.9;
                        v.z+=t*(p.earL*1.8+p.tiltTip);
                    }
                    V q=head+face.Transform(v);
                    SetPoint(ref b[i],q);
                }
                if (row!=0) Stitch(a,b,blob.part);
                Projected[] tmp=a;a=b;b=tmp;
            }
        }

        void Triangle(Projected a,Projected b,Projected c,byte id)
        {
            float ax=b.x-a.x,ay=b.y-a.y,bx=c.x-a.x,by=c.y-a.y;
            float area=ax*by-ay*bx;
            if(Math.Abs(area)<.00001f) return;
            // Match the guard band used by Surface.Span.
            int x0=Math.Max(radius+1,(int)Math.Ceiling(Math.Min(a.x,Math.Min(b.x,c.x))));
            int x1=Math.Min(w-radius-2,(int)Math.Floor(Math.Max(a.x,Math.Max(b.x,c.x))));
            int y0=Math.Max(radius+1,(int)Math.Ceiling(Math.Min(a.y,Math.Min(b.y,c.y))));
            int y1=Math.Min(h-radius-2,(int)Math.Floor(Math.Max(a.y,Math.Max(b.y,c.y))));
            if (x0>x1||y0>y1)return;
            xMin=Math.Min(xMin,x0);xMax=Math.Max(xMax,x1);
            yMin=Math.Min(yMin,y0);yMax=Math.Max(yMax,y1);
            float du=by/area,dv=-ay/area;
            for(int y=y0;y<=y1;y++)
            {
                float s=((x0-a.x)*by-(y-a.y)*bx)/area;
                float t=((y-a.y)*ax-(x0-a.x)*ay)/area;
                for(int x=x0,at=y*w+x0;x<=x1;x++,at++,s+=du,t+=dv)
                {
                    if(s<-.0001f||t<-.0001f||s+t>1.0001f) continue;
                    float z=a.z+s*(b.z-a.z)+t*(c.z-a.z);
                    if(parts[at]!=0 && depth[at]>=z)continue;
                    depth[at]=z;parts[at]=id;
                    if(coat==Songbao && a.bind.x>0)
                    {
                        int u=(int)(a.bind.x+s*(b.bind.x-a.bind.x)+t*(c.bind.x-a.bind.x));
                        int v=(int)(a.bind.y+s*(b.bind.y-a.bind.y)+t*(c.bind.y-a.bind.y));
                        if((uint)u<(uint)songStride && (uint)v<(uint)songStride)
                        {
                            songColor[at]=songTexels[v*songStride+u];
                            parts[at]=(byte)(id+128);
                        }
                    }
                    else if(coat==Nuonuo)
                    {
                        nuoLight[at]=a.light+s*(b.light-a.light)+t*(c.light-a.light);
                        if(id!=NuonuoMesh.Control)
                        {
                            V uv=a.bind+(b.bind-a.bind)*s+(c.bind-a.bind)*t;
                            nuoUV[at]=NuonuoArt.Texel(uv,id);
                        }
                    }
                }
            }
        }

        bool EdgeDoro(int i,int other)
        {
            int a=parts[i],b=parts[other];
            if (a==b||b==0)return false;
            if(a==Yarn||b==Yarn||a==FruitLeaf||b==FruitLeaf||a==FruitStem||b==FruitStem)return true;
            if(a>=DoroMesh.Skin||b>=DoroMesh.Skin)
            {
                if (a<=DoroMesh.Skin||b<=DoroMesh.Skin)return true;
                if(a==DoroMesh.Brooch||b==DoroMesh.Brooch)return true;
                if (a>=DoroMesh.Flower && a<=DoroMesh.Knot || b>=DoroMesh.Flower && b<=DoroMesh.Knot)
                    return a!=b;
                if (a==DoroMesh.Flick||b==DoroMesh.Flick)return false;
                if(a==DoroMesh.Cap||b==DoroMesh.Cap)
                    return depth[i]-depth[other] > 5.6;
                return depth[i]-depth[other]>3;
            }
            if(a==Trunk || b==Trunk)
            {
                int limb=Math.Max(a,b);
                if (limb==Leg || limb==Leg+1)
                {
                    V root=mounts[limb-Leg];
                    double dx=(i%w+.5)/samples-X0-root.x,dy=(i/w+.5)/samples-Y0-root.y;
                    double bend=limb==Leg?p.biped.washL+p.biped.scratch+p.biped.batL:p.biped.washR+p.biped.batR;
                    if(bend+p.biped.reach>.05)
                    {
                        // On a flexed arm the elbow may project behind the line
                        // from shoulder to palm. Round the seam at the shoulder.
                        return dx*dx+dy*dy>24;
                    }
                    V axis=paws[limb-Leg]-root;
                    double t=(dx*axis.x+dy*axis.y)/Math.Max(.1,axis.x*axis.x+axis.y*axis.y);
                    return t>.16;
                }
                int otherLimb=a==Trunk?b:a;
                if(otherLimb>=Tip && bodyFold<.22) return false;
                return Math.Abs(depth[other]-depth[i])>1.7;
            }
            return Math.Abs(depth[other]-depth[i])>1;
        }

        static int Sample(double x,double y)
        {
            return DoroMesh.Colors[(int)Ease.Bound(y+.5,0,611)*1344+(int)Ease.Bound(x+.5,0,1343)];
        }

        // A single head-local mapping for the entire turn. The dark ink in
        // the profile drawing is a crease mask, not the bun's base colour.
        static int BunPigment(double u,double v,double side)
        {
            double x=(u-370)/55, y=(v-112)/52, z=(side-754)/54;
            double across=.54*x+.842*z, facing=.842*x-.54*z;
            int pink=Blend(0xffbed1,0xf087ad,.43+.33*y-.08*x);
            double crease=Ease.Ramp(Math.Abs(x+.11-.48*y*y),.073,.017);
            crease+=Ease.Ramp(Math.Abs(x+.56+.38*y),.069,.017);
            double front=Ease.Ramp(facing,-.21,.27);
            if(front>0)
            {
                int petal=Sample(755+across*46,115+y*45);
                double fold=Ease.Ramp((petal>>16)&255,123,68);
                crease=Ease.Mix(crease,fold,front);
            }
            return Blend(pink,0x85445f,crease);
        }

        int DoroPigment(int i,double x,double y,double z,int id,double shade)
        {
            int d=Math.Max(1,(int)Math.Round(.46*samples));
            if (EdgeDoro(i,i-d)||EdgeDoro(i,i+d)||EdgeDoro(i,i-w*d)||EdgeDoro(i,i+w*d))return RGB(0x401f2f);
            if (id==Yarn || id==FruitStem || id==FruitLeaf) return FruitColor(new V(x,y,z),id,shade);
            if(id<DoroMesh.Skin)
                return Blend(0xfbfafd,0xe4daeb,Ease.Limit(-shade*.23+(id==Trunk?0:.025)));
            V local=face.Inverse(new V(x,y,z)-head)/DoroMesh.Unit;
            double u=255+local.x,v=195-local.y;
            double side=704-local.z;
            if(id==DoroMesh.Skin)return DoroFace(u,v,local.z);
            if(id==DoroMesh.Flower)return BunPigment(u,v,side);
            if(id==DoroMesh.Brooch)return side>754?RGB(0xfffcff):RGB(0x997aa6);
            if(id==DoroMesh.Loop||id==DoroMesh.Streamer)
                return Blend(0xfffcff,0xe5dce9, .15-.45*shade);
            if(id==DoroMesh.Violet||id==DoroMesh.Knot)return Blend(0x634869,0xa481a7,.4+shade);
            int pink=Blend(0xf9b6cb,0xf19fb8,(v-62)/250.0);
            if (local.z>31 && v<168 && u>133 && u<354)
            {
                double k=Ease.Ramp(local.z,32,89)*Ease.Ramp(v,168,139)
                    *Ease.Ramp(u,133,152)*Ease.Ramp(u,354,331);
                int source=Sample(u,v);
                int red=source>>16&255,green=source>>8&255,blue=source&255;
                if (red>green+13 || (red<129 && blue<135) || (blue>green+4 && red>239))
                    pink=Blend(pink,source,k);
            }
            if(local.z<-25 && id==DoroMesh.Cap)
            {
                double tx=1127-local.x;
                if(tx>1064 && tx<1254 && v>77 && v<235)
                {
                    double k=Ease.Ramp(tx,1064,1080)*Ease.Ramp(tx,1254,1233)
                        *Ease.Ramp(v,77,98)*Ease.Ramp(v,235,199);
                    pink=Blend(pink,Sample(tx,v),k);
                }
            }
            if(id==DoroMesh.Left||id==DoroMesh.Right)
                pink=Blend(pink,0xe883a2,.14+Ease.Ramp(v,140,300)*.11);
            return Blend(pink,0xb24068,Math.Max(0,-shade)*.12);
        }

        int DoroFace(double u,double v,double z)
        {
            int white=RGB(0xfffcfe);
            if(z<22)return white;
            double turn=face.side.z;
            double eyeShift=turn*(8+20*turn*turn);
            double sideWeight=Ease.Ramp(Math.Abs(turn),.77,.985);
            double ex=u-eyeShift<255?200:310;
            double dx=u-eyeShift-ex+p.gazeX*4.1, dy=v-226-p.gazeY*3;
            double slim=1-.53*Math.Pow(Math.Abs(turn),3);
            dx/=slim;
            if ((ex-255)*turn>0) dx=Ease.Mix(dx,(704-z-621)*2.84*Math.Sign(turn),sideWeight);
            if(Math.Abs(dx)<36 && Math.Abs(dy)<35)
            {
                if(p.dizzy>.28)
                {
                    double r=Math.Sqrt(dx*dx+dy*dy);
                    if(r<28)return Math.Cos(Math.Atan2(dy,dx)+r*.46+beat*8)>.35 ? RGB(0x4b2746) : RGB(0xdcbce3);
                }
                else if (p.open<.28 || p.happy>.54)
                {
                    double arc=(p.happy>.54?1:-1)*(.017*dx*dx-6);
                    if(Math.Abs(dx)<25 && Math.Abs(dy-arc)<3.2)return RGB(0x422031);
                }
                else
                {
                    double w=1+.08*p.pupil;
                    double xx=dx/w, yy=dy/Math.Max(.22,p.open);
                    double r=xx*xx/865+yy*yy/965;
                    if(yy>-32 && yy<33 && (r<1.05 || yy<-18 && yy>-30 && Math.Abs(xx)<30))
                    {
                        int value=Sample(ex+xx,226+yy);
                        if((value>>16&255)-(value>>8&255)>46 && (value>>16&255)>182) return white;
                        return value;
                    }
                }
            }
            double cheek=u-eyeShift<255?177:316;
            double blush=(u-cheek-eyeShift*.88)/(.9+.1*slim);
            if((cheek-255)*turn>0)blush=Ease.Mix(blush,704-z-645,sideWeight);
            double blushY=v-268;
            if(blush*blush+blushY*blushY<410)return RGB(0xfad0c8);
            double lipU=Ease.Mix(u-36*turn,251+(704-z-592)*1.39*Math.Sign(turn),sideWeight);
            double lipV=v-7*turn*turn;
            if(lipU>226&&lipU<277&&lipV>249&&lipV<285)
            {
                if(p.words==null ? (p.mouth>.32 || p.call>.2) : p.mouth>.13)
                {
                    double opening=p.words==null?1:.27+.73*Ease.Limit(p.mouth);
                    double q=(lipU-251)*(lipU-251)/155+(lipV-270)*(lipV-270)/(149*opening*opening);
                    if(q<1)return q>.58?RGB(0x3e1b2b):RGB(0xf08398);
                }
                int sample=Sample(lipU,lipV);
                if((sample>>8&255)<190)return sample;
            }
            return white;
        }
    }
}
