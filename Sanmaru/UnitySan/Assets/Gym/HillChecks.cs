using UnityEngine;
using System.Collections;
using System.IO;
public partial class ParkourLab {
    bool Travel37(float x,float z,float y,string label,int jump=0,float limit=0,int max=360){
        int blocked=0;bool there=false,fired=false;float lowest=100;
        for(int j=0;j<max;j++){
            var p=Selected.Position;
            var v=new Vector3(x-p.x,0,z-p.z);
            if(v.magnitude<.18f){there=true;break;}
            bool press=!fired&&jump!=0&&Selected.grounded&&(jump==1?p.x>=limit:jump==2?p.z>=limit:p.x<=limit);
            fired|=press;
            _yaw=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
            Drive(Vector3.forward,true,press,false,Dt);
            lowest=Mathf.Min(lowest,Selected.Position.y);
            if(Physics.CheckSphere(view.transform.position,.032f,RunnerMotor.Ground))blocked++;
        }
        bool ok=there&&Mathf.Abs(y-Selected.Position.y)<.34f&&(jump==0||fired);
        Check(ok&&blocked==0,label+" minY="+lowest.ToString("F2")+" cameraHits="+blocked);
        return ok;
    }
    bool Spiral37(string key,int start=0){
        for(int j=start+1;j<=24;j++){
            float a=j*15f,d=a*Mathf.Deg2Rad;
            float y=a<78?7.2f+2.2f*a/78:a<102?9.4f:a<260?9.4f+(a-102)*3.4f/158:a<342?12.8f+(a-260)*2.8f/82:15.6f;
            if(!Travel37(4-5*Mathf.Sin(d),24.6f-5*Mathf.Cos(d),y,key+" winding "+j,0,0,85))return false;
        }
        return Travel37(4,24.6f,15.6f,key+" summit");
    }
    IEnumerator GripVerify(string folder,string key,int role){
        string[] probes={"side","higher","short","tap","out-of-reach","clear","too-high",
                         "spiral","offset","let-go","sprint","opposite","guardrail","west","spiral-tap"};
        for(int scenario=0;scenario<probes.Length;scenario++){
            bool stair=scenario==0||scenario==1||scenario==6||scenario==8||(scenario>=11&&scenario<=13);
            bool sprint=scenario==5||scenario==10,tap=scenario==3||scenario==14,far=scenario==4;
            HillStart(stair?10:11,role);
            bool outer=far||scenario==7||scenario==10||scenario==14;
            _yaw=scenario==11?90:stair?-90:far?122:outer?135:180;_pitch=stair?14:37;_snap=true;
            Vector3 start=stair?new Vector3(17.62f,0,scenario==8?9.53f:scenario==1?10.55f:scenario==6?12.81f:9.23f)
                               :outer?Entry36[11]:new Vector3(4.25f,15.6f,21.24f);
            if(scenario==11)start=new Vector3(12.78f,0,9.52f);
            if(scenario==12)start=new Vector3(-29.27f,0,8.28f);
            if(scenario==13)start=new Vector3(-16.91f,0,8.84f);
            Selected.ResetAt(start);Selected.yaw=_yaw;Selected.Draw(0);CameraStep(0);
            if(_hz==60&&(scenario==0||scenario==2||scenario==7||scenario==13)){
                _hide=false;yield return HillShot(folder,key+"-before"+scenario);_hide=true;
            }
            int hang=0,hits=0;float err=10;Vector3 bottom=start;
            for(int i=0;i<_hz*3;i++){
                var p=Selected.Position;
                bool hold=!tap||i==0||hang>_hz*.34f;

                Drive(Selected.climbs==0?Vector3.forward:Vector3.zero,sprint,i==0,scenario==9&&hang==4,Dt,hold);
                if(Selected.Hanging){
                    hang++;
                    err=Mathf.Min(err,Selected.HandError);
                    if(_hz==60&&(scenario==0||scenario==2||scenario==7)&&hang==Mathf.CeilToInt(_hz*.1f))
                        yield return HillShot(folder,key+"-hold"+scenario);
                }
                if(p.y>=8.8f&&Selected.Position.y<8.8f)bottom=Selected.Position;
                if(Physics.CheckSphere(view.transform.position,.025f,RunnerMotor.Ground))hits++;
                if(i>_hz*.3f&&Selected.grounded&&!Selected.OnWall)break;
            }
            var pos=Selected.Position;
            bool ok;
            if(scenario==9)ok=hang==4&&Selected.climbs==0&&pos.y<8;
            else if(scenario==6)ok=hang==0&&pos.y<.12f;
            else if(scenario==12){
                // The right rail crosses the mantle path here. Reject traversal through it.
                bool blocked=Physics.Raycast(new Vector3(-30.05f,3.12f,8.28f),Vector3.left,out var rail,.42f,RunnerMotor.Ground)&&rail.collider.name=="난간";
                ok=blocked&&hang==0&&pos.x> -30.15f&&pos.y<.12f;
            }
            else if(far)ok=hang==0&&bottom.z>15.4f&&bottom.y<8.8f&&pos.y<8;
            else if(sprint)ok=hang==0&&Mathf.Abs(pos.y-8.8f)<.1f;
            else {
                bool landed=pos.z<13.95f&&Mathf.Abs(pos.y-8.8f)<.1f;
                if(stair)landed=(scenario==11?pos.x>13.5f:scenario==13?pos.x< -17.7f:pos.x<16.49f)&&pos.y>2.35f;
                ok=hang>0&&Selected.climbs==1&&landed&&err<.045f;
            }
            Check(ok&&Selected.grounded&&hits==0,key+" grip "+probes[scenario]+" hz="+_hz+" hang="+hang+" wrist="+(hang==0?"-":err.ToString("F3"))+" crossing="+bottom+" hits="+hits);
            if(_hz==60&&(scenario==0||scenario==2))yield return HillShot(folder,key+"-finish"+scenario);
        }
    }
    IEnumerator Edges373(string folder,string key,int role){
        // Real takeoffs on the village geometry. Space is tapped, not held.
        string[] routes={"villa","garden","uphill","repair","eaves","sprint","short-on-slope","release","roof-wall","stone","equal","out-of-reach","ceiling","coast"};
        for(int i=0;i<routes.Length;i++){
            var start=Entry36[12];float yaw=180;
            switch(i){
                case 1: case 7:start=Entry36[13];break;
                case 2:start=new Vector3(35.64f,4.8f,-.82f);yaw=0;break;
                case 3:start=new Vector3(-12.95f,8.8f,10.42f);yaw=-90;break;
                case 4:start=new Vector3(34.43f,4.8f,-2.12f);yaw=-150;break;
                case 6:start.z+=.82f;start.y+=.228f;break;
                case 8:start=new Vector3(1,9.15f,-14.95f);yaw=0;break;
                case 9:start=new Vector3(-24.21f,0,-7.38f);yaw=-90;break;
                case 10: case 11: case 12:
                    start=new Vector3(i==11?-21.25f:-22.17f,5.7f,5.15f);yaw=-90;break;
            }
            // Isolate equal-height jumps and a narrow parapet with a temporary launch
            // pad. The lips belong to the map. A separate control obstructs headroom.
            GameObject pad=null;
            if(i==8||(i>=10&&i<=12)){
                pad=new GameObject("verification platform");pad.layer=8;
                pad.transform.position=start-Vector3.up*.12f;
                pad.AddComponent<BoxCollider>().size=new Vector3(1.5f,.24f,1);
                if(i==12){
                    var obstruction=new GameObject("ceiling control");obstruction.layer=8;
                    obstruction.transform.SetParent(pad.transform);
                    obstruction.transform.position=new Vector3(-27.7f,6.7f,5.15f);
                    obstruction.AddComponent<BoxCollider>().size=new Vector3(.8f,.3f,2);
                }
                Physics.SyncTransforms();
            }
            HillStart(i==1||i==7?13:12,role);
            Selected.ResetAt(start);_yaw=Selected.yaw=yaw;_pitch=21;Selected.Draw(0);_snap=true;CameraStep(0);
            if(_hz==60&&i<2){_hide=false;yield return HillShot(folder,key+"-start-"+routes[i]);_hide=true;}
            int hung=0;float wrist=10;bool clearStart=Selected.grounded;Vector3 last=Selected.Position;
            if(_hz==60)Debug.Log("EDGE START "+routes[i]+" "+last);
            bool release=i==7,miss=i==11||i==12,run=i==5;
            for(int j=0;j<_hz*3;j++){
                bool pull=!release&&hung>_hz*.29f;
                Drive(hung==0&&(i!=13||j<_hz*.7f)?Vector3.forward:Vector3.zero,run,j==0||pull&&Selected.Hanging,release&&hung==4,Dt,j==0||pull);
                if(Selected.Hanging){
                    hung++;
                    wrist=Mathf.Min(wrist,Selected.HandError);
                    if(_hz==60&&hung==8)yield return HillShot(folder,key+"-grip-"+routes[i]);
                }
                if(!Selected.OnWall&&Selected.grounded&&j>_hz*.25f)break;
                if(hung==0)last=Selected.Position;
            }
            var p=Selected.Position;
            bool ok=Selected.climbs==1&&hung>0&&wrist<.065f;
            if(i==0)ok&=Mathf.Abs(p.y-4.8f)<.1f;
            if(i==1)ok&=Mathf.Abs(p.y-1.09f)<.1f;
            if(i==2)ok&=p.y>6.4f&&p.y<6.9f&&p.z>3.55f;
            if(i==3)ok&=Mathf.Abs(p.y-7.6f)<.1f;
            if(i==4)ok&=p.y>4.17f&&p.y<5.12f;
            if(pad!=null){pad.SetActive(false);Destroy(pad);}
            if(i==8)ok&=Mathf.Abs(p.y-9.15f)<.1f;
            if(i==10)ok&=Mathf.Abs(p.y-5.7f)<.1f;
            if(i==9)ok&=Mathf.Abs(p.y-1.27f)<.1f;
            if(run)ok=hung==0&&Mathf.Abs(p.y-4.8f)<.1f;
            if(i==6)ok=hung==0&&p.z>3.23f&&p.y>6.3f;
            if(miss)ok=hung==0&&Selected.climbs==0&&p.y<.1f;
            if(release)ok=hung==4&&Selected.climbs==0&&p.y<.1f;
            Check(clearStart&&Selected.grounded&&ok,key+" edge "+routes[i]+" hz="+_hz+" start="+clearStart+" near="+last+" hang="+hung+" wrist="+wrist.ToString("F3"));
            if(_hz==60&&i<2)yield return HillShot(folder,key+"-end-"+routes[i]);
        }
    }
    IEnumerator HillVerify(string folder){
        _hz=60;_hide=false;
        for(int j=0;j<66;j++)yield return null;
        yield return HillShot(folder,"00-opening");
        HillMap(true);yield return HillShot(folder,"01-map");
        _hide=true;HillCamera();yield return HillShot(folder,"02-aerial");HillMap(false);_hide=true;
        for(int role=0;role<2;role++){
            string key=role==0?"tiger":"magpie";
            foreach(int rate in new[]{60,30,120}){_hz=rate;yield return Edges373(folder,key,role);}
            foreach(int rate in new[]{60,30,120}){_hz=rate;yield return GripVerify(folder,key,role);}_hz=60;
            for(int i=0;i<Entry36.Length;i++){
                HillStart(i,role);
                Check(Selected.grounded&&Selected.Model.gameObject.activeSelf&&!Opponent.Model.gameObject.activeSelf&&
                    (Selected.Position-Entry36[i]).magnitude<.12f&&!Physics.CheckSphere(view.transform.position,.05f,RunnerMotor.Ground),
                    key+" start "+(i+1));
                if(role==1||i==0||i==1||i==4||i==5)yield return HillShot(folder,key+"-"+(i+1));
            }
            bool Go(float x,float z,float y,string s,int jump=0,float limit=0)=>Travel37(x,z,y,key+" "+s,jump,limit);
            HillStart(0,role);
            Go(-6,-4,0,"market to shutter");Go(8,-4,2.4f,"mezzanine");Go(8,5.5f,4.8f,"sewing room");
            Go(5,9,4.8f,"back");Go(5,14.42f,4.8f,"uphill door");
            Go(5,19.66f,7.2f,"tower entrance");Go(4,19.6f,7.2f,"tower start");
            bool onTop=Spiral37(key);
            Check(onTop&&Selected.grounded&&Selected.jumps==0,key+" continuous no-jump ascent");
            if(onTop){
                _yaw=124;_pitch=16;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-summit");
                Go(4,26.9f,15.6f,"overlook");Go(22.68f,26.9f,15.56f,"skybridge");
                Go(22.68f,8.7f,8.8f,"down to dye roof");
            }
            yield return null;
            HillStart(2,role);Go(23.8f,5.12f,4.8f,"low bridge");Go(24.5f,.5f,4.8f,"dye");
            Go(26.83f,.5f,4.8f,"dye stair");Go(26.83f,11.25f,8.8f,"dye roof");
            Go(24.72f,11.58f,8.8f,"cross landing");Go(24.72f,8.74f,8.8f,"upper approach");Go(22.68f,8.91f,8.8f,"stair foot");Go(22.68f,26.9f,15.56f,"up to east home");Go(4,26.9f,15.6f,"back via bridge");Go(4,24.6f,15.6f,"top from east");
            HillStart(2,role);Go(4.43f,6.21f,4.8f,"atrium");Go(4.42f,1.45f,4.8f,"balcony");Go(1,1.42f,4.8f,"roof stair");
            Go(1,13,8.8f,"factory roof");Go(-13.75f,13,8.8f,"roof west");Go(-13.75f,10,8.8f,"takeoff");
            Go(-23.63f,10,7.6f,"over lane",-1,-15.21f);Go(-21.98f,21.23f,8.25f,"over wall",2,13.43f);
            Go(-13,21.39f,9.19f,"over steps",1,-18.65f);Go(-13,24.61f,9.19f,"above hillside");
            Go(-1.03f,24.6f,9.4f,"mid landing",1,-7.64f);Spiral37(key+" roof",6);
            Check(Selected.jumps==4&&Selected.grounded,key+" four roof jumps");
            yield return null;
            HillStart(7,role);Go(14.96f,3.7f,0,"underpass");Go(14.96f,14.1f,4.8f,"east approach");
            Go(14.08f,20,7.2f,"east garden");
            HillStart(7,role);Go(17.35f,-10,0,"outer foot");Go(17.35f,2.83f,4.8f,"outer steps");Go(23.5f,2.83f,4.8f,"dye side");
            Go(23.5f,15,4.8f,"rear dye exit");
            HillStart(1,role);Go(14.9f,-6.8f,0,"cut through");
            HillStart(8,role);Go(-21,.43f,0,"repair shop");Go(-12.51f,.56f,0,"west to workshop");
            Go(-21,.43f,0,"back inside"); Go(-21,4.83f,0,"north of house");
            HillStart(7,role);Go(15.49f,-3.94f,0,"window alley");
            _yaw=-90;
            for(int i=1;i<=2;i++){
                int inside=0;
                for(int j=0;j<114;j++){
                    Drive(Vector3.forward,true,j==0,false,Dt,true);
                    if(Physics.CheckSphere(view.transform.position,.032f,RunnerMotor.Ground))inside++;
                    if(i==1&&Selected.climbs==1)break;
                    if(i==2&&Selected.grounded&&Selected.Position.x<11.49f&&Selected.Position.y>2.34f)break;
                }
                bool entered=i==1?Selected.climbs==1&&Selected.Position.x<14.2f:Selected.Position.x<11.49f&&(Selected.jumps>0||Selected.climbs==2);
                Check(entered&&Selected.grounded&&Mathf.Abs(Selected.Position.y-1.2f*i)<.13f&&inside==0,key+(i==1?" awning mantle":" inside window")+" hits="+inside+" climbs="+Selected.climbs+" jumps="+Selected.jumps);
                for(int j=0;j<5;j++)Drive(Vector3.zero,false,false,false,Dt);
            }
            Go(8,-4.02f,2.4f,"window to mezzanine");Go(8,5.55f,4.8f,"window to sewing");
            HillStart(3,role);Go(-13.65f,12.94f,8.8f,"roof turn");Go(1,12.94f,8.8f,"return roof stair");Go(1,1.81f,4.8f,"down inside");
            Go(4.49f,1.83f,4.8f,"bypass stair");Go(4.49f,6.35f,4.8f,"return gallery");Go(8,6.32f,4.8f,"stair head");Go(8,-4,2.4f,"down to sorting");Go(-6,-4,0,"down to hall");Go(-6,-18,0,"back to street");
            HillStart(4,role);Go(5,19.7f,7.2f,"tower photo");_pitch=8;_yaw=-72;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-steps");
            // A real trip through both openings, plus contact checks next to them.
            HillStart(5,role);_yaw=132;_pitch=32;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-roofview");
            HillStart(2,role);_yaw=90;_pitch=6;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-bridge-door");
            Go(16,5.12f,4.8f,"open bridge");Go(7.9f,5.14f,4.8f,"bridge return");
            HillStart(1,role);Go(7.48f,-6.87f,0,"see east");_yaw=90;_pitch=5;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-east-door");
            Go(14.72f,-6.76f,0,"open side");Go(7.3f,-6.76f,0,"side return");
            Check(Physics.Raycast(new Vector3(13,1.45f,1.27f),Vector3.left,1.2f,RunnerMotor.Ground)&&
                  Physics.Raycast(new Vector3(13,6.5f,9.73f),Vector3.left,1.2f,RunnerMotor.Ground),key+" backed windows");
            HillStart(9,role);Go(29.31f,14.22f,0,"old gap east");Go(17.46f,13.55f,0,"under dye bridge");Go(17.53f,4.73f,0,"escape to alley");
            for(int scenario=0;scenario<12;scenario++){
                HillStart(9,role);
                _hz=(scenario==1||scenario==10)?30:(scenario==2||scenario==11)?120:60;
                bool stay=scenario==4; float reaction=scenario==3?.35f:scenario==5?.12f:scenario==6?.49f:.208f;
                int hits=0;float contact=0;int sign=1;float peak=0;int turns=0;
                for(int f=0;f<_hz*4;f++){
                    if(Selected.RunningWall){
                        contact+=Dt;
                        if(!stay&&contact>=reaction&&turns==Selected.kicks&&turns<(scenario>=9?3:2)){
                            sign=-sign;turns++;
                        }
                    }else contact=0;
                    bool cleared=scenario<8&&Selected.Position.z>15.64f&&Selected.Position.y>4.78f;
                    Drive(cleared?Vector3.zero:Vector3.right*sign,scenario!=7,f==0,false,Dt,!cleared);
                    
                    if(scenario==0&&(f==16||f==38))yield return HillShot(folder,key+"-kick"+f);
                    peak=Mathf.Max(peak,Selected.Position.y);
                    if(Physics.CheckSphere(view.transform.position,.032f,RunnerMotor.Ground))hits++;
                    if(f>_hz/2&&Selected.grounded)break;
                }
                bool ok=scenario==4?Selected.kicks==0&&Selected.climbs==0&&Selected.grounded&&peak<4.8f:
                   scenario>=9?Selected.kicks==3&&Selected.grounded&&Mathf.Abs(Selected.Position.y-8.8f)<.09f:
                   Selected.kicks==2&&Selected.grounded&&Selected.Position.z>15.49f&&Mathf.Abs(Selected.Position.y-4.8f)<.08f;
                Check(ok&&hits==0,key+" shaft "+scenario+" hz="+_hz+" kicks="+Selected.kicks+" top="+peak+" climbs="+Selected.climbs+" hits="+hits);
                if(scenario==0||scenario==9)Check(_hiddenBody!=role&&_arm>.75f,key+" landing camera arm="+_arm.ToString("F2"));
                if(scenario==0||scenario==9)yield return HillShot(folder,key+(scenario==9?"-roof-chain":"-climbed"));
            }
            _hz=60;
            // Isolate the gable seam. No claim of a routed jump from the market to this roof.
            HillStart(7,role);Selected.ResetAt(new Vector3(35.8f,8.28f,7.62f));
            _yaw=90;_pitch=32;_snap=true;
            for(int k=0;k<46;k++)Drive(Vector3.zero,false,false,false,Dt);
            Check(Selected.grounded&&Selected.Position.y>7.42f&&Selected.Position.y<7.84f,key+" gable support");
            yield return HillShot(folder,key+"-gable");
            _yaw=74;_pitch=24;_snap=true;CameraStep(0);yield return HillShot(folder,key+"-gable-angle");
            HillStart(9,role);_hide=false;for(int k=0;k<65;k++)yield return null;yield return HillShot(folder,key+"-tutorial");_hide=true;
            HillStart(0,role);Check(Selected.jumps==0&&Selected.climbs==0&&Selected.grounded&&Selected.Speed==0,key+" reset");
            yield return null;
        }
        Debug.Log("HILL CHECKS failures="+_fails);
        Application.Quit(_fails==0?0:3);
    }
    // Real-time run through five locations. Different from the fixed-step movement checks.
    IEnumerator HillBench(){
        int[] route={0,1,2,3,5};
        var ms=new System.Collections.Generic.List<double>(1600);
        if(!Screen.fullScreen)ToggleScreen();
        yield return new WaitForSecondsRealtime(2);
        for(int i=0;i<132;i++){ Drive(Vector3.forward,true,false,false,Mathf.Min(.077f,Time.unscaledDeltaTime)); yield return null; }
        double sum=0;
        int focused=0;
        for(int i=0;i<10;i++){
            HillStart(route[i%5],i/5);
            int n=0;
            double t0=Time.realtimeSinceStartupAsDouble, t=t0;
            do {
                Drive(Vector3.forward,true,false,false,Mathf.Min(.077f,Time.unscaledDeltaTime));
                yield return null;
                var end=Time.realtimeSinceStartupAsDouble;
                if(Application.isFocused)focused++;
                ms.Add((end-t)*1000);sum+=end-t;t=end;n++;
            }while(t-t0<2.12);
            Debug.Log("HILL RUN "+i+" frames="+n+" end="+Selected.Position);
        }
        ms.Sort();
        Debug.Log("HILL BENCH "+Screen.width+"x"+Screen.height+" render="+view.pixelWidth+"x"+view.pixelHeight+
           " fullscreen="+Screen.fullScreen+" focused="+focused+"/"+ms.Count+" seconds="+sum.ToString("F2")+" fps="+(ms.Count/sum).ToString("F2")+
           " p95="+ms[(int)(ms.Count*.95)].ToString("F2")+" p99="+ms[(int)(ms.Count*.99)].ToString("F2")+" max="+ms[ms.Count-1].ToString("F2"));
        if(Screen.fullScreen){ToggleScreen();yield return new WaitForSecondsRealtime(1.1f);}
        Application.Quit();
    }
    void TickHill(bool aim,bool jump,bool hit){
        Drive(aim?Vector3.forward+Vector3.left:Vector3.forward,true,jump,false,Dt,hit);
    }
    IEnumerator HillShot(string folder,string name){
        yield return null;
        yield return new WaitForEndOfFrame();
        var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
        tex.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);tex.Apply();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());Destroy(tex);
        Debug.Log("HILL FRAME "+name);
    }
}
