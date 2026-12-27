using System;
using P = CatCursorWin.Paw.PhoebeMesh;

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        // Keep the strike, carry and footfall targets from the shared controller.
        // Only the neutral proportions change. The hands hang below the coat hem.
        static void FitPhoebe(ref DoroPose v)
        {
            v.shoulders.y-=2.4*(1-v.tuck);
            v.leftFoot.x*=.445+.43*Ease.Ramp(v.leftFoot.z,6,13);
            v.rightFoot.x*=.445+.43*Ease.Ramp(v.rightFoot.z,6,13);
            for(int i=0;i<2;i++)
            {
                V hand=i==0?v.l:v.r;
                double rest=Ease.Window(hand.y,12,26,32,49)*Ease.Ramp(hand.z,23,12);
                double lap=Ease.Window(hand.y,9,14,15,20)*Ease.Window(hand.z,9,13,15,20);
                hand.x+=(i==0?1:-1)*2.5*lap;
                hand.y-=5.5*lap;
                hand.x-=(i==0?1:-1)*6.5*rest;
                hand.y-=13.5*rest;
                hand.x+=(i==0?1:-1)*1.8*v.carry;
                hand.z-=4.1*v.carry;
                if(i==0)v.l=hand; else v.r=hand;
            }
        }

        double PhoebeFloor()
        {
            // Include the tilted brim in a tumble, without lifting the shoes
            // during an ordinary stride. The flexible ends of the hair bend instead.
            double hat=head.y+face.up.y*11.4-face.nose.y*3.6+
                Math.Sqrt(Math.Pow(face.side.y*32.5,2)+Math.Pow((face.nose.y+.375*face.up.y)*27,2));
            return Math.Max(hips.y+6.4,Math.Max(hat,head.y+23.4));
        }

        void BuildPhoebe()
        {
            foreach(var mesh in P.Parts) ProjectPhoebe(mesh);
            HairClip();
            for(int i=0;i<4;i++) Garment(i);
            V star=chest+torso.Project(1, -1.2,11.4);
            Oval(star,torso,1.74,2.42,1.14,P.Star);
            for(int i=0;i<2;i++)
            {
                V buckle=ChestPoint(i==0?652:688,i==0?388:405,i==0?112:137);
                Oval(buckle,torso,i==0?1.08:1.46,i==0?1.24:1.65,.92,P.Clasp);
            }
            yarnRadius=0;
            if(p.stretch>.06)
            {
                yarnRadius=11.45*Ease.Ramp(p.stretch,.06,.42);
                invYarnR=1/Math.Max(1,yarnRadius);
                yarnPos=Upright.Transform(p.offset)+Upright.Turn(p.yaw,0,0).Project(0,yarnRadius,28);
                peelAxes=Upright.Turn(p.yaw,FruitRoll,0);
                Ball(yarnPos,(float)yarnRadius,Yarn);
            }
        }

        V ChestPoint(double x,double y,double profile)
        {
            double t=(y-326)/98;
            return V.Mix(chest,hips,t)+torso.Project((x-626)*P.Unit,0,(186-profile)*P.Unit);
        }

        void ProjectPhoebe(DoroMesh.Solid part)
        {
            Projected[] a=meshA,b=meshB;
            double flutter=1.9*p.tiltTip+1.1*(p.earL-p.earR)+.65*Math.Sin(beat*3.6);
            for(int k=0;k<part.rows;k++)
            {
                for(int j=0;j<DoroMesh.Ring;j++)
                {
                    V q=part.points[k*DoroMesh.Ring+j], point;
                    if(part.bone==P.Torso)
                    {
                        double t=(184-326-q.y/P.Unit)/98;
                        if(part.part==P.Scarf || part.part==P.Ribbon)
                        {
                            q.x+=Ease.Ramp(t,.15,.89)*flutter*.43;
                            q.z-=p.biped.nap*3.6;
                        }
                        point=V.Mix(chest,hips,t)+torso.Project(q.x,0,q.z);
                    }
                    else
                    {
                        point=head+face.Transform(q);
                        if(part.bone==P.Flow && q.y<2)
                        {
                            double nap=p.biped.nap;
                            double t=Ease.Ramp(q.y,-8+10*nap,-40+24*nap);
                            V drape=hips+body.Project(q.x+flutter,q.y+37.7,q.z-1.4);
                            // When lying down the hair follows the back first,
                            // then falls past the hem instead of entering the coat.
                            if(nap>0)
                            {
                                double tip=Ease.Ramp(q.y,-28,-41);
                                V resting=hips+torso.Project(q.x*(1-.14*tip)+flutter*.35,q.y+32.5,q.z*.30-8.7);
                                resting-=body.Project(0,14*tip,4*tip);
                                drape=V.Mix(drape,resting,nap);
                            }
                            point=V.Mix(point,drape,(.93+.07*nap)*t);
                            // The underside of the brim slopes down toward the
                            // back. Keep the hair under it even when settling.
                            double z=(point-head).Dot(face.nose);
                            double brim=8.35+.375*(z+23*P.Unit)-2.1*Ease.Ramp(z,0,-28.9);
                            point-=face.up*Math.Max(0,(point-head).Dot(face.up)-Math.Max(q.y,brim));
                            double fold=Math.Max(0,point.y+p.offset.y+1.5)*t;
                            point-=body.nose*(fold*.55);
                            point.y-=fold;
                        }
                    }
                    SetPoint(ref b[j],point);
                }
                if(k>0) Stitch(a,b,part.part);
                var swap=a;a=b;b=swap;
            }
        }

        void SetPoint(ref Projected vertex,V point)
        {
            vertex.x=(float)((point.x+X0)*samples-.5);
            vertex.y=(float)((point.y+Y0)*samples-.5);
            vertex.z=(float)point.z;
        }

        void Stitch(Projected[] a,Projected[] b,byte id)
        {
            for(int j=0,k=DoroMesh.Ring-1;j<DoroMesh.Ring;k=j++)
            {
                Triangle(a[k],a[j],b[k],id);
                Triangle(b[k],a[j],b[j],id);
            }
        }

        void HairClip()
        {
            V pin=head+face.Project(14.57,5.88,15.34);
            V tangent=face.Project(.788,0,-.616);
            V normal=face.Project(.616,0,.788);
            Axes frame=new Axes(tangent,face.up,normal);
            for(int i=0;i<2;i++)
            {
                V dir=i==0?face.up*.89-tangent*.456:tangent*.89+face.up*.456;
                V mid=pin+normal*(.53+i*.9);
                for(int k=-5;k<=5;k++)
                {
                    V pt=mid+dir*(k*(i==0?.565:.381));
                    Oval(pt,frame,1.4,1.4,.66,P.Clip);
                    if(Math.Abs(k)<5)Oval(pt+normal*.55,frame,.80,.80,.32,P.Enamel);
                }
            }
        }

        // Cuff and upper trim travel on the curved sleeve, never on the
        // straight line from shoulder to palm.
        static readonly double[] sleeveStops={0,.04,.14,.24,.30,.39,.48,.57,.65,.70,.75,.83,.86,.88};
        static readonly double[] sleeveWidths={1.4,3.28,4.23,4.16,4.10,4.05,4,3.98,3.95,3.92,3.89,3.72,3.54,0};
        static readonly double[] legStops={0,.14,.31,.50,.65,.83,1,1.16,1.18};
        static readonly double[] legWidths={1,4.43,4.34,4.28,4.18,4.03,3.68,3.36,0};
        readonly V[] limbUV=new V[4];
        static readonly V[] unitCircle=MakeCircle();

        static V[] MakeCircle()
        {
            V[] points=new V[DoroMesh.Ring];
            for(int j=0;j<points.Length;j++)
            {
                double u=Ease.Tau*j/points.Length;
                points[j]=new V(Math.Cos(u),0,Math.Sin(u));
            }
            return points;
        }

        void Garment(int i)
        {
            bool arm=i<2;
            V start=mounts[i],end=paws[i],d=end-start;
            V along=d.Unit(body.up*-1);
            V side=body.side.Reject(along).Unit(body.nose.Reject(along).Unit(V.X));
            V forward=along.Cross(side).Unit(body.nose);
            limbUV[i]=d/Math.Max(.01,d.Squared);
            var a=meshA; var b=meshB;
            double[] stops=arm?sleeveStops:legStops, widths=arm?sleeveWidths:legWidths;
            V ctrl=knees[i]*2-(start+end)*.5;
            if(arm)
            {
                // One axis stays normal to the elbow plane. The other follows
                // the derivative of the quadratic, including at a bent wrist.
                side=along.Cross(ctrl-start).Unit(side);
                Ball(start,2.9f,P.Sleeve+i);
            }
            for(int k=0;k<stops.Length;k++)
            {
                double u=stops[k];
                if(arm && u>.73)
                {
                    // Keep the cuff tucked into the glove even on a fully raised arm.
                    double cuff=1-Math.Min(.14,1.18/Math.Max(1,(end-knees[i]).Length*2));
                    u=Ease.Mix(.73,cuff,(u-.73)/.15);
                }
                if(arm)
                {
                    V tangent=V.Mix(ctrl-start,end-ctrl,u).Unit(along);
                    forward=tangent.Cross(side).Unit(forward);
                }
                V point=V.Quad(start,ctrl,end,u);
                for(int j=0;j<DoroMesh.Ring;j++)
                    SetPoint(ref b[j],point+(side*unitCircle[j].x+forward*unitCircle[j].z)*widths[k]);
                bool trim=arm && (stops[k]==.30 || stops[k]==.75 || stops[k]>=.86);
                if(k>0)Stitch(a,b,(byte)(trim?P.Trim:(arm?P.Sleeve:P.Sock)+i%2));
                var swap=a;a=b;b=swap;
            }
            if(arm)
            {
                Oval(end,body,2.87,2.89,3.05,P.Glove+i);
                Ball(end-body.side*(i==0?1.97:-1.97)+body.nose*.95,1.37f,P.Glove+i);
            }
            else
            {
                // The flat heel stays down when the toes of the seated pose point up.
                double toe=Ease.Ramp((end-hips).Dot(body.nose),7,17);
                Axes foot=body.Turn(0,-toe*.81,0);
                Oval(end+foot.Project(0,-1.92,1.49),foot,3.57,1.63,5.27,P.Boot+i%2);
                Oval(end+foot.Project(0,-.82,3.14),foot,2.72,1.19,3.35,P.Boot+i%2);
            }
        }
    }
}
