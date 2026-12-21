using System.Collections;
using UnityEngine;

public partial class ParkourLab
{
    IEnumerator RouteChecks(){
        bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-routeFilm")>=0;
        _hz=60;_recordPath=null;_runs.Clear();_hide=_settings=_dual=_firstPerson=_follow=false;
        _distance=5.1f;_fov=55;_sideTarget=1;
        for(int role=0;role<2;role++){
            for(int c=1;c<=2;c++){
                string id="353-"+(role==0?"tiger":"magpie")+"-"+(c+1);
                Start351(c,role);
                var before=Selected.Position;var cameraPos=view.transform.position;var cameraRot=view.transform.rotation;
                yield return id+"-start";
                int frame=0;
                if(film&&role==1)yield return "path-"+c+"-"+(frame++).ToString("D3");
                _map=true;_snap=true;CameraStep(0);
                if(role==0)yield return id+"-map";
                Check(view.orthographic&&VisibleMap(c==1?FootB:LineC)&&VisibleMap(c==1?DeckB:TopC),"353 map endpoints "+id);
                _map=false;_snap=true;CameraStep(0);
                Check(!view.orthographic&&before==Selected.Position&&_clock==0&&cameraPos==view.transform.position&&Quaternion.Angle(cameraRot,view.transform.rotation)<.1f,"353 restore "+id);
                int wait=0;bool jump1=false,jump2=false,across=false;
                bool bad=false;var last=ReadCue();int cues=0;
                for(int k=0;k<360&&!_ended;k++){
                    var r=Selected;var p=r.Position;
                    if(c==1){
                        bool j=!jump1&&p.x>=4.58f;jump1|=j;
                        if(r.Ticking&&r.TicAge>.095f)across=true;
                        if(!jump2&&r.climbs>0&&p.x>=10.02f){j=true;jump2=true;}
                        Drive(across&&r.climbs==0?Ahead+Vector3.left:Ahead,true,j,false,Dt,jump1&&r.climbs==0);
                    }else{
                        bool j=!jump1&&p.z>=1.50f;jump1|=j;
                        if(!jump2&&r.climbs==1&&wait++>=1){j=true;jump2=true;}
                        Tick(j,j||jump1&&r.climbs==0||jump2);
                    }
                    if(film&&role==1&&(k%2==1||_ended))yield return "path-"+c+"-"+(frame++).ToString("D3");
                    if(_ended)break;
                    var cue=ReadCue();cues|=1<<(int)cue;
                    if((int)cue>=(int)Cue353.MissB&&!bad){bad=true;Debug.Log("353 wrong cue "+cue+" "+p+" at "+k);}
                    if(cue!=last&&role==0)yield return id+"-"+cue;
                    last=cue;
                }
                Check(!bad&&_step==2&&_ended&&_misses==0,"353 prompts to finish "+id+" cues="+cues);
            }
            Start351(1,role);
            bool jumped=false;
            for(int k=0;k<132;k++){bool j=!jumped&&Selected.Position.x>=4.58f;jumped|=j;Tick(j,jumped);}
            Check(_step==0&&_misses>0&&ReadCue()==Cue353.MissB,"353 missed high wall "+role);
            // Reproduce a grab on the low deck without a tic-tac, just after a failed first gate.
            Selected.ResetAt(new Vector3(11.68f,0,-4.42f));
            Tick(true,true);
            for(int i=0;i<54&&!Selected.Hanging;i++)Tick(false,true);
            Check(Selected.Hanging&&_step==0&&ReadCue()==Cue353.MissB,"353 wrong ledge "+role);
            for(int k=0;k<13;k++)Drive(Vector3.zero,false,false,false,Dt);
            if(role==1)yield return "353-missed-deck";
            for(int k=0;k<23;k++)Drive(Vector3.left,false,false,false,Dt);
            Check(Selected.Hanging&&Selected.shifts>0&&Selected.HandError<.03f,"353 deck traverse "+role+" "+Selected.HandError);
            if(role==1)yield return "353-deck-traverse";
            Start351(1,role);
            Check(_step==0&&_misses==0&&ReadCue()==Cue353.Wall,"353 new attempt "+role);
        }
        EndDrill();
        foreach(int hz in new[]{60,30,120})for(int role=0;role<2;role++){
            _who=role;_hz=hz;Restart(0);
            var r=Selected;
            Until(5.75f);Tick(true,true);
            for(int k=0;k<2*hz&&!r.Hanging;k++)Tick(false,true);
            for(int k=0;k<hz/6;k++)Drive(Vector3.zero,false,false,false,Dt);
            string id="353-grip-"+role+"-"+hz;
            Check(r.Hanging,id+" enter");
            int gripFrame=0;
            if(film&&hz==60){_hide=true;yield return "hands-"+role+"-"+(gripFrame++).ToString("D3");}
            var skin=r.Model.Find(role==0?"Tiger":"MagpieMesh").GetComponent<SkinnedMeshRenderer>();
            var bones=skin.bones;
            var l=bones[10];var h=bones[34];
            var middle=System.Array.Find(bones,b=>b.name=="RightMiddleProximal");
            Check(middle!=null&&Vector3.Dot((middle.position-h.position).normalized,Vector3.forward)>.8f,id+" palm toward top");
            var start=r.Position;
            float worst=0,error=0,gap=0;int left=0,right=0;
            if(hz==60)yield return id+"-0";
            if(hz==60)Debug.Log(id+" pose "+bones[0].position+" shoulder "+bones[8].position+" hand "+l.position+" reach="+(Vector3.Distance(bones[8].position,bones[9].position)+Vector3.Distance(bones[9].position,l.position)));
            for(int k=0;k<hz*4/5;k++){
                var lp=l.position;var hp=h.position;
                Drive(k<hz*2/5?Vector3.left:Vector3.right,true,false,false,Dt);
                if(film&&hz==60)yield return "hands-"+role+"-"+(gripFrame++).ToString("D3");
                float a=Vector3.Distance(lp,l.position),b=Vector3.Distance(hp,h.position);
                worst=Mathf.Max(worst,Mathf.Min(a,b));error=Mathf.Max(error,r.HandError);
                if(a>.04f*30/hz&&b<.012f)left++;
                if(b>.04f*30/hz&&a<.012f)right++;
                gap=Mathf.Max(gap,Mathf.Abs(l.position.x-h.position.x));
                if(hz==60&&(k==3||k==6||k==10||k==14||k==20||k==31))yield return id+"-"+(k+1);
            }
            Debug.Log(id+" alternating="+left+"/"+right+" pin="+worst+" goal="+error+" width="+gap);
            Check(r.Hanging&&left>=2&&right>=2&&gap>.68f&&worst<.034f&&error<.03f,id+" alternate hands and support");
            var stop=r.Position;
            for(int k=0;k<hz/4;k++){
                Drive(Vector3.zero,false,false,false,Dt);
                if(film&&hz==60)yield return "hands-"+role+"-"+(gripFrame++).ToString("D3");
            }
            _hide=false;
            Check(r.Hanging&&(r.Position-stop).sqrMagnitude<.00002f&&Mathf.Abs(stop.x-start.x)<.04f&&Mathf.Abs(l.position.x-h.position.x)<.55f,id+" stop and center");
            Tick(false,false,true);
            Check(!r.Hanging&&!r.OnWall,id+" release");
        }
        _hz=60;
    }
    bool VisibleMap(Vector3 goal){
        var p=view.WorldToViewportPoint(goal);return p.x>.02f&&p.x<.98f&&p.y>.11f&&p.y<.9f;
    }
}
