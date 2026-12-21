using UnityEngine;

// Directed parkour links. Positions are decisions, never destinations for teleporting.
sealed class ChaseBrain
{
    public struct InputFrame{public Vector3 d;public bool fast,jump,hold,vault;}
    static Vector3 P(float x,float z,float y=0)=>new Vector3(x,y,z);
    static readonly Vector3[] N={
        P(1.57f,1),P(1.57f,5.84f),P(1.57f,12,2.4f),P(1.57f,15.42f,2.4f), // 0-3
        P(-1.63f,21.45f,2.4f),P(-1.63f,23.39f,2.4f),P(-2.2f,30,3.6f),P(-2.86f,41,6), // 4-7
        P(6.8f,45.6f,6),P(13.86f,45.6f,6),P(13.9f,24),P(13.9f,1.42f),P(5.7f,1.18f), // 8-12
        P(7.22f,25),P(7.22f,41.85f,6),P(1.6f,25.68f),P(1.6f,17.6f), //13-16
        P(-9.82f,1.6f),P(-9.82f,9.6f,1.8f),P(-9.8f,15.78f,1.8f),P(-7.33f,16.33f,1.8f),P(-7.48f,28.74f,3.6f),P(-7.57f,40.9f,6), //17-22
        P(-6.61f,9.35f,1.8f),P(-6.61f,12.8f,4.3f),P(-2.82f,7.08f),P(-2.82f,10.54f),P(-2.82f,16.21f,1.20f), //23-27
        P(5.6f,5.77f),P(5.6f,12,3.25f),P(-2.82f,1.43f),P(7f,17.7f),P(13.86f,17.7f),
        P(13.86f,33.9f,2.16f),P(7.21f,34,2.16f),P(-7.5f,22f,2.7f),P(-2.8f,35.4f,4.88f),P(-7.51f,35.43f,4.88f),
        P(-3.5f,17.92f),P(-3.53f,25.41f),
        P(19.49f,1.35f),P(19.49f,9.31f),P(19.49f,15.33f),P(19.49f,22.4f),
        P(23.93f,9.31f),P(23.93f,15.33f),P(24.1f,5.46f,1.8f),P(21.4f,5.76f,4.5f),
        P(19.49f,11.94f,4.5f),P(24.1f,-.02f),P(19.49f,19.4f)
    };
    static readonly int[][] To={
        new[]{1,30,12}, new[]{2,0}, new[]{3,1,27}, new[]{4,2,16},
        new[]{5,15,16},new[]{6,15},new[]{36,21,15},new[]{8,22,36},
        new[]{9,14,7},new[]{33,8},new[]{32,13,33,43},new[]{12,32,40},new[]{0,11,28},
        new[]{34,10,31,15},new[]{8,34},new[]{13,16,39},new[]{31,15,38},
        new[]{18,30},new[]{19,23,17},new[]{20,18},new[]{35,19,38},new[]{37,6,35},new[]{7,37},
        new[]{24,18},new[]{20,23},new[]{26,30},new[]{27,25},new[]{4,26,38},
        new[]{29,12},new[]{2,28,31},new[]{25,17,0},new[]{32,13,16},new[]{11,10,31,42},
        new[]{10,9},new[]{14,13},new[]{21,20},new[]{7,6},new[]{22,21},new[]{16,39},new[]{15,38},
        new[]{41,11,49},new[]{42,44,40},new[]{50,32,41,45},new[]{10,50},new[]{45,41},new[]{42,44},
        new[]{47,44,49},new[]{48},new[]{50},new[]{46,40},new[]{43,42}
    };
    readonly float[] cost=new float[N.Length];
    readonly bool[] done=new bool[N.Length];
    readonly bool flee;
    int prev=-1,from,to,visits;
    int avoid=-1;
    Vector3 known,pace,lastPos;
    float age,unseen,stuck,lastPlan,avoidFor,roam;
    public int redirects,searches,choices;
    public bool searching,cutting;
    public string Link=>from+">"+to;
    readonly int salt;
    readonly int[] trail=new int[N.Length];
    public ChaseBrain(bool escape,int route=0,int variety=0)
    {
        flee=escape;from=escape?1:0;to=escape?2:1;
        salt=variety;
        if(route==1){from=40;to=escape?41:40;}
        if(route==2){from=17;to=escape?18:17;}
        if(route==3){from=30;to=escape?25:30;}
        if(route==4){from=49;to=escape?46:49;}
        known=escape?P(1.57f,-1.36f):P(1.57f,4.3f);
    }
    static Vector3 Flat(Vector3 p){p.y=0;return p;}
    static bool Clear(Vector3 p,Vector3 q,float y=.96f){
        return !Physics.Linecast(p+Vector3.up*y,q+Vector3.up*y,RunnerMotor.Ground);
    }
    static int Nearest(Vector3 p){
        int result=0;float best=99999;
        for(int i=0;i<N.Length;i++){
            Vector3 v=p-N[i];v.y*=2.8f;
            float s=v.sqrMagnitude;
            if(s<best){if(!Clear(p,N[i]))s+=36;if(s<best){best=s;result=i;}}
        }
        return result;
    }
    bool Can(int a,int b,RunnerMotor r){
        if(avoidFor>0&&b==avoid)return false;
        if(a==1&&b==2)return r.Limit>=2.39f;
        if(a==28&&b==29)return r.Limit>=3.24f;
        if(a==23&&b==24)return r.Limit>=2.49f;
        return true;
    }
    int Route(int start,int goal,RunnerMotor r){
        for(int i=0;i<N.Length;i++){cost[i]=99999;done[i]=false;}
        cost[goal]=0;
        for(int k=0;k<N.Length;k++){
            int j=-1;float best=99999;
            for(int i=0;i<N.Length;i++)if(!done[i]&&cost[i]<best){j=i;best=cost[i];}
            if(j<0||j==start)break;
            done[j]=true;
            for(int i=0;i<N.Length;i++)if(!done[i]){
                foreach(var b in To[i])if(b==j && Can(i,b,r)){
                    float price=Vector3.Distance(N[i],N[b])+(N[b].y>N[i].y+2.2f?2:0);
                    cost[i]=Mathf.Min(cost[i],best+price);
                }
            }
        }
        int next=-1;float score=99999;
        foreach(int v in To[start]){
            if(!Can(start,v,r))continue;
            float d=cost[v]+Vector3.Distance(N[start],N[v]);
            if(d<score){score=d;next=v;}
        }
        return next;
    }
    int Escape(int a,RunnerMotor r){
        int win=-1;float best=-1000;
        var threat=known+pace*.4f;
        foreach(int b in To[a]){
            if(!Can(a,b,r))continue;
            var u=Flat(N[b]-N[a]).normalized;
            float away=Vector3.Dot(u,Flat(N[a]-threat).normalized);
            float score=away*(unseen<1.6f?4.7f:1);
            if(prev>=0)score+=1.85f*Vector3.Dot(u,Flat(N[a]-N[prev]).normalized);
            if(prev==b)score-=9;
            if(b==To[a][0])score+=1.32f;
            if((a==4&&b==5)||(a==3&&b==4)||(a==27&&b==4))score+=7;
            if(a==8&&b==9)score+=2.5f;
            if(a==0&&b==30&&visits%2==1)score+=4;
            if(a==30&&b==17&&visits%3==1)score+=5;
            if(a==18&&b==23)score+=2.5f;
            if(a==10&&b==13&&visits%3==2)score+=4;
            if(a==29&&b==2)score+=4;
            score+=.72f*Mathf.Sin(choices*3.23f+b*7.2f);
            if(salt>0){
                float jitter=Mathf.Sin(choices*9.41f+salt*5.76f+b*36.19f);
                score+=jitter*3.65f;
                if(trail[b]>0)score-=Mathf.Max(0,8-(choices-trail[b]))*.92f;
                if(unseen<.84f&&!Clear(threat,N[b],1.19f))score+=2.6f;
                if(unseen<.8f&&Flat(N[b]-threat).magnitude<2.5f)score-=6;
                if(a==41&&prev==40&&b==42)score+=3;
                if(a==46&&b==47)score+=12;
                if(a==11&&b==40)score+=3;
            }
            if(score>best){best=score;win=b;}
        }
        return win;
    }
    void Next(RunnerMotor r){
        choices++;trail[from]=choices;if(from==8)visits++;
        if(flee)to=Escape(from,r);
        else{
            // Estimate the next junction only from the last unobstructed sighting.
            var predicted=known+pace*Mathf.Clamp(.48f+unseen,.3f,1.35f);
            int goal=Nearest(predicted);
            cutting=false;
            if(unseen<1.35f && known.z>11 && known.z<25 && known.y>2.12f && pace.z>2 && (from==18||from==19||from==20||from==35||from==21)){
                goal=6;cutting=true;
            }
            if(unseen<1.35f&&known.z>13&&known.z<29&&known.y<.87f&&pace.x>2&&from==10){
                goal=13;cutting=true;
            }
            // Use the last visible direction at the shutter, never the hidden player's transform.
            if(salt>0&&unseen<1.85f&&known.x>17&&known.x<22&&known.z>2&&known.z<13&&pace.z>2&&known.y<2){
                if(from==11||from==32||from==10||from==45){goal=42;cutting=true;}
                else if(from==40){goal=41;cutting=true;}
            }
            if(salt>0&&unseen<1.2f&&known.x>18&&known.y>3.8f&&known.z<13){
                if(from==46||from==49||from==40){goal=48;cutting=true;}
                else if(known.z>9&&pace.z>1){goal=50;cutting=true;}
            }
            if(goal==from || unseen>2.8f && roam>0){
                if(unseen>.35f){searches++;roam=2.5f;}
                to=Escape(from,r);
            }else to=Route(from,goal,r);
        }
        if(to<0){avoidFor=0;to=Escape(from,r);}
        if(to<0)to=To[from][0];
        age=stuck=0;lastPlan=.34f;
    }

    bool direct,bridge;
    float inspect,roofCooldown;
    static bool Workshop(Vector3 p)=>p.x>=-8.55f&&p.x< -4.85f&&p.z>10.4f&&p.z<14.8f&&p.y>3.9f;
    bool SearchMarket(RunnerMotor r,Vector3 p,bool see,out InputFrame m)
    {
        m=new InputFrame{fast=true};
        if(flee||p.z<24||p.x<4.35f||p.y>7.77f)return false;
        bool over=known.y>7.6f&&known.x>=9.83f&&known.x<11.85f&&known.z>27.15f&&known.z<42.88f;
        if(!over && (see||unseen<.55f||unseen>4.5f||p.z<36||p.z>42||known.z<34||known.x<6))return false;
        // Take the stairs to a reachable height before pushing toward the parapet.
        float side=p.x<10.8f?-1:1;
        var target=P(side<0?7.53f:14.1f,39.35f);
        if(p.z>38.45f&&p.z<42.14f&&p.y>4.31f){
            target=P(10.82f,Mathf.Clamp(p.z,38.8f,41.47f));
            m.hold=true;m.jump=r.grounded;
        }
        direct=true;bridge=false;m.d=Flat(target-p).normalized;
        return true;
    }
    bool SearchRoof(RunnerMotor r,Vector3 p,bool see,float dt,out InputFrame m)
    {
        m=new InputFrame{fast=true};inspect-=dt;roofCooldown-=dt;
        if(flee)return false;
        if(see){
            if(Workshop(known))inspect=7;
            else if(known.y<2.6f || known.z<9 || known.z>15.5f)inspect=0;
        }
        bool landing=p.y>=1.65f&&p.y<2.12f&&p.x> -11&&p.x< -5&&p.z>8.2f&&p.z<17;
        // If the workshop lip hides the quarry on approach, finish searching the roof.
        if(!see && roofCooldown<=0 && landing && inspect<=0 && (unseen<1.6f||searching)){
            inspect=2.9f;roofCooldown=7;searches++;
        }
        if(inspect<=0)return false;
        if(Workshop(p)){
            inspect=0;roofCooldown=6;direct=true;return false;
        }
        if(p.z>19||p.x>6||p.y>3.95f)return false;
        Vector3 aim=P(-6.6f,12.6f);
        if(p.z<7.8f&&p.y<1.72f){
            aim=p.x> -8.85f?P(-9.86f,1.83f):P(-9.87f,9.56f);
        }else if(p.x> -5 && p.z<16.8f){
            if(p.y<.95f&&p.z<12.26f){aim=P(-3,14);m.jump=r.grounded;m.hold=true;}
            else if(p.x> -2.2f||p.z<12.35f||p.z>14.12f)aim=P(-3.43f,13.31f);
            else {aim=P(-7,13.34f);m.jump=r.grounded;m.hold=true;}
        }else if(p.z>=16.8f&&p.x> -5){return false;}
        else{
            // Climb the side the officer actually reached, without running past a corner.
            if(p.z<=10.65f && p.x> -8.7f)aim=P(Mathf.Clamp(p.x,-7.55f,-5.7f),12.88f);
            else if(p.z>=14.45f && p.x> -8.7f)aim=P(Mathf.Clamp(p.x,-7.55f,-5.7f),12.12f);
            else if(p.x<=-8.3f)aim=P(-6.26f,Mathf.Clamp(p.z,11.55f,13.65f));
            if(p.z>16.62f)aim=P(-7.2f,15.69f);
            float gap=Mathf.Max(0,Mathf.Max(Mathf.Abs(p.x+6.65f)-1.65f,Mathf.Abs(p.z-12.6f)-1.8f));
            m.hold=gap<1.93f;m.jump=m.hold&&r.grounded;
        }
        direct=true;bridge=false;
        m.d=Flat(aim-p).normalized;
        return true;
    }
    float storeMemory;
    bool CheckLoft(RunnerMotor r,bool see,float dt,out InputFrame m){
        m=new InputFrame{fast=true};
        if(flee)return false;
        Vector3 p=r.Position;
        storeMemory-=dt;
        if(see){
            if(known.x>16.5f&&known.x<22.8f&&known.y>4.21f&&known.z>4.8f&&known.z<12.85f)storeMemory=5.8f;
            else if(known.y<3.45f)storeMemory=0;
        }
        if(p.y>4.26f&&p.x<22.73f){storeMemory=0;return false;}
        if(storeMemory<=0||p.x<12||p.z>17||p.y>4.23f)return false;
        Vector3 aim=P(24.1f,-.18f);
        if(p.x>22.6f&&p.x<25.44f){
            if(p.z>=6.33f&&p.y<1.59f){
                aim=P(24.05f,4.92f);m.hold=true;m.jump=r.grounded;
            }else if(p.z>5.12f&&p.z<7.51f&&p.y>1.49f){
                // Plant on the top step before leaving it. Air steering alone
                // cannot redirect an upward sprint inside the narrow lane.
                if(r.grounded&&r.Velocity.z>1.3f){m.d=Vector3.zero;direct=true;return true;}
                aim=P(21.31f,Mathf.Clamp(p.z,5.7f,6.8f));m.hold=true;m.jump=r.grounded;
            }else{aim=P(24.09f,5.55f);m.fast=p.z<2.1f||p.z>7.51f;}
        }else if(p.z>4.65f)return false;
        direct=true;m.d=Flat(aim-p).normalized;return true;
    }
    void ShopSkill(RunnerMotor r,ref InputFrame m){
        var p=r.Position;
        if(p.y>1.1f||p.x<17.52f||p.x>21.47f||r.Low||r.vaulting)return;
        float sign=Mathf.Sign(m.d.z);
        float gate=(5.15f-p.z)*sign,sill=(12.33f-p.z)*sign;
        if(Mathf.Abs(m.d.z)>.47f&&gate>0&&gate<1.78f&&r.grounded){
            m.d=Vector3.forward*sign;m.vault=r.Speed>3.1f;
        }
        if(Mathf.Abs(m.d.z)>.47f&&sill>0&&sill<1.26f&&r.grounded){
            m.d=Vector3.forward*sign;m.vault=true;
        }
    }
    internal float reaction;
    float _response;
    bool _rising;
    Vector3 _pursuit;
    public InputFrame Plan(RunnerMotor r,RunnerMotor rival,float dt){
        var p=r.Position;var q=rival.Position;
        bool see=Clear(p,q,1.12f);
        if(see){known=q;pace=rival.Velocity;unseen=roam=0;}
        else unseen+=dt;
        searching=!flee&&unseen>.45f;
        var step=new InputFrame{fast=true};
        age+=dt;lastPlan-=dt;avoidFor-=dt;roam-=dt;
        if(r.OnWall){step.hold=true;step.d=Quaternion.Euler(0,r.yaw,0)*Vector3.forward;return step;}
        if(r.vaulting){step.d=Quaternion.Euler(0,r.yaw,0)*Vector3.forward;return step;}
        if(r.Low){step.d=Quaternion.Euler(0,r.yaw,0)*Vector3.forward;return step;}
        if(CheckLoft(r,see,dt,out var loft))return loft;
        if(SearchMarket(r,p,see,out var market))return market;
        if(SearchRoof(r,p,see,dt,out var rooftop))return rooftop;
        stuck=(Flat(lastPos-p).magnitude<.42f*dt && r.grounded)?stuck+dt:0;
        lastPos=p;
        // Commit to the take-off line instead of steering off the roof when the
        // target lands first and comes back into view.
        if(!flee&&!bridge && p.z>11.8f&&p.z<15.95f && p.y>2.3f && p.y<2.58f &&
           p.x>-.81f&&p.x<4.4f&&known.z>16.22f && known.y>1.58f && r.grounded){
            from=2;to=3;bridge=true;direct=false;age=0;
        }
        if(bridge&&(p.z>27.36f || p.y<1.6f || timedOut()))bridge=false;
        bool timedOut()=>stuck>.41f||age>3;
        bool free=!flee&&!bridge&&see&&Mathf.Abs(p.y-q.y)<1.45f&&Flat(q-p).magnitude<10.8f&&Clear(p,q,.44f);
        if(!free){_response=0;_pursuit=Vector3.zero;_rising=false;}
        if(free){
            direct=true;cutting=false;
            // React to visible ascent, never to the opponent's keys. Continue the approach until the read.
            if(reaction>0){
                bool rise=q.y>p.y+.45f;
                if(rise&&!_rising&&_pursuit.sqrMagnitude>.5f&&r.grounded)_response=reaction;
                _rising=rise;
                if(_response>0&&rise&&r.grounded){
                    _response-=dt;step.d=_pursuit;ShopSkill(r,ref step);return step;
                }
                if(!rise)_response=0;
            }
            var lead=q+pace*Mathf.Clamp(Flat(q-p).magnitude*.039f,.025f,.33f);
            if(!Clear(p,lead,.51f))lead=q;
            step.d=Flat(lead-p).normalized;_pursuit=step.d;
            ShopSkill(r,ref step);
            if(q.y>p.y+.68f&&r.grounded&&Flat(q-p).magnitude<2.25f)step.jump=step.hold=true;
            return step;
        }
        bool timed=stuck>.47f||age>5.5f;
        if((direct||timed)&&r.grounded){
            if(timed&&!direct){avoid=to;avoidFor=1.3f;redirects++;}
            direct=false;
            prev=-1;from=Nearest(p);
            if(Flat(p-N[from]).magnitude>1.38f&&Clear(p,N[from],.65f)){
                to=from;from=-1;age=stuck=0;
            }else Next(r);
        }
        float range=Flat(p-N[to]).magnitude;
        float tolerance=to==46?.26f:to>=40?.57f:(to==3||to==5||to==25||to==26||to==27)?.3f:to==23?.65f:1.25f;
        bool at=range<tolerance&&Mathf.Abs(p.y-N[to].y)<1.12f;
        if((to==3||to==5||to==25||to==26||to==27)&&p.z>=N[to].z-.08f&&Mathf.Abs(p.x-N[to].x)<2.8f&&Mathf.Abs(p.y-N[to].y)<.5f)at=true;
        if(to==47&&p.x<22.55f&&p.y>4.3f&&r.grounded)at=true;
        if(to==50&&p.z>18.86f&&from==48&&p.y<.2f)at=true;
        if(to==4&&p.z>=20.4f&&p.z<24&&p.y>2.1f&&p.y<2.7f)at=true;
        if(at){
            prev=from;from=to;Next(r);
            if(bridge&&from>=3&&from<6)to=from+1;
        }
        if(!bridge && !flee && lastPlan<0 && r.grounded && see && from>=0 && Flat(N[from]-p).magnitude<2.5f && Flat(N[to]-p).magnitude>5 && age<1.6f){
            int next=Route(from,Nearest(known+pace*.46f),r);
            if(next>=0&&next!=prev)to=next;
            lastPlan=.4f;
        }
        Vector3 aim=N[to];
        bool climb=from==1&&to==2||from==28&&to==29||from==23&&to==24;
        if(climb){
            float face=from==23?10.8f:8;
            aim.x=N[to].x;
            step.hold=p.z<face+.06f;
            step.jump=step.hold&&r.grounded&&p.z>=face-2.15f;
        }
        if(from==25&&to==26||from==26&&to==25){step.vault=Mathf.Abs(p.z-8.21f)<1.36f;}
        if(from==26&&to==27 && r.grounded && p.z>10.12f && p.z<12.36f){step.jump=true;step.hold=true;}
        if((from==3||from==27)&&to==4){
            step.jump=r.grounded && p.z<17.5f;
            if(from==3&&p.z<17.56f)aim.x=1.57f;
            else if(from==3&&p.x>-.98f){aim.x=p.x-2.45f;aim.z=p.z+2.45f;}
            if(from==27)aim.x=-2.82f;
            if(from==27)aim.z=22.6f;
        }
        if(from==4&&to==5){
            aim.z=24.25f;aim.x=Mathf.Min(-1.22f,p.x);
            if(p.x>-.98f&&p.z<22.92f){aim.x=p.x-2.45f;aim.z=p.z+2.45f;}
        }
        if(from==5&&to==6){step.jump=r.grounded&&p.z<24.2f;aim.x=Mathf.Clamp(p.x,-3.6f,-1.32f);}
        if(from==29&&to==2)aim.z=12.4f;
        if(from==2&&to==3)aim.z=16.16f;
        if(from==24&&to==20)aim.z=16.83f;
        if(stuck>.19f && r.grounded){step.jump=true;step.hold=true;}
        if((from==2||from==3||from==4||from==5||from==27)&&p.y<.67f && p.z>16 && r.grounded){
            from=p.z>21?15:16;to=from==15?13:31;age=0;aim=N[to];redirects++;
        }
        step.d=Flat(aim-p).normalized;
        if(from==46&&to==47&&p.y<4.25f){step.d=Vector3.left;step.hold=true;step.jump=r.grounded;}
        if(from==47&&to==48&&p.z>8.4f){
            step.d=new Vector3(Mathf.Clamp((19.49f-p.x)*1.25f,-.78f,.78f),0,1).normalized;
        }
        if(from==48&&to==50){step.d=Vector3.forward;step.vault=!r.grounded&&p.y<1.42f;}
        ShopSkill(r,ref step);
        if(climb&&Mathf.Abs(aim.x-p.x)<.55f)step.d=Vector3.forward;
        return step;
    }
}
