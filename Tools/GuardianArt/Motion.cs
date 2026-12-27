using System;
internal static partial class Guardian
{
    // Contacto, apoyo, paso, elevación y la segunda mitad del ciclo.
    static readonly int[] Step = { 6,4,0,-4,-6,-4,0,4 };
    static readonly int[] Lift = { 0,0,0,0,0,2,4,2 };
    static readonly int[] Rise = { 1,2,1,0,1,2,1,0 };
    static readonly int[] Breathe = { 1,1,2,2,2,1,0,0 };
    static readonly int[] Light = { 1,0,0,0,0,1,2,1 };
    static readonly int[] Curl = { 0,1,1,1,0,-1,-1,-1 };
    static readonly int[] Wind = { 0,0,1,1,0,0,-1,-1 };

    static void Standing(Pixel p,int dir,int k,bool walk)
    {
        int j=(k+4)%8;
        int rise=walk?Rise[k]:Breathe[k];
        int drift=walk?Curl[k]:0;
        int x=26+(dir==1?1:0)+drift;
        int y=18+rise;
        int motion=walk?Step[k]:0;
        int sway=walk?Wind[k]:0;
        int tail=dir==1?(walk?-3:-1):0;
        int billow=walk?1+Wind[(k+2)%8]:0;
        int baseY=dir==0&&!walk?50:51;

        Action feet=()=>{
            int span=walk&&dir!=1 ? 7+Math.Abs(motion)/5:7;
            if(dir==1){
                int near=walk?motion-1:-7, far=walk?1-motion:8;
                Boot(p,27+far,baseY-(walk?Lift[j]:1),dir,1,far,walk&&Lift[j]>0);
                Boot(p,26+near,baseY-(walk?Lift[k]:0),dir,-1,near,walk&&Lift[k]>0);
            }else{
                int a=dir==0?k:j,b=dir==0?j:k;
                Boot(p,26-span,baseY-(walk?Lift[a]:0),dir,-1,0,walk&&Lift[a]>0);
                Boot(p,26+span,baseY-(walk?Lift[b]:0),dir,1,0,walk&&Lift[b]>0);
            }
        };
        if(dir==2) feet();
        int hemLift=walk?1+rise:rise;
        Cape(p,x,y,dir,-drift+tail+(walk?sway:Wind[k]),billow,hemLift,sway);
        if(dir!=2){
            feet();
            if(dir==1) Arm(p,x+8,y+8,x+11+motion/2,y+16-(walk?motion/3:0),-1);
            Coat(p,x,y,dir);
            if(dir==1){
                int handX=x-8-motion;
                int handY=y+18-(walk?Math.Abs(motion)/3:Wind[k]);
                Arm(p,x-8,y+8,handX,handY,1);
            }else{
                int by=y+18;
                Arm(p,x-10,y+8,x-12-motion/3,by+motion/2-Wind[k],1);
                Arm(p,x+10,y+8,x+12-motion/3,by-motion/2-Wind[k],-1);
            }
        }
        else Emblem(p,26+(walk?drift:Wind[k]),y+8);
        Cowl(p,x,y,dir);
        Head(p,dir,x+(dir==1?1:0),rise,Light[k],!walk&&k==4);
    }
}
