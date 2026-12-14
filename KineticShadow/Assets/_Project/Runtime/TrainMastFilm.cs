using UnityEngine;

namespace KineticShadow.Escape
{
    public sealed partial class WardWindow
    {
        // All lines along the tunnel recede to the same point.
        const float RailX=561, RailY=355;

        void TrainFilm()
        {
            Color cream=Color.Lerp(Dawn,Color.white,.67f);
            Bar(0,0,1920,693,Night);
            Disc(RailX,RailY,795,Dusk,Color.clear);
            Plane(0,1920,0,RailX,RailX,RailY,Shade);
            Plane(RailX,RailX,RailY,0,1920,710,Ink);
            for(int i=0;i<6;i++)
            {
                float end=230+i*264;
                Stroke(RailX,RailY,end,0,9,Night);
                Stroke(RailX,RailY,end,0,2,Rim);
            }
            for(int i=0;i<10;i++)
            {
                float d=Mathf.Repeat(i*.1f+t*.86f,1);
                d*=d;
                float x=RailX-d*690, right=RailX+1630*d, top=RailY-442*d;
                Bar(x,top,right-x,31*d,Ink);
                Bar(x,top,62*d,690*d,Shade);
                Bar(x+60*d,top,6*d,675*d,Rim);
                Bar(right,top,65*d,760*d,Shade);
                Bar(x+43*d,top+32*d,318*d,12*d,cream);
                Bar(right-263*d,top+32*d,238*d,12*d,Art.Signal);
                float y=RailY+385*d;
                Bar(RailX+540*d,y,1100*d,22*d,Shade);
            }
            ExpressRail(675);
            ExpressRail(1255);
            Plane(RailX,RailX,RailY,-600,375,705,Rim);
            Stroke(RailX,RailY,308,705,14,Dawn);
            Stroke(RailX,RailY,376,705,13,Shade);
            for(int i=0;i<12;i++)
            {
                float d=Mathf.Repeat(i/12f+t*.83f,1);
                float s=d*d, x=RailX-(710+i%3*122)*s, y=RailY+304*s;
                float lean=(i%2==0 ? 20 : -18)*s;
                Stroke(x-lean,y,x,y-140*s,31*s,Ink);
                Stroke(x+lean,y,x,y-140*s,23*s,Ink);
                Plane(x-37*s,x+30*s,y-215*s,x-56*s,x+38*s,y-86*s,Ink);
                Disc(x,y-236*s,31*s,Ink,Ink);
                Stroke(x+31*s,y-208*s,x+37*s,y-99*s,4*s,Lilac);
            }
            ExpressCar(.48f+.62f*t+.79f*t*t,cream);

            float lamp=424+214*t, aim=170+910*Mathf.SmoothStep(0,1,t);
            Plane(lamp-28,lamp+28,92,aim-218,aim+218,705,new Color(1,.8f,.56f,.17f));
            Plane(lamp-28,lamp+28,92,aim-181,aim+181,705,new Color(1,.8f,.56f,.09f));
            Bar(lamp-9,0,18,79,Ink);
            Plane(lamp-27,lamp+27,50,lamp-50,lamp+50,94,Ink);
            Bar(lamp-32,88,64,10,cream);
            Disc(lamp,96,102,cream,Color.clear);
        }

        void ExpressRail(float run)
        {
            Stroke(RailX,RailY,RailX+run,705,17,Rim);
            Stroke(RailX,RailY,RailX+run,705,4,Lilac);
        }

        void ExpressCar(float s,Color light)
        {
            float x=RailX+370*s, y=RailY-264*s;
            // The car sides are divided in depth, so the window spacing
            // compresses as it approaches the far end of the platform.
            Plane(x,x,y,RailX,x,RailY,Shade);
            Plane(RailX,x,RailY,x,x,RailY+217*s,Shade);
            Stroke(RailX,RailY,x,y,6*s,Lilac);
            Stroke(RailX,RailY,x,RailY+124*s,16*s,Art.Signal);
            for(int i=13;i>=0;i--)
            {
                float depth=s/(1+i*.39f);
                float px=RailX+322*depth;
                float half=39*depth/(1+i*.39f);
                Bar(px-half,RailY-132*depth,2*half,148*depth,i%4==3 ? Rim : Dawn);
                Disc(px,RailY-72*depth,.6f*half,Shade,Shade);
                Plane(px-.65f*half,px+.65f*half,RailY-52*depth,px-half,px+half,RailY+20*depth,Shade);
            }
            Bar(x+70*s,y+424*s,392*s,91*s,Ink);
            Plane(x+52*s,x+466*s,y,x,x+519*s,y+55*s,Rim);
            Bar(x,y+54*s,519*s,371*s,Rim);
            Plane(x,x+519*s,y+424*s,x+43*s,x+476*s,y+483*s,Night);
            Bar(x+6*s,y+72*s,507*s,227*s,Ink);
            Bar(x+173*s,y+19*s,172*s,37*s,Ink);
            for(int i=0;i<9;i++) Bar(x+(182+18*i)*s,y+28*s,11*s,17*s,Art.Signal);
            for(int i=0;i<2;i++)
            {
                float a=x+(29+i*238)*s;
                Plane(a+26*s,a+222*s,y+92*s,a,a+222*s,y+269*s,Night);
                Plane(a+112*s,a+215*s,y+92*s,a+18*s,a+84*s,y+232*s,Rim);
                Stroke(a+12*s,y+265*s,a+164*s,y+209*s,8*s,Ink);
            }
            Bar(x,y+300*s,519*s,122*s,Shade);
            Bar(x,y+364*s,519*s,24*s,Art.Signal);
            for(int i=0;i<4;i++) Bar(x+173*s,y+(321+i*21)*s,169*s,12*s,Ink);
            for(int i=0;i<2;i++)
            {
                float cx=x+(73+i*372)*s, cy=y+353*s;
                Disc(cx,cy,60*s,Ink,Ink);
                Plane(cx-32*s,cx+30*s,cy,cx+36*s,cx+440*s,cy+320*s,new Color(1,.74f,.55f,.16f));
                Disc(cx,cy,188*s,Dawn,Color.clear);
                Disc(cx,cy,36*s,Color.white,light);
                Bar(cx-155*s,cy-2*s,310*s,4*s,light);
            }
        }

        void MastFilm()
        {
            float flash=Mathf.Clamp01(1-Mathf.Abs(t-.37f)*19);
            Bar(0,0,1920,700,Color.Lerp(Night,Rim,flash));
            Disc(1080,438,1170,Dusk,Color.clear);
            Disc(1200,253,421,Lilac,Color.clear);
            for(int i=0;i<21;i++)
            {
                float x=(i*791)%2690-710-168*t, y=i*133%255;
                Plane(x+156,x+610,y,x,x+487,y+16+i%3*14,Night*.44f);
            }
            Disc(470,216,518,Lilac*flash,Color.clear);
            Color bolt=Color.Lerp(Lilac,Color.white,flash);
            bolt.a=Mathf.Max(.31f,flash);
            Stroke(705,-20,473,146,7,bolt);
            Stroke(473,146,564,132,6,bolt);
            Stroke(564,132,361,311,5,bolt);
            Stroke(361,311,395,309,4,bolt);
            Stroke(395,309,212,521,3,bolt);
            Stroke(486,201,523,249,3,bolt);
            Stroke(523,249,516,292,2,bolt);

            // The outage sweeps across the streets and then the ward.
            float sweep=3070*t-135;
            for(int row=0;row<3;row++)
            for(int i=0;i<28;i++)
            {
                float x=i*79-100-t*34*(row+1);
                float roof=251+row*105+(i*71+row*124)%147;
                Color wall=row==0 ? Rim : row==1 ? Night : Shade;
                Bar(x,roof,82,709-roof,wall);
                Bar(x+8,roof-14,39,16,wall);
                if(i%3==0) Bar(x+39,roof-71,3,62,wall);
                if(x<sweep-row*69) continue;
                for(int j=0;j<21;j++)
                    if((i*37+j*7)%13<8)
                        Bar(x+8+j%3*22,roof+9+j/3*20,13,6,i%5==0 ? Dawn : Lilac);
            }
            const float cx=1200;
            for(int side=-1;side<=1;side+=2)
            {
                Stroke(cx,141,cx+side*285,520,3,Shade);
                Stroke(cx,215,cx+side*436,602,3,Shade);
                Stroke(cx+side*6,113,cx+side*48,430,13,Ink);
            }
            Bar(cx-6,86,12,346,Shade);
            for(int i=0;i<6;i++)
            {
                float y=126+i*49, r=8+i*6;
                Stroke(cx-r,y,cx+r+6,y+49,6,Ink);
                Stroke(cx+r,y,cx-r-6,y+49,6,Ink);
                Bar(cx-r-11,y,2*r+22,7,Ink);
            }
            for(int i=0;i<2;i++)
            {
                float y=163+i*100, r=52+i*27;
                Bar(cx-r,y,r*2,11,Ink);
                Bar(cx-r,y-29,12,48,Ink);
                Bar(cx+r-12,y-29,12,48,Ink);
            }
            Bar(726,553,940,148,Ink);
            Bar(919,465,546,232,Ink);
            Bar(1078,399,244,71,Ink);
            Bar(1063,396,274,11,Shade);
            Bar(910,460,571,14,Shade);
            for(int i=0;i<18;i++)
            {
                float x=753+i*50;
                if(x<sweep) continue;
                for(int j=0;j<3;j++) Bar(x,574+j*33,38,13,Dawn);
                if(i>=4 && i<14 && (i<8 || i>9)) Bar(x,499,38,26,Lilac);
            }
            Color cross=sweep<cx ? Dawn : Rim;
            Bar(cx-10,477,20,65,cross);
            Bar(cx-32,499,64,20,cross);
            float pulse=Mathf.Clamp01(1-13*Mathf.Min(Mathf.Abs(t-.73f),Mathf.Abs(t-.91f)));
            Disc(cx,83,108+111*pulse,Art.Signal,Color.clear);
            Bar(cx-12,67,24,31,Art.Signal);
            Bar(cx-5,70,10,21,Color.Lerp(Dawn,Color.white,pulse));
            Bar(cx-59-114*pulse,81,118+228*pulse,3,Art.Signal);
            if(rain)
                for(int i=0;i<145;i++)
                {
                    float x=Mathf.Repeat(i*411-372*t,2010);
                    float y=Mathf.Repeat(i*149+1511*t,742)-45;
                    Stroke(x,y,x-9,y+37,1.5f,Lilac*.44f);
                }
        }
    }
}
