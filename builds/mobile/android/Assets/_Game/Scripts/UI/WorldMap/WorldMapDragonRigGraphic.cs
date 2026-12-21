using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NordicPlatformer.UI
{
    // A small articulated 3D model projected into the existing UI canvas.
    // Triangles retain volume and are depth sorted; no billboard yaw or negative scale is used.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class WorldMapDragonRigGraphic : MaskableGraphic
    {
        public float pixelsPerUnit = 32f;
        public float Heading { get; private set; }
        public float WingAngle { get; private set; }
        public Vector3 TailTip { get; private set; }
        public Vector3 MouthPosition { get; private set; }
        public int TriangleCount => faces.Count;
        public float BreathPhase { get; private set; } = -1;
        public float PoseTime { get; private set; }
        private float bank, glide;
        private Quaternion view;
        private readonly List<Face> faces = new List<Face>(6500);
        private readonly Vector3[] tail = new Vector3[27];
        private readonly float[] tailRadii = new float[27];
        private readonly Vector3[] tubeA = new Vector3[16];
        private readonly Vector3[] tubeB = new Vector3[16];
        private readonly Vector3[] wingGrid = new Vector3[36];
        private readonly Vector3[] wingNormals = new Vector3[36];
        private static readonly Vector3[] WingTips = {
            new Vector3(-.12f,.07f,2.45f),new Vector3(-.91f,.02f,2.00f),
            new Vector3(-1.22f,-.02f,1.35f),new Vector3(-1.02f,.00f,.72f),
            new Vector3(-.71f,.12f,.24f)
        };
        private readonly Vector3[] tailControl = {
            new Vector3(-.66f,0,0),new Vector3(-1.2f,-.08f,0),
            new Vector3(-1.8f,-.42f,0),new Vector3(-2.48f,-.46f,0),
            new Vector3(-2.62f,.02f,0),new Vector3(-2.26f,.22f,0),
            new Vector3(-2.02f,-.04f,0),new Vector3(-2.27f,-.22f,0)
        };
        private static readonly Color Skin = new Color(.22f,.12f,.38f);
        private static readonly Color Armor = new Color(.43f,.28f,.62f);
        private static readonly Color Belly = new Color(.57f,.43f,.73f);
        private static readonly Color Membrane = new Color(.57f,.21f,.82f);
        private static readonly Color Bone = new Color(.12f,.055f,.23f);
        private static readonly Color Horn = new Color(.87f,.79f,.97f);
        private static readonly Color Eye = new Color(.73f,.98f,1f);
        private static readonly Vector3 Light = new Vector3(-.4f,.75f,-.6f).normalized;
        private struct Face
        {
            public Vector3 a,b,c;
            public Color ca,cb,cc;
            public float depth;
        }
        private sealed class FaceDepth : IComparer<Face>
        {
            public static readonly FaceDepth Instance = new FaceDepth();
            public int Compare(Face a,Face b) => b.depth.CompareTo(a.depth);
        }

        protected override void Awake() { base.Awake(); raycastTarget=false; }
        public void SetPose(float time,float heading,float bankAngle,float glideWeight,float breathPhase)
        {
            if(PoseTime==time && Heading==heading && bank==bankAngle && glide==glideWeight && BreathPhase==breathPhase)
                return;
            PoseTime=time; Heading=heading; bank=bankAngle; glide=glideWeight; BreathPhase=breathPhase;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); faces.Clear();
            float beat=PoseTime*Mathf.PI*2*2.15f;
            float stroke=Mathf.Sin(beat);
            WingAngle=Mathf.Lerp(18+48*stroke,12,glide);
            float breath=BreathPhase<0?0:Mathf.Sin(Mathf.Clamp01(BreathPhase)*Mathf.PI);
            // A slight elevated view exposes both chest and back during the heading change.
            view=Quaternion.Euler(15,0,0)*Quaternion.Euler(0,Heading,0)*Quaternion.Euler(bank,0,2*Mathf.Sin(beat-.8f));
            float heave=Mathf.Lerp(Mathf.Sin(beat-.55f)*.055f,0,glide);
            BuildBody(beat,heave,breath);
            BuildWing(-1,beat,heave);
            BuildWing(1,beat,heave);
            BuildTail(beat,heave);
            if(BreathPhase>=0) BuildLightning(breath);
            faces.Sort(FaceDepth.Instance);
            foreach(var face in faces)
            {
                int n=vh.currentVertCount;
                vh.AddVert(Project(face.a),Tint(face.ca),Vector2.zero);
                vh.AddVert(Project(face.b),Tint(face.cb),Vector2.zero);
                vh.AddVert(Project(face.c),Tint(face.cc),Vector2.zero);
                vh.AddTriangle(n,n+1,n+2);
            }
        }
        private Color Tint(Color value) { value.a*=color.a; return value; }
        private static Color Shade(Color tint,Vector3 normal)
        {
            normal.Normalize();
            if(normal.z>0) normal=-normal;
            float light=.68f+.48f*Mathf.Max(0,Vector3.Dot(normal,Light));
            return new Color(tint.r*light,tint.g*light,tint.b*light,tint.a);
        }
        private void SmoothTri(Vector3 a,Vector3 b,Vector3 c,Vector3 na,Vector3 nb,Vector3 nc,Color tint)
        {
            a=view*a;b=view*b;c=view*c;
            faces.Add(new Face{a=a,b=b,c=c,ca=Shade(tint,view*na),cb=Shade(tint,view*nb),cc=Shade(tint,view*nc),depth=(a.z+b.z+c.z)/3});
        }
        private Vector3 Project(Vector3 p)
        {
            float perspective=8.5f/(8.5f+p.z*.32f);
            return new Vector3(p.x*perspective*pixelsPerUnit,p.y*perspective*pixelsPerUnit,0);
        }
        private void Tri(Vector3 a,Vector3 b,Vector3 c,Color tint,bool lit=true)
        {
            a=view*a; b=view*b; c=view*c;
            if(lit)
            {
                tint=Shade(tint,Vector3.Cross(b-a,c-a));
            }
            faces.Add(new Face{a=a,b=b,c=c,ca=tint,cb=tint,cc=tint,depth=(a.z+b.z+c.z)/3});
        }
        private void Ellipsoid(Vector3 center,Vector3 size,Color tint,int sides=12,int rings=6)
        {
            for(int r=0;r<rings;r++)
            {
                float latA=-Mathf.PI*.5f+r*Mathf.PI/rings,latB=latA+Mathf.PI/rings;
                for(int s=0;s<sides;s++)
                {
                    float u=s*Mathf.PI*2/sides,v=(s+1)*Mathf.PI*2/sides;
                    Vector3 a=center+Vector3.Scale(size,Sphere(latA,u));
                    Vector3 b=center+Vector3.Scale(size,Sphere(latA,v));
                    Vector3 c=center+Vector3.Scale(size,Sphere(latB,v));
                    Vector3 d=center+Vector3.Scale(size,Sphere(latB,u));
                    Vector3 inverse=new Vector3(1/(size.x*size.x),1/(size.y*size.y),1/(size.z*size.z));
                    Vector3 na=Vector3.Scale(a-center,inverse),nb=Vector3.Scale(b-center,inverse);
                    Vector3 nc=Vector3.Scale(c-center,inverse),nd=Vector3.Scale(d-center,inverse);
                    SmoothTri(a,b,c,na,nb,nc,tint);SmoothTri(a,c,d,na,nc,nd,tint);
                }
            }
        }
        private static Vector3 Sphere(float lat,float angle) =>
            new Vector3(Mathf.Cos(lat)*Mathf.Cos(angle),Mathf.Sin(lat),Mathf.Cos(lat)*Mathf.Sin(angle));
        private void Segment(Vector3 a,Vector3 b,float ra,float rb,Color tint,int sides=7)
        {
            Vector3 direction=(b-a).normalized;
            Vector3 up=Vector3.Cross(direction,Mathf.Abs(direction.y)>.92f?Vector3.right:Vector3.up).normalized;
            Vector3 across=Vector3.Cross(direction,up).normalized;
            for(int i=0;i<sides;i++)
            {
                float angle=i*Mathf.PI*2/sides;
                Vector3 offset=up*Mathf.Cos(angle)+across*Mathf.Sin(angle);
                tubeA[i]=a+offset*ra; tubeB[i]=b+offset*rb;
            }
            for(int i=0;i<sides;i++)
            {
                int j=(i+1)%sides;
                Vector3 ni=(tubeA[i]-a).normalized,nj=(tubeA[j]-a).normalized;
                SmoothTri(tubeA[i],tubeA[j],tubeB[j],ni,nj,nj,tint);
                SmoothTri(tubeA[i],tubeB[j],tubeB[i],ni,nj,ni,tint);
                Tri(a,tubeA[j],tubeA[i],tint);Tri(b,tubeB[i],tubeB[j],tint);
            }
        }
        private void BuildBody(float beat,float heave,float breath)
        {
            Vector3 bob=new Vector3(0,heave,0);
            Ellipsoid(bob+new Vector3(-.2f,0,0),new Vector3(.78f,.32f,.32f),Skin,16,8);
            Ellipsoid(bob+new Vector3(.17f,-.13f,0),new Vector3(.46f,.21f,.26f),Belly);
            // Overlapping breast plates give a solid chest without fine noisy scale detail.
            for(int i=0;i<5;i++)
                Ellipsoid(bob+new Vector3(.38f-i*.19f,-.22f,0),new Vector3(.115f,.065f,.24f-i*.015f),Belly,8,4);
            float neckLift=.03f*Mathf.Sin(beat-1)+breath*.065f;
            Vector3 shoulder=bob+new Vector3(.28f,.13f,0);
            Vector3 mid=bob+new Vector3(.62f,.34f+neckLift,0);
            Vector3 skull=bob+new Vector3(.97f,.57f+neckLift,0);
            Segment(shoulder,mid,.245f,.19f,Skin,12);
            Segment(mid,skull,.19f,.19f,Armor,12);
            Ellipsoid(skull,new Vector3(.38f,.245f,.245f),Armor,14,6);
            Vector3 snout=skull+new Vector3(.36f,-.045f,0);
            Ellipsoid(snout,new Vector3(.34f,.12f,.18f),Skin,10,5);
            float jawOpen=breath*.26f;
            Vector3 jawStart=skull+new Vector3(.04f,-.17f,0);
            Vector3 jawTip=skull+new Vector3(.61f,-.17f-jawOpen,0);
            Segment(jawStart,jawTip,.105f,.055f,Armor,8);
            MouthPosition=(snout+new Vector3(.30f,-.1f-jawOpen*.25f,0));
            for(int side=-1;side<=1;side+=2)
            {
                // Dark eyelid rim, luminous iris and a narrow vertical pupil.
                Vector3 eye=skull+new Vector3(.15f,.095f,side*.213f);
                Ellipsoid(eye,new Vector3(.135f,.093f,.04f),Bone,10,5);
                Ellipsoid(eye+new Vector3(.018f,0,side*.040f),new Vector3(.079f,.047f,.016f),Eye,10,4);
                Ellipsoid(eye+new Vector3(.023f,0,side*.055f),new Vector3(.012f,.041f,.006f),Bone,6,4);
                Vector3 horn=skull+new Vector3(-.16f,.18f,side*.17f);
                Vector3 elbow=horn+new Vector3(-.30f,.29f,side*.08f);
                Segment(horn,elbow,.1f,.055f,Horn);
                Segment(elbow,elbow+new Vector3(-.25f,.23f,side*.05f),.055f,.001f,Horn);
                Segment(skull+new Vector3(-.23f,-.02f,side*.18f),skull+new Vector3(-.56f,.08f,side*.36f),.085f,0,Armor);
                for(int tooth=0;tooth<3;tooth++)
                {
                    Vector3 at=snout+new Vector3(tooth*.14f-.04f,-.08f,side*.13f);
                    Segment(at,at+new Vector3(.015f,-.1f,0),.029f,0,Horn,5);
                }
                BuildLeg(bob+new Vector3(.13f,-.12f,side*.26f),side,false,beat);
                BuildLeg(bob+new Vector3(-.68f,-.09f,side*.23f),side,true,beat);
            }
            for(int i=0;i<7;i++)
            {
                float x=-.78f+i*.205f;
                float y=x>.25f?.32f+(x-.25f)*.55f:.3f;
                Vector3 p=bob+new Vector3(x,y,0);
                Segment(p,p+new Vector3(-.13f,.26f+i*.008f,0),.095f,.001f,Armor,5);
            }
        }
        private void BuildLeg(Vector3 start,int side,bool rear,float beat)
        {
            float lag=Mathf.Sin(beat-(rear?1.7f:1.1f))*.035f;
            Vector3 knee=start+new Vector3(rear?-.15f:.14f,-.28f+lag,side*.15f);
            Vector3 foot=knee+new Vector3(.29f,.035f,side*.07f);
            Segment(start,knee,rear?.12f:.065f,.065f,Skin,7);
            Segment(knee,foot,.063f,.039f,Armor,7);
            for(int i=0;i<3;i++)
            {
                Vector3 toe=foot+new Vector3(.12f,-.035f,(i-1)*.065f);
                Segment(foot,toe,.024f,.018f,Skin,5);
                Segment(toe,toe+new Vector3(.065f,.035f,0),.019f,0,Horn,5);
            }
        }
        private Vector3 WingPoint(Vector3 p,int side,float beat,float heave)
        {
            // Outer membrane lags the shoulder, flexing and folding on the recovering upstroke.
            float outer=Mathf.SmoothStep(0,1,(p.z-.55f)/1.75f);
            float flex=9*Mathf.Sin(beat-.7f)*outer*(1-glide);
            float fold=Mathf.Max(0,Mathf.Cos(beat-.35f))*.12f*outer*(1-glide);
            p.x-=fold;
            p.z*=side;
            float angle=-side*(WingAngle+flex)*Mathf.Deg2Rad;
            float sine=Mathf.Sin(angle),cosine=Mathf.Cos(angle);
            Vector3 result=new Vector3(p.x,p.y*cosine-p.z*sine,p.y*sine+p.z*cosine);
            result.y+=heave;
            return result;
        }
        private void BuildWing(int side,float beat,float heave)
        {
            Vector3 root=new Vector3(.12f,.16f,.22f);
            Vector3 elbow=new Vector3(.50f,.19f,.84f);
            Vector3 wrist=new Vector3(.30f,.16f,1.42f);
            var tips=WingTips;
            Vector3 wr=WingPoint(wrist,side,beat,heave);
            Vector3 previous=WingPoint(root,side,beat,heave);
            Vector3 e=WingPoint(elbow,side,beat,heave);
            Segment(previous,e,.07f,.055f,Armor); Segment(e,wr,.055f,.043f,Bone);
            Tri(previous,e,wr,Membrane);
            for(int sector=0;sector<tips.Length-1;sector++)
            {
                Vector3 a=tips[sector],b=tips[sector+1];
                // Subdivide the curved scalloped membrane; it has real camber rather than a flat quad.
                const int rows=5,cols=5;
                // Shared grid points avoid recalculating the same flex and normal for every triangle.
                for(int r=0;r<=rows;r++)
                    for(int c=0;c<=cols;c++)
                    {
                        int index=r*(cols+1)+c;
                        wingGrid[index]=WingPoint(MembranePoint(wrist,a,b,(float)c/cols,(float)r/rows),side,beat,heave);
                        wingNormals[index]=MembraneNormal(wrist,a,b,(float)c/cols,(float)r/rows,side,beat,heave);
                    }
                for(int r=0;r<rows;r++)
                    for(int c=0;c<cols;c++)
                    {
                        int p0=r*(cols+1)+c,p1=p0+1,p3=p0+cols+1,p2=p3+1;
                        SmoothTri(wingGrid[p0],wingGrid[p1],wingGrid[p2],wingNormals[p0],wingNormals[p1],wingNormals[p2],Membrane);
                        SmoothTri(wingGrid[p0],wingGrid[p2],wingGrid[p3],wingNormals[p0],wingNormals[p2],wingNormals[p3],Membrane);
                    }
                Vector3 last=WingPoint(a,side,beat,heave);
                for(int c=1;c<=6;c++)
                {
                    Vector3 next=WingPoint(MembranePoint(wrist,a,b,c/6f,1),side,beat,heave);
                    Segment(last,next,.017f,.017f,Bone,5); last=next;
                }
            }
            for(int i=0;i<tips.Length;i++)
            {
                Vector3 end=WingPoint(tips[i],side,beat,heave);
                Segment(wr,end,.028f,.011f,Bone,6);
                if(i==0) Segment(end,end+(end-wr).normalized*.13f,.022f,0,Horn,5);
            }
            Segment(WingPoint(root,side,beat,heave),WingPoint(tips[tips.Length-1],side,beat,heave),.04f,.02f,Skin);
        }
        private Vector3 MembraneNormal(Vector3 wrist,Vector3 a,Vector3 b,float u,float v,int side,float beat,float heave)
        {
            u=Mathf.Clamp(u,.01f,.99f);v=Mathf.Clamp(v,.02f,.99f);
            Vector3 du=WingPoint(MembranePoint(wrist,a,b,u+.005f,v),side,beat,heave)-WingPoint(MembranePoint(wrist,a,b,u-.005f,v),side,beat,heave);
            Vector3 dv=WingPoint(MembranePoint(wrist,a,b,u,v+.005f),side,beat,heave)-WingPoint(MembranePoint(wrist,a,b,u,v-.005f),side,beat,heave);
            return Vector3.Cross(du,dv).normalized;
        }
        private static Vector3 MembranePoint(Vector3 wrist,Vector3 a,Vector3 b,float u,float v)
        {
            Vector3 edge=Vector3.Lerp(a,b,u);
            edge=Vector3.Lerp(edge,wrist,Mathf.Sin(u*Mathf.PI)*.18f);
            Vector3 p=Vector3.Lerp(wrist,edge,v);
            p.y-=Mathf.Sin(v*Mathf.PI)*Mathf.Sin(u*Mathf.PI)*.19f;
            return p;
        }
        private void BuildTail(float beat,float heave)
        {
            for(int i=0;i<tail.Length;i++)
            {
                float u=(float)i/(tail.Length-1),s=u*(tailControl.Length-1);
                int j=Mathf.Min(tailControl.Length-2,Mathf.FloorToInt(s));float f=s-j;
                Vector3 a=tailControl[Mathf.Max(0,j-1)],b=tailControl[j];
                Vector3 c=tailControl[j+1],d=tailControl[Mathf.Min(tailControl.Length-1,j+2)];
                Vector3 p=.5f*((2*b)+(-a+c)*f+(2*a-5*b+4*c-d)*f*f+(-a+3*b-3*c+d)*f*f*f);
                p.y+=heave+Mathf.Sin(beat-u*3.5f)*.075f*u;
                p.z+=Mathf.Sin(PoseTime*2.2f-u*3)*.16f*u;
                tail[i]=p;tailRadii[i]=Mathf.Lerp(.22f,.012f,Mathf.Pow(u,.68f));
                if(i>0) Segment(tail[i-1],p,tailRadii[i-1],tailRadii[i],Skin,8);
                if(i>2 && i%3==0)
                    Segment(p+Vector3.up*tailRadii[i],p+new Vector3(-.055f,tailRadii[i]+.14f*(1-u),0),.048f*(1-u),0,Armor,5);
            }
            TailTip=tail[tail.Length-1];
        }
        private void BuildLightning(float strength)
        {
            float phase=BreathPhase;
            if(phase<.2f)
            {
                float r=Mathf.Lerp(.025f,.15f,phase/.2f);
                Ellipsoid(MouthPosition,new Vector3(r,r,r),Eye,10,5);return;
            }
            float fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,1,phase));
            float length=2.7f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.4f,phase));
            Vector3 last=MouthPosition;
            for(int i=1;i<=9;i++)
            {
                float u=i/9f;
                Vector3 next=MouthPosition+new Vector3(length*u,Mathf.Sin(i*2.1f+PoseTime*31)*.13f*u,Mathf.Cos(i*1.3f+PoseTime*23)*.1f*u);
                Bolt(last,next,.085f,new Color(.65f,.15f,1,.34f*fade));
                Bolt(last,next,.031f,new Color(.74f,.5f,1,fade));
                Bolt(last,next,.012f,new Color(.98f,.94f,1,fade));
                if(i==4 || i==6)
                {
                    Vector3 fork=next+new Vector3(.43f,(i==4?1:-1)*.4f,.09f);
                    Bolt(next,fork,.019f,new Color(.86f,.62f,1,fade));
                }
                last=next;
            }
        }
        private void Bolt(Vector3 a,Vector3 b,float width,Color tint)
        {
            // Crossed ribbons remain visible from both front and side.
            Vector3 up=Vector3.up*width,forward=Vector3.forward*width;
            Tri(a-up,b-up,b+up,tint,false);Tri(a-up,b+up,a+up,tint,false);
            Tri(a-forward,b-forward,b+forward,tint,false);Tri(a-forward,b+forward,a+forward,tint,false);
        }
    }
}
