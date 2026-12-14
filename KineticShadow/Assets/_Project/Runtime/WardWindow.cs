using UnityEngine;
using UnityEngine.UI;

namespace KineticShadow.Escape
{
    // One untextured mesh for the reverse angle. Coordinates are relative to
    // the top left of the letterbox. The film clock drives every moving part.
    public sealed partial class WardWindow : MaskableGraphic
    {
        static readonly Color Night=new(.09f,.045f,.17f);
        static readonly Color Dusk=new(.70f,.39f,.89f);
        static readonly Color Dawn=new(1,.77f,.62f);
        static readonly Color Shade=new(.047f,.037f,.077f);
        static readonly Color Rim=new(.31f,.24f,.42f);
        static readonly Color Ink=Art.Ink;
        static readonly Color Lilac=Art.NeonLavender;
        static readonly Color Green=Art.SafeGreen;
        int level;
        bool restored, rain;
        float t=-1;
        VertexHelper mesh;

        public void SetScene(int chapter,bool ending,bool wet)
        {
            level=chapter;
            restored=ending;
            rain=wet && !ending;
        }

        public void Frame(float progress)
        {
            if(progress==t) return;
            t=progress;
            SetVerticesDirty();
        }

        void Point(float x,float y,Color tint) => mesh.AddVert(new Vector3(x,-y),tint,Vector2.zero);

        // A trapezoid specified by its upper and lower edges.
        void Plane(float left,float right,float y,float bottomLeft,float bottomRight,float bottom,Color tint)
        {
            int i=mesh.currentVertCount;
            Point(left,y,tint); Point(right,y,tint);
            Point(bottomRight,bottom,tint); Point(bottomLeft,bottom,tint);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }

        void Bar(float x,float y,float w,float h,Color tint) => Plane(x,x+w,y,x,x+w,y+h,tint);

        void Stroke(float x,float y,float x2,float y2,float width,Color tint)
        {
            var v=new Vector2(y-y2,x2-x).normalized*(width*.5f);
            int i=mesh.currentVertCount;
            Point(x-v.x,y-v.y,tint); Point(x2-v.x,y2-v.y,tint);
            Point(x2+v.x,y2+v.y,tint); Point(x+v.x,y+v.y,tint);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }

        void Disc(float x,float y,float radius,Color inside,Color edge)
        {
            int i=mesh.currentVertCount;
            Point(x,y,inside);
            for(int j=0;j<=48;j++)
            {
                float a=Mathf.PI*j/24;
                Point(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a),edge);
                if(j>0) mesh.AddTriangle(i,i+j,i+j+1);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh=vh;
            mesh.Clear();
            if(!restored && level>0)
            {
                switch(level)
                {
                    case 1: FoundryFilm(); break;
                    case 2: RiverFilm(); break;
                    case 3: TrainFilm(); break;
                    case 4: MastFilm(); break;
                }
                mesh=null;
                return;
            }
            Skyline();
            Bridge();
            if(rain)
                for(int i=0;i<68;i++)
                {
                    float y=Mathf.Repeat(i*241+t*1220,730)-37;
                    float x=Mathf.Repeat(i*467-t*260,2010);
                    Stroke(x,y,x-6,y+28,1.6f,Lilac*.45f);
                }
            // Window jamb, sill and the edge of the pulled curtain.
            Bar(0,0,267,700,Shade);
            Bar(260,0,41,700,Ink);
            Bar(302,0,5,700,Rim);
            Bar(1080,0,26,700,Shade);
            Bar(1106,0,8,700,Ink);
            Bar(0,608,1920,6,Rim);
            Bar(0,614,1920,90,Shade);
            Plane(1770,1920,0,1860,1920,700,Shade);
            Plane(1808,1895,0,1876,1920,700,Ink);
            Patient();
            Monitor();
            mesh=null;
        }

        void Skyline()
        {
            Color bottom=restored ? Dawn : Dusk;
            Color top=restored ? Rim : Night;
            Point(0,0,top); Point(1920,0,top); Point(1920,410,bottom); Point(0,410,bottom);
            mesh.AddTriangle(0,1,2); mesh.AddTriangle(0,2,3);
            Bar(0,410,1920,290,bottom);
            float sun=restored ? 345-66*t : 153+level*20;
            Disc(1374,sun,340,bottom,Color.clear);
            Color light=restored ? Color.white : Color.Lerp(Lilac,Color.white,.56f);
            Disc(1374,sun,111,light,light);
            for(int i=0;i<8;i++)
                Bar(945+i*145-90*t,113+i*22,160+i*8,3+i%3,Rim*.51f);

            // Successive streets regain power. In the last approach the
            // outage catches up from the left, right behind the runner.
            for(int row=0;row<2;row++)
            for(int i=0;i<24;i++)
            {
                float x=i*87-(row+1)*t*18;
                float roof=236+row*94+(i*83+row*60)%144;
                Color wall=row==0 ? Rim : Night;
                Bar(x,roof,89,600-roof,wall);
                Bar(x+12,roof-19,44,20,wall);
                Bar(x+29,roof-64,3,50,wall);
                bool on=restored ? x<550+t*3300 : level==4 ? x>t*2020 : i%4<level;
                if(on)
                    for(int j=0;j<8;j++)
                        Bar(x+11+j%2*32,roof+15+j/2*17,21,6,restored ? Dawn : Lilac);
            }
            if(level==1)
            {
                for(int i=0;i<3;i++)
                {
                    float x=1180+i*132;
                    Plane(x,x+30,136+i*33,x-13,x+43,401,Shade);
                    Bar(x-6,134+i*33,42,7,Art.Signal);
                    for(int j=0;j<7;j++)
                    {
                        float rise=Mathf.Repeat(j*22+t*181,154);
                        Disc(x+16+rise*.63f,130+i*33-rise,28+rise*.27f,Night*.73f,Color.clear);
                    }
                }
            }
            if(level==4)
            {
                Plane(1570,1578,81,1544,1604,412,Shade);
                for(int i=0;i<3;i++) Bar(1530-i*14,149+i*50,88+28*i,9,Shade);
                Disc(1574,81,32,restored ? Green : Art.Signal,Color.clear);
                Bar(1569,75,10,10,restored ? Green : Art.Signal);
            }
        }

        void Bridge()
        {
            Bar(0,474,1920,137,Rim);
            for(int i=0;i<40;i++)
                Bar(854+i*217%974+16*t,485+i*57%116,15+i%5*12,3,Dusk);
            Bar(0,439,1920,19,Shade);
            for(int i=0;i<7;i++) Plane(i*300,i*300+58,458,i*300+16,i*300+42,607,Shade);
            if(level==2)
            {
                float x=1300+21*t, y=540+3*Mathf.Sin(9*t);
                Plane(x,x+183,y,x+25,x+161,y+24,Shade);
                Bar(x+30,y-31,112,32,Shade);
                Bar(x+53,y-48,42,22,Shade);
                for(int i=0;i<5;i++) Bar(x+40+i*20,y-23,13,11,Dawn);
            }
            if(level!=3 && !restored) return;
            float cab=1980-t*1260;
            for(int i=0;i<4;i++)
            {
                float x=cab+218*i;
                Plane(x+34,x+214,366,x,x+214,438,Ink);
                Bar(x+18,419,195,5,Art.NeonPurple);
                for(int j=0;j<6;j++) Bar(x+38+j*29,378,22,24,restored ? Dawn : Lilac);
            }
            Disc(cab+16,412,67,Lilac,Color.clear);
        }

        void Patient()
        {
            float y=restored ? -38*Mathf.SmoothStep(0,1,t*2) : 4*Mathf.Sin(8*t);
            // Reclining bed, pillow and shoulder.
            Plane(156,224,313,391,471,700,Ink);
            Plane(227,352,330,421,564,696,Rim);
            Plane(242,335,342,449,531,696,Shade);
            Plane(451,590,317+y,346,752,700,Ink);
            Plane(467,562,251+y,436,606,365+y,Ink);
            // Profile, swept hair, receiver and a narrow reflected edge.
            Plane(433,566,101+y,393,609,155+y,Ink);
            Plane(394,608,154+y,431,587,273+y,Ink);
            Plane(486,599,266+y,534,580,294+y,Ink);
            Plane(574,600,198+y,579,620,231+y,Ink);
            Plane(393,492,123+y,439,482,193+y,Ink);
            Stroke(473,103+y,565,103+y,4,Lilac);
            Stroke(565,103+y,604,153+y,4,Lilac);
            Stroke(590,200+y,598,198+y,3,Lilac);
            Disc(456,223+y,30,Shade,Shade);
            Disc(456,223+y,14,Art.NeonPurple,Art.NeonPurple);
            Disc(456,223+y,10,Ink,Ink);
            Stroke(453,236+y,553,286+y,6,Shade);
            Stroke(547,283+y,562,286+y,7,Lilac);

            // Len raises a small lamp. Its two pulses bookend the campaign.
            bool signal=level==0 || restored;
            float hand=signal ? 495-Mathf.SmoothStep(0,162,t*5) : 490;
            Stroke(491,391+y,627,544+y,106,Shade);
            Stroke(590,546+y,791,hand,81,Shade);
            Stroke(484,402+y,625,543+y,74,Ink);
            Stroke(611,545+y,796,hand,61,Ink);
            Stroke(738,Mathf.Lerp(544+y,hand,.74f)-32,761,Mathf.Lerp(544+y,hand,.74f)+36,12,Lilac);
            Bar(769,hand-22,64,59,Ink);
            Bar(779,hand-51,100,47,Shade);
            Bar(851,hand-62,45,68,Ink);
            float flash=signal ? Mathf.Clamp01(1.65f-14*Mathf.Min(Mathf.Abs(t-.38f),Mathf.Abs(t-.63f))) : 0;
            if(signal)
            {
                Bar(893,hand-56,8,55,Lilac);
                Disc(901,hand-28,146,Lilac*(.33f+.66f*flash),Color.clear);
                Disc(901,hand-28,48,Color.white*flash,Color.clear);
            }
            Plane(810,975,523,510,1390,700,Shade);
            Plane(825,970,531,598,1384,700,Ink);
            Bar(0,628,1275,72,Ink);
            Bar(676,623,543,6,Rim);
        }

        void Monitor()
        {
            Bar(86,302,46,331,Ink);
            Bar(42,155,288,169,Ink);
            Bar(56,171,256,117,Shade);
            Color c=restored ? Green : Art.Signal;
            for(int i=0;i<4;i++)
                Bar(62+i*21,297,15,11,i<(restored ? 4 : 1) ? c : Rim);
            for(int i=0;i<2;i++)
            {
                float x=65+i*119;
                Stroke(x,238,x+33,238,4,c);
                Stroke(x+33,238,x+42,227,4,c);
                Stroke(x+42,227,x+53,249,4,c);
                Stroke(x+53,249,x+64,193,4,c);
                Stroke(x+64,193,x+73,262,4,c);
                Stroke(x+73,262,x+83,238,4,c);
                Stroke(x+83,238,x+119,238,4,c);
            }
            Bar(65+Mathf.Repeat(t*525,235),179,3,101,c*.6f);
        }
    }
}
