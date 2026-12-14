using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class WardWindow
    {
        static readonly Color Slag=new(.49f,.15f,.14f);
        static readonly Color Ember=new(1,.31f,.055f);
        static readonly Color Molten=new(1,.91f,.59f);
        static readonly Color Fjord=new(.065f,.26f,.32f);
        static readonly Color Mist=new(.37f,.79f,.83f);
        static readonly Color Arc=new(.64f,1,1);

        void FilmBand(float top,float bottom,Color high,Color low)
        {
            int i=mesh.currentVertCount;
            Point(0,top,high); Point(1920,top,high);
            Point(1920,bottom,low); Point(0,bottom,low);
            mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
        }

        void FoundryFilm()
        {
            // The contactor trips. The pump coasts to a stop while the
            // ladle is still tipped and the last of the charge drains out.
            float power=1-Mathf.SmoothStep(0,1,(t-.43f)*20);
            float flow=1-Mathf.SmoothStep(0,1,(t-.65f)*4);
            FilmBand(0,694,Night,Color.Lerp(Slag,Ember,.46f+.35f*flow));
            for(int i=0;i<9;i++)
            {
                float x=i*246-66;
                Bar(x,0,40,578,Night);
                Bar(x+40,0,6,578,Slag);
                Stroke(x+20,320,x+248,38,14,Night);
                Bar(x+85,145,99,7,Color.Lerp(Rim,Molten,power));
                Bar(x+77,134,115,11,Shade);
            }
            Bar(0,102,1920,26,Shade);
            Bar(0,346,1920,6,Night);
            Bar(0,386,1920,21,Night);
            for(int i=0;i<29;i++) Bar(i*69,344,5,43,Night);
            for(int i=0;i<3;i++)
            {
                int x=42+115*i;
                Bar(x,0,87,640,Shade);
                Bar(x+80,0,7,640,Slag);
                for(int j=0;j<3;j++) Bar(x-6,j*221+81-i*24,99,25,Ink);
            }

            float a=Mathf.Lerp(.18f,.61f,Mathf.SmoothStep(0,1,t*2.1f));
            Vector2 u=new(Mathf.Cos(a),Mathf.Sin(a));
            Vector2 v=new(-u.y,u.x);
            Vector2 pivot=new(597,235);
            Vector2 lip=pivot+u*309-v*119;
            float hit=lip.x+92;
            Disc(hit,505,479,Color.Lerp(Slag,Ember,flow),Color.clear);
            FoundryLadle(pivot,u,v);

            // A narrowing ballistic stream falls into the open trough.
            if(flow>0)
            {
                for(int i=0;i<17;i++)
                {
                    float q=i/16f;
                    float x=lip.x+q*92, y=Mathf.Lerp(lip.y,564,q*q);
                    float width=(58-23*q+5*Mathf.Sin(t*88+i))*flow;
                    Disc(x,y,width*2,Ember,Color.clear);
                    if(i==16) break;
                    float next=q+1/16f;
                    float x2=lip.x+next*92, y2=Mathf.Lerp(lip.y,564,next*next);
                    Stroke(x,y,x2,y2,width+9*flow,Ember);
                }
                for(int i=0;i<16;i++)
                {
                    float q=i/16f, next=q+1/16f;
                    Stroke(lip.x+q*92,Mathf.Lerp(lip.y,564,q*q),
                        lip.x+next*92,Mathf.Lerp(lip.y,564,next*next),
                        (37-16*q+5*Mathf.Sin(t*88+i))*flow,Molten);
                }
            }
            Plane(475,1453,547,362,1600,612,Ember);
            Plane(570,1360,551,426,1480,589,Molten);
            Disc(hit,558,204,Molten*flow,Color.clear);
            for(int i=0;i<92;i++)
            {
                float q=Mathf.Repeat(i*.617f+6*t,1);
                float dx=i*271%647-323, h=83+i*137%238;
                float x=hit+dx*q, y=558-h*4*q*(1-q)*flow;
                Stroke(x,y,x+dx*.018f,y-h*.072f*(1-2*q)*flow,2+i%4,i%3==0 ? Ember : Molten);
            }
            Plane(0,1920,598,0,1920,700,Shade);
            Bar(0,596,1920,7,Ember);
            for(int i=0;i<12;i++) Plane(i*167,i*167+93,611,i*167-57,i*167+34,694,Ink);
            FoundryPump(power);
        }

        void FoundryLadle(Vector2 pivot,Vector2 u,Vector2 v)
        {
            Vector2 P(float x,float y) => pivot+x*u+y*v;
            void Line(float x,float y,float x2,float y2,float w,Color c)
            {
                Vector2 p=P(x,y), q=P(x2,y2);
                Stroke(p.x,p.y,q.x,q.y,w,c);
            }
            void Plate(float x,float y,float w,float foot,float depth,Color c)
            {
                int i=mesh.currentVertCount;
                Vector2 p=P(x-w,y), q=P(x+w,y), r=P(x+foot,y+depth), s=P(x-foot,y+depth);
                Point(p.x,p.y,c); Point(q.x,q.y,c); Point(r.x,r.y,c); Point(s.x,s.y,c);
                mesh.AddTriangle(i,i+1,i+2); mesh.AddTriangle(i,i+2,i+3);
            }

            Plate(0,-144,275,191,342,Ink);
            Plate(4,-107,250,178,282,Shade);
            Line(264,-127,188,192,17,Slag);
            Line(274,-127,196,193,4,Ember);
            for(int i=-2;i<=2;i++) Line(100*i,-106,71*i,177,13,Ink);
            Plate(0,141,213,207,26,Ink);
            Line(191,191,-168,191,6,Slag);
            Plate(0,-161,292,282,50,Ink);
            Plate(12,-156,280,304,26,Ember);
            Line(-236,-143,290,-143,9,Molten);
            Line(272,-144,312,-119,21,Molten);
            Line(299,-126,288,-101,12,Ember);
            for(int i=-3;i<=3;i++)
            {
                Vector2 p=P(i*65,-124);
                Disc(p.x,p.y,4,Slag,Slag);
            }
            // Stationary trunnion yoke, rotating centre mark.
            Bar(pivot.x-43,0,86,pivot.y,Ink);
            Bar(pivot.x+32,0,7,pivot.y,Rim);
            Disc(pivot.x,pivot.y,91,Ink,Ink);
            Disc(pivot.x,pivot.y,67,Shade,Rim);
            Disc(pivot.x,pivot.y,56,Shade,Shade);
            Disc(pivot.x,pivot.y,31,Ink,Ink);
            Line(-17,0,17,0,7,Ember);
        }

        void FoundryPump(float power)
        {
            const float x=1570, y=409;
            float coast=Mathf.Clamp01((t-.43f)/.25f);
            float a=15*(Mathf.Min(t,.43f)+.25f*coast*(1-.5f*coast));
            float px=x+143*Mathf.Cos(a), py=y+143*Mathf.Sin(a);
            float rod=py-Mathf.Sqrt(305*305-(px-x)*(px-x));
            Bar(x-79,0,158,135,Ink);
            Bar(x-100,119,200,32,Shade);
            Bar(x-29,-61,58,rod+68,Rim);
            Bar(x-29,-61,7,rod+68,Dawn);
            Disc(x,y,288,Slag,Ink);
            Disc(x,y,277,Ink,Ink);
            Disc(x,y,236,Shade,Slag);
            for(int i=0;i<8;i++)
            {
                float c=Mathf.Cos(a+i*Mathf.PI/4), s=Mathf.Sin(a+i*Mathf.PI/4);
                Stroke(x,y,x+c*244,y+s*244,45,Ink);
                Disc(x+c*256,y+s*256,9,Slag,Slag);
            }
            Disc(x,y,86,Ink,Ink);
            Disc(x,y,64,Rim,Shade);
            Disc(x,y,47,Ink,Ink);
            Stroke(px,py,x,rod,50,Ink);
            Stroke(px-12,py,x-12,rod,7,Rim);
            Disc(x,rod,36,Shade,Ink);
            Disc(px,py,41,Ink,Ink);
            Disc(px,py,25,Shade,Rim);
            Disc(px,py,16,Ink,Ink);
            Color lamp=Color.Lerp(Art.Signal,Green,power);
            Bar(1762,0,158,694,Ink);
            Bar(1756,0,6,694,Slag);
            Bar(1731,127,161,125,Shade);
            Disc(1812,188,97,lamp,Color.clear);
            Disc(1812,188,31,lamp,lamp);
            Disc(1812,188,19,Color.white,lamp);
            Bar(0,518,352,182,Ink);
            Plane(352,352,518,352,582,700,Ink);
            Stroke(0,313,440,590,29,Ink);
            Bar(94,391,24,171,Ink);
        }

        void RiverFilm()
        {
            const int water=373;
            FilmBand(0,water,Night,Mist);
            Disc(1281,209,395,Mist,Color.clear);
            Disc(1281,209,109,Arc,Arc);
            for(int i=0;i<13;i++)
                Bar(847+i*141%791-56*t,151+i*19,129+i%4*79,2+i%4,Fjord*.33f);
            // Both banks recede into the mist. The alignment lights go dark.
            for(int i=0;i<24;i++)
            {
                int x=i*87-61;
                float h=62+i*43%83+Mathf.Abs(x-1150)*.087f;
                Plane(x,x+8,water-h,x-236,x+264,water,Fjord);
            }
            for(int i=0;i<124;i++)
            {
                int x=i*16;
                float h=20+i*51%71+Mathf.Abs(x-980)*.041f;
                Plane(x,x+1,water-h,x-29,x+29,water,Night);
            }
            Bar(0,359,1920,16,Night);
            FilmBand(water,698,Fjord,Shade);
            for(int i=0;i<69;i++)
            {
                float y=water+i*4;
                float x=1281+Mathf.Sin(i*31+9*t)*(28+i*2);
                Bar(x-48,y,64+i*53%118,2+i%3,Mist*(1-i*.011f));
            }
            for(int i=0;i<113;i++)
            {
                float x=Mathf.Repeat(i*197+49*t,2048)-100;
                Bar(x,382+i*77%311,17+i*29%87,2+i%3,i%4==0 ? Mist*.43f : Night*.59f);
            }
            for(int side=0;side<2;side++)
            {
                int x=side==0 ? 267 : 1630;
                Bar(x,257,10,124,Shade);
                Plane(x-9,x+19,245,x-15,x+25,263,Shade);
                Color c=t<.21f ? Dawn : Art.Signal;
                Bar(x-6,232,22,14,c);
                Disc(x+5,239,43,c,Color.clear);
                for(int j=0;j<12;j++)
                    Bar(x+12*Mathf.Sin(j+19*t)-11,380+j*6,23,2,c*.77f);
            }
            RiverCable();
            float glide=Mathf.Min(t,.46f);
            RiverFerry(567+499*glide*(.92f-glide),492+5*Mathf.Sin(13*t));

            // Mooring bollards, slack line and the end of the near jetty.
            Plane(1604,1920,505,1198,1920,696,Ink);
            Stroke(1605,504,1200,695,6,Fjord);
            Bar(1600,484,320,24,Shade);
            Bar(1710,368,68,194,Ink);
            Bar(1697,357,94,22,Ink);
            Bar(1697,355,94,4,Mist);
            Stroke(1744,404,1832,452,16,Ink);
            Stroke(1830,451,1920,469,16,Ink);
            Plane(0,93,517,0,456,699,Ink);
            Bar(142,435,47,196,Ink);
            Bar(135,428,61,10,Fjord);
            for(int i=0;i<31;i++)
            {
                int x=i*11, y=530+5*i;
                Stroke(x,y,x+i*17%66-33,y-56-i*47%111,5,Ink);
            }
        }

        void RiverCable()
        {
            Bar(109,0,49,546,Ink);
            Bar(157,0,4,513,Fjord);
            Bar(36,54,224,22,Ink);
            Stroke(126,184,248,67,13,Ink);
            float open=Mathf.SmoothStep(0,1,(t-.18f)*9);
            float x=555-open*53, y=140+open*(90+13*Mathf.Sin(t*23));
            float x2=555+open*62, y2=140+open*(43+11*Mathf.Cos(t*25));
            Stroke(239,59,387,101+open*54,11,Shade);
            Stroke(386,100+open*54,x,y,11,Shade);
            Stroke(x2,y2,830,116+open*31,11,Shade);
            Stroke(829,116+open*31,1187,-8,11,Shade);
            if(open==0) return;
            float glow=.68f+.27f*Mathf.Sin(t*52);
            Disc(x,y,137,Arc*glow,Color.clear);
            Disc(x2,y2,91,Lilac*glow,Color.clear);
            float px=x, py=y;
            for(int i=1;i<=8;i++)
            {
                float q=i/8f;
                float nx=Mathf.Lerp(x,x2,q);
                float ny=Mathf.Lerp(y,y2,q)+(i==8 ? 0 : 23*Mathf.Sin(32*t+i*2.7f));
                Stroke(px,py,nx,ny,10,Art.NeonPurple);
                Stroke(px,py,nx,ny,4,Arc);
                px=nx; py=ny;
            }
            for(int i=0;i<13;i++)
            {
                float age=Mathf.Repeat(i*.43f+t*7,1);
                float dx=i*37%139-70;
                Stroke(x+age*dx,y+age*age*140,x+(age+.07f)*dx,y+age*age*140+11,2,Arc);
            }
        }

        void RiverFerry(float x,float y)
        {
            float wake=1-Mathf.Clamp01(t*1.9f);
            for(int i=0;i<28;i++)
            {
                float z=Mathf.Repeat(t*2+i*.418f,1);
                Bar(x+31-z*(137+wake*446),y-5+z*57,26+i%4*31,3,Mist*(1-z));
                Bar(x+40+i*39%572,y+6+i*3,133-i*3,5,Shade*.81f);
                Bar(x+328+19*Mathf.Sin(13*t+i),y+9+i*4,46-i,3,Green*(1-i*.03f));
            }
            // Wheelhouse, aerial, cabin and illuminated medical emblem.
            Stroke(x+399,y-178,x+399,y-302,7,Ink);
            Stroke(x+335,y-181,x+399,y-277,3,Ink);
            Bar(x+369,y-267,60,6,Ink);
            Disc(x+399,y-302,19,Art.Signal,Color.clear);
            Disc(x+399,y-302,5,Art.Signal,Art.Signal);
            Plane(x+183,x+245,y-220,x+204,x+266,y-139,Shade);
            Bar(x+178,y-221,72,10,Ink);
            Plane(x+292,x+551,y-206,x+292,x+530,y-148,Ink);
            Bar(x+278,y-213,292,9,Ink);
            for(int i=0;i<5;i++) Bar(x+307+i*45,y-196,37,33,i==4 ? Dawn : Fjord);
            Bar(x+98,y-155,483,87,Shade);
            Bar(x+78,y-162,523,10,Ink);
            Bar(x+78,y-164,523,3,Mist);
            for(int i=0;i<9;i++)
            {
                if(i==4 || i==5) continue;
                float p=x+115+i*51;
                Bar(p,y-141,42,60,Mist);
                float h=y-119+i*11%14;
                Disc(p+23,h,9,Shade,Shade);
                Plane(p+12,p+33,h+9,p+5,p+37,y-78,Shade);
            }
            Disc(x+349,y-113,67,Green*.56f,Color.clear);
            Bar(x+339,y-143,20,60,Green);
            Bar(x+319,y-123,60,20,Green);
            Bar(x+6,y-94,692,4,Ink);
            for(int i=0;i<24;i++) Bar(x+8+30*i,y-95,4,39,Ink);
            Plane(x-12,x+736,y-73,x+41,x+661,y,Ink);
            Plane(x-10,x+735,y-74,x-7,x+727,y-66,Mist);
            Plane(x+25,x+682,y-22,x+32,x+673,y-13,Fjord);
            for(int i=0;i<5;i++)
            {
                float p=x+93+i*113;
                Disc(p,y-61,23,Fjord,Fjord);
                Disc(p,y-61,13,Ink,Ink);
            }
            Bar(x+698,y-102,7,32,Ink);
            Disc(x+701,y-102,25,Dawn,Color.clear);
            Disc(x+701,y-102,5,Molten,Molten);
        }
    }
}
