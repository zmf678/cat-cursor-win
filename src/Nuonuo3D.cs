using System;
using N = CatCursorWin.Paw.NuonuoMesh;

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        // The same local coordinates are used when exporting a neutral mesh.
        // Only these transforms know about the current gait and camera.
        int[] nuoUV;
        float[] nuoLight;
        readonly V[] nuoAxis=new V[4];
        Axes nuoRemote;
        double nuoSleeveArt;

        static void FitNuonuo(ref DoroPose v)
        {
            v.leftFoot.x*=.65+.16*Ease.Ramp(v.leftFoot.z,7,14);
            v.rightFoot.x*=.65+.16*Ease.Ramp(v.rightFoot.z,7,14);
            double sit=Ease.Ramp((v.leftFoot.z+v.rightFoot.z)*.5,7,13);
            v.leftFoot.y-=1.5*sit;
            v.rightFoot.y-=1.5*sit;
            for(int i=0;i<2;i++)
            {
                double sign=i==0?1:-1;
                V hand=i==0?v.l:v.r;
                double rest=Ease.Window(hand.y,12,25,32,49)*Ease.Ramp(hand.z,22,12);
                hand.y-=12.55*rest;
                hand.x-=sign*8.95*rest;
                hand.x-=1.6*rest;
                double lap=Ease.Window(hand.y,9,14,16,20)*Ease.Window(hand.z,8,13,15,21);
                hand.y-=4*lap;
                hand.x+=sign*2.6*lap;
                if(v.carry>0)
                {
                    V grip=new V(sign*5.25,19.2+1.2*sign,28.7);
                    hand=V.Mix(hand,grip,v.carry);
                }
                if(i==0)v.l=hand;else v.r=hand;
            }
        }

        void NuoFrames()
        {
            for(int i=0;i<4;i++)
            {
                V d=paws[i]-mounts[i];
                V down=d.Unit(body.up*-1);
                V side=body.side.Reject(down).Unit(body.nose.Reject(down).Unit(V.X));
                V front=side.Cross(down).Unit(body.nose);
                // Projected coordinates are left-handed.
                pawAxes[i]=new Axes(side,down,front);
                nuoAxis[i]=d/Math.Max(.01,d.Squared);
            }
            V left=body.Inverse(paws[0]-chest);
            V right=body.Inverse(paws[1]-chest);
            double distance=(left-new V(10.25,-20.35,1)).Squared+
                (right-new V(-13.45,-20.35,1)).Squared;
            nuoSleeveArt=Ease.Ramp(distance,60,2);
            yarnRadius=0;
            if(p.stretch>.06)
            {
                yarnRadius=Ease.Ramp(p.stretch,.06,.42);
                yarnPos=Grip+body.nose*.45;
                nuoRemote=Upright.Turn(p.yaw,-.12,.105);
            }
        }

        internal V NuoPoint(DoroMesh.Solid part,V q)
        {
            int bone=part.bone;
            if(bone<=N.Hair)
            {
                V point=head+face.Transform(q);
                if(bone==N.Hair && q.y<0)
                {
                    double t=Ease.Ramp(q.y,0,-45);
                    double side=part.part==N.CurlA?-1:1;
                    double ripple=.68*Math.Sin(beat*3.6)*side+p.tiltTip*1.4+p.sway*1.8;
                    V ends=hips+body.Project(q.x+ripple,q.y+41.1,q.z-1.45);
                    if(p.biped.nap>0)
                    {
                        double drop=Ease.Ramp(q.y,-26,-46);
                        V laid=hips+torso.Project(.91*q.x,q.y+35,q.z*.42-9);
                        laid-=body.Project(0,13*drop,4*drop);
                        ends=V.Mix(ends,laid,p.biped.nap);
                        t=Ease.Mix(t,Ease.Ramp(q.y,0,-15),p.biped.nap);
                    }
                    point=V.Mix(point,ends,t*.94);
                    double fold=Math.Max(0,point.y+p.offset.y+1.3)*t;
                    point-=body.nose*(fold*.54);
                    point.y-=fold;
                }
                return point;
            }
            if(bone==N.Torso)
            {
                double t=(35.2-q.y)/17.8;
                if(part.part==N.Bow || part.part==N.Knot)
                    q.z+=Math.Sin(beat*3.6)*.18-3.7*p.biped.nap;
                V point=V.Mix(chest,hips,t)+torso.Project(q.x,0,q.z);
                if(part.part==N.Skirt && t>1)
                {
                    double hem=Ease.Ramp(t,1,1.53);
                    double seated=Ease.Ramp((paws[2]+paws[3]-hips*2).Dot(body.nose),15,30);
                    point+=body.Project(hem*p.sway,hem*3.6*seated,0);
                }
                return point;
            }
            if(bone==N.Remote)return yarnPos+nuoRemote.Transform(q)*yarnRadius;
            if(bone>=N.Foot)
            {
                int leg=2+bone-N.Foot;
                double turn=Ease.Ramp((paws[leg]-hips).Dot(body.nose),7,17);
                return paws[leg]+body.Turn(0,-.84*turn,0).Transform(q);
            }
            int index=bone-N.Arm;
            bool arm=index<2;
            V start=mounts[index],end=paws[index];
            double u=-q.y/(arm?16.8:10.7);
            V ctrl=knees[index]*2-(start+end)*.5;
            V at=V.Quad(start,ctrl,end,Ease.Bound(u,0,1));
            V tangent=V.Mix(ctrl-start,end-ctrl,u).Unit(pawAxes[index].up);
            V axis=pawAxes[index].side.Reject(tangent).Unit(pawAxes[index].side);
            V front=axis.Cross(tangent).Unit(body.nose);
            if(u<0)at+=tangent*(u*(arm?16.8:10.7));
            if(u>1)at+=tangent*((u-1)*(arm?16.8:10.7));
            return at+axis*q.x+front*q.z;
        }

        internal void NuoRest()
        {
            coat=Nuonuo; p=Posture.Stand(); p.biped=DoroPose.Rest();beat=0;
            SolveDoro();
            NuoFrames();
        }

        Axes NuoNormalFrame(int bone)
        {
            if(bone<=N.Hair)return face;
            if(bone==N.Torso)return torso;
            if(bone==N.Remote)return nuoRemote;
            if(bone>=N.Foot)return body.Turn(0,-.84*Ease.Ramp((paws[bone-N.Foot+2]-hips).Dot(body.nose),7,17),0);
            Axes limb=pawAxes[bone-N.Arm];
            return new Axes(limb.side,limb.up*-1,limb.nose);
        }

        // Broad cool skylight, upper-left key and a soft edge reflection.
        static float NuoLighting(V n)
        {
            double key=-.47*n.x-.68*n.y+.56*n.z;
            double h=Math.Max(0,-.32*n.x-.49*n.y+.81*n.z);
            double spec=h*h;spec*=spec;spec*=spec;
            double edge=1-Math.Min(1,Math.Abs(n.z));
            return (float)Ease.Limit(.37+.39*key+.16*spec+.17*edge*edge-.065*n.y);
        }

        void NuoDrawPart(DoroMesh.Solid part)
        {
            Projected[] a=meshA,b=meshB;
            V[] normals=NuonuoArt.Normals[part];
            Axes frame=NuoNormalFrame(part.bone);
            V[] basis=part.bone==N.Remote?null:NuonuoArt.Bind[part];
            for(int k=0;k<part.rows;k++)
            {
                for(int j=0;j<DoroMesh.Ring;j++)
                {
                    int index=k*DoroMesh.Ring+j;
                    SetPoint(ref b[j],NuoPoint(part,part.points[index]));
                    b[j].light=NuoLighting(frame.Transform(normals[index]));
                    if(basis!=null)b[j].bind=basis[index];
                }
                if(k>0)Stitch(a,b,part.part);
                var tmp=a;a=b;b=tmp;
            }
        }

        void BuildNuonuo()
        {
            NuoFrames();
            if(nuoUV==null){nuoUV=new int[w*h];nuoLight=new float[w*h];}
            foreach(var part in N.Parts)NuoDrawPart(part);
            if(yarnRadius>0)NuoDrawPart(N.Toy);
        }
    }
}
