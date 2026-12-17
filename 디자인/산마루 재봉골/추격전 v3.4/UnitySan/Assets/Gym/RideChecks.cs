using System.Collections;
using UnityEngine;

public partial class ParkourLab
{
    // Offline checks only. Evaluate the actual skinned surface, not just joint pivots.
    sealed class MotionProbe {
        readonly Vector3[] vertices;readonly BoneWeight[] weights;
        readonly Transform[] bones;readonly Matrix4x4[] bind,mat;
        public float maxHand=-9,minHand=9,minWall=9,seatHeight=-9,worstContact=-9,maxPlantDrift=0;
        Vector3 oldShoe;bool onStep;
        public MotionProbe(RunnerMotor r){
            var skin=r.Model.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh=skin.sharedMesh;
            vertices=mesh.vertices;weights=mesh.boneWeights;bind=mesh.bindposes;
            bones=skin.bones;mat=new Matrix4x4[bones.Length];
        }
        public void Sample(RunnerMotor r,int frame,bool step,ref float floor,ref float above,ref float near){
            for(int j=0;j<mat.Length;j++)mat[j]=bones[j].localToWorldMatrix*bind[j];
            float seat=9,palm=9,shoe=9,low=9,high=-9,edge=-9,wall=9,foot=9;
            for(int j=0;j<vertices.Length;j++){
                var v=vertices[j];var b=weights[j];int bone=b.boneIndex0;
                var p=mat[b.boneIndex0].MultiplyPoint3x4(v)*b.weight0
                    +mat[b.boneIndex1].MultiplyPoint3x4(v)*b.weight1
                    +mat[b.boneIndex2].MultiplyPoint3x4(v)*b.weight2
                    +mat[b.boneIndex3].MultiplyPoint3x4(v)*b.weight3;
                bool sole=bone>=62||bone>=57&&bone<=59;
                if(bone>=34&&bone<=54)palm=Mathf.Min(p.y,palm);
                if(bone==0||bone==60||bone==61)seat=Mathf.Min(p.y,seat);
                if(sole)shoe=Mathf.Min(p.y,shoe);
                low=Mathf.Min(p.y,low);high=Mathf.Max(p.y,high);
                if(!step&&p.z>=5&&p.z<=5.31f)edge=Mathf.Max(edge,p.y);
                if(step){
                    float d=Vector3.Dot(p-r.PlantPoint,r.PlantNormal);
                    wall=Mathf.Min(d,wall);
                    if(sole)foot=Mathf.Min(d,foot);
                }
            }
            if(!step&&frame>=12&&frame<=24){maxHand=Mathf.Max(maxHand,palm);minHand=Mathf.Min(minHand,palm);}
            if(!step&&frame>=14&&frame<=24)seatHeight=Mathf.Max(seatHeight,seat);
            if(step){
                minWall=Mathf.Min(minWall,wall);
                if(r.TicAge>=.097f&&r.TicAge<=.153f){
                    worstContact=Mathf.Max(worstContact,foot);
                    int footJoint=Vector3.Dot(r.Model.right,r.PlantNormal)<0?62:57;
                    if(onStep)maxPlantDrift=Mathf.Max(maxPlantDrift,(bones[footJoint].position-oldShoe).magnitude);
                    oldShoe=bones[footJoint].position;onStep=true;
                }
            }
            floor=Mathf.Min(floor,low);above=Mathf.Max(above,edge);near=Mathf.Min(near,foot);
            Debug.Log($"SURFACE {(step?"tic":"slide")} {frame} y {low:F3} palm {palm:F3} sole {shoe:F3} top {high:F3} gate {edge:F3} wall {wall:F3} shoe {foot:F3} seat {seat:F3}");
        }
    }
    void LineJump(bool hold=true){
        Restart(12);
        for(int j=0;j<_hz*2&&Selected.Position.x< -6.15f;j++)Tick();
        Tick(true,hold);
    }
    // Record in-engine frames only on an explicit offline capture request.
    IEnumerator MovementPreview(){
        _follow=_settings=_hide=_equal=false;
        _distance=5.1f;_fov=55;_hz=60;
        for(int take=0;take<6;take++){
            bool step=(take&1)==1;
            _dual=take<2;_who=take<4?0:1;Restart(step?12:7);
            _hide=true;
            bool triggered=false;
            for(int k=0;k<98;k++){
                bool action=!triggered&&(step?Selected.Position.x>=-6.15f:Selected.Position.z>=3.35f);
                triggered|=action;
                Tick(step&&action,step&&triggered,!step&&action);
                if(k%2!=0)continue;
                if(!_dual){
                    var pos=Selected.Position;
                    if(step){
                        view.transform.position=pos+new Vector3(.45f,1.19f,Mathf.Min(2.70f,-7.77f-pos.z));
                        view.transform.LookAt(pos+new Vector3(.12f,1.03f,0));
                    }else{
                        view.transform.position=pos+new Vector3(2.26f,.98f,-.92f);
                        view.transform.LookAt(pos+new Vector3(0,.86f,.05f));
                    }
                }
                yield return "take"+take+"-"+(k/2).ToString("D3");
            }
            Check(step?Selected.ticCount==1&&Selected.grounded:Selected.slides==1&&!Selected.Bumped,"reel take "+take);
        }
    }
    IEnumerator RideChecks(){
        _follow=_settings=_hide=_dual=_equal=false;
        _distance=5.1f;_fov=55;
        foreach(int h in new[]{60,30,120}){
            _hz=h;
            for(_who=0;_who<2;_who++){
                var r=Selected;bool pic=h==60;string id="v34 "+_who+" "+h+"Hz ";
                Restart(7);
                var probe=pic?new MotionProbe(r):null;
                if(pic)yield return "44-Shop"+_who;
                Until(3.43f);var begin=r.Position.z;Tick(false,false,true);
                int frames=1;
                float floor=9,above=-9,near=9;
                for(;frames<h&&r.Low;frames++){
                    if(pic){
                        probe.Sample(r,frames,false,ref floor,ref above,ref near);
                        if(frames==17)yield return "45-Slide"+_who;
                        if(frames==6||frames==12||frames==17||frames==23||frames==29||frames==36||frames==42){
                            var pos=r.Position;
                            var eye=pos+new Vector3(1.75f,.75f,-1.07f);
                            view.transform.position=eye;view.transform.LookAt(pos+new Vector3(0,.57f,.1f));
                            _hide=true;yield return "46-Profile"+_who+"-"+frames;_hide=false;
                        }
                    }
                    Tick();
                }
                if(pic){
                    Check(probe.maxHand<.05f&&probe.minHand>-.025f,id+"slide hand "+probe.minHand+".."+probe.maxHand);
                    Check(floor>-.005f,id+"slide surface "+floor);
                    Check(probe.seatHeight<.065f,id+"folded leg clearance "+probe.seatHeight);
                    Check(above>0&&above<1.23f,id+"head clears shutter");
                }
                Debug.Log("DRILL "+id+"slide "+frames*Dt+"s distance "+(r.Position.z-begin));
                Check(Mathf.Abs(r.SlideMetres-(r.Position.z-begin))<.13f,id+"HUD slide metres");
                Check(!r.Low&&!r.Bumped&&r.slides==1&&r.Position.z>6.17f&&Mathf.Abs(frames*Dt-r.SlideSpan)<.05f,id+"slide and recovery");
                LineJump(false);
                for(int j=0;j<h/2;j++)Tick();
                Check(!r.Ticking&&r.ticCount==0,id+"tap is a free jump");
                LineJump();bool pushed=false;
                for(int j=1;j<h*1.22f;j++){
                    if(r.Ticking&&pic){
                        probe.Sample(r,j,true,ref floor,ref above,ref near);
                        if(j==12)yield return "47-Step"+_who;
                        if(j==8||j==12||j==16||j==21||j==27||j==32){
                            var pos=r.Position;
                            view.transform.position=pos+new Vector3(.77f,.92f,Mathf.Min(2.5f,-7.76f-pos.z));
                            view.transform.LookAt(pos+new Vector3(0,1.01f,0));
                            _hide=true;yield return "48-Tic"+_who+"-"+j;_hide=false;
                        }
                    }
                    if(pic&&j==24)yield return "49-Exit"+_who;
                    if(r.ticCount==1&&!pushed){
                        pushed=true;Check(r.Velocity.z>3.8f&&j*Dt<.28f,id+"single impulse");
                        Check(Vector3.Dot(r.PlantNormal,Vector3.forward)>.95f,id+"right wall");
                    }
                    Tick(false,true);
                    if(r.grounded)break;
                }
                if(pic)Check(Mathf.Abs(near)<.074f&&probe.minWall>-.04f,id+"foot on wall "+near+" body "+probe.minWall);
                if(pic)Check(probe.maxPlantDrift<.024f&&probe.worstContact<.065f&&probe.worstContact>-.02f,id+"plant contact "+probe.worstContact+" drift "+probe.maxPlantDrift);
                Check(pushed&&r.ticCount==1&&r.kicks==1&&r.grounded&&!r.Ticking,id+"land after one step");
                Check(r.Position.z> -10.5f&&r.Position.z< -8.05f,id+"land toward centre");
                Debug.Log("DRILL "+id+"landing "+r.Position);
                Restart(12);r.ResetAt(new Vector3(-9.4f,0,-8.32f));r.yaw=90;
                for(int j=0;j<2*h&&r.Position.x< -6.15f;j++)Tick();
                Tick(true,true);bool other=false;near=9;
                if(pic)probe=new MotionProbe(r);
                for(int k=1;k<=h;k++){
                    if(r.Ticking&&pic)probe.Sample(r,k,true,ref floor,ref above,ref near);
                    if(r.ticCount==1&&r.PlantNormal.z<-.95f)other=true;
                    if(k==12&&pic)yield return "52-OtherWall"+_who;
                    Tick(false,true);
                }
                if(pic)Check(probe.minWall>-.04f&&probe.maxPlantDrift<.024f&&probe.worstContact<.065f&&probe.worstContact>-.02f,id+"opposite contact "+probe.worstContact+" drift "+probe.maxPlantDrift+" clearance "+probe.minWall);
                Check(other&&r.ticCount==1&&r.grounded,id+"left wall launch and landing");
                LineJump();
                for(int k=0;k<h/3;k++)Drive(new Vector3(-1,0,1),true,false,false,Dt,true);
                Check(!r.Ticking&&r.ticCount==0,id+"steer away before step");
                LineJump();
                for(int k=0;k<h/4&&!r.Ticking;k++)Tick(false,true);
                for(int k=0;k<h/4;k++)Drive(new Vector3(-1,0,1),true,false,false,Dt,true);
                Check(r.ticCount==1&&r.Velocity.z>5.3f,id+"aim across alley");
                Restart(12);r.ResetAt(new Vector3(-9.4f,0,-9.58f));r.yaw=90;
                for(int j=0;j<2*h&&r.Position.x< -6.15f;j++)Tick();Tick(true,true);
                for(int j=0;j<h/2;j++)Tick(false,true);
                Check(!r.Ticking&&r.ticCount==0,id+"no wall magnet at centre");
            }
            _who=0;_dual=true;Restart(7);Until(3.43f);Tick(false,false,true);
            for(int j=0;j<h/3;j++)Tick();
            Check(_players[0].Low&&_players[1].Low&&_players[0].Position.z>5.4f&&_players[1].Position.z>5.4f,"v34 compare under shutter "+h);
            if(h==60)yield return "51-BothSlide";
            LineJump();for(int k=0;k<h*.21f;k++)Tick(false,true);
            Check(_players[0].Ticking&&_players[1].Ticking&&_players[1].PlantNormal.z<-.9f,"v34 mirrored wall plant "+h);
            if(h==60)yield return "50-Pair";
            for(int k=0;k<h;k++)Tick(false,true);
            Check(_players[0].ticCount==1&&_players[1].ticCount==1&&_players[0].grounded&&_players[1].grounded,"v34 pair landing "+h);
            _dual=false;Restart(7);Check(!runLane.activeSelf,"practice wall hidden "+h);
        }
        _hz=60;
    }
}
