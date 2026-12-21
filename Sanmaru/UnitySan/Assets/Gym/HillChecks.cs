using UnityEngine;
using System.Collections;
using System.IO;
public partial class ParkourLab {
    void HillRun(float x,float z,float y,string label,int max=620,bool autoJump=false){
        int blocked=0;
        bool there=false;
        float lowest=100;
        for(int j=0;j<max;j++){
            var p=Selected.Position;
            var v=new Vector3(x-p.x,0,z-p.z);
            if(v.magnitude<.135f){there=true;break;}
            bool press=autoJump&&Selected.grounded&&p.x< -1.95f&&p.x> -3.15f;
            Drive(Quaternion.Euler(0,-_basis,0)*v.normalized,true,press,false,Dt);
            lowest=Mathf.Min(lowest,Selected.Position.y);
            if(Physics.CheckSphere(view.transform.position,.032f,RunnerMotor.Ground))blocked++;
        }
        Check(there&&Mathf.Abs(y-Selected.Position.y)<.32f&&blocked==0,label+" minY="+lowest.ToString("F2")+" cameraHits="+blocked);
    }
    IEnumerator HillVerify(string folder){
        _hz=60;_hide=false;
        for(int j=0;j<66;j++)yield return null;
        yield return HillShot(folder,"00-opening");
        HillMap(true);yield return HillShot(folder,"01-map");
        _hide=true;HillCamera();yield return HillShot(folder,"02-aerial");HillMap(false);_hide=true;
        for(int role=0;role<2;role++){
            string key=role==0?"tiger":"magpie";
            for(int i=0;i<Entry36.Length;i++){
                HillStart(i,role);
                Check(Selected.grounded&&Selected.Model.gameObject.activeSelf&&!Opponent.Model.gameObject.activeSelf&&
                    (Selected.Position-Entry36[i]).magnitude<.12f&&!Physics.CheckSphere(view.transform.position,.05f,RunnerMotor.Ground),
                    key+" start "+(i+1));
                if(role==1||i==0||i==2||i==3)yield return HillShot(folder,key+"-"+(i+1));
            }
            HillStart(0,role);
            HillRun(.4f,-14.4f,5.6f,key+" bridge");
            Check(Selected.grounded&&Selected.jumps==0,key+" dry crossing");
            HillRun(-10,-14.4f,4.56f,key+" roof jump",200,true);
            Check(Selected.jumps==1,key+" one jump");
            HillStart(1,role);
            HillRun(28.5f,-21,0,key+" south");
            HillRun(28.5f,22.35f,9.6f,key+" east");
            HillRun(-28.5f,22.35f,9.6f,key+" north");
            HillRun(-28.5f,-21,0,key+" west");
            HillRun(-27.5f,-21,0,key+" loop");
            HillStart(1,role);
            HillRun(-28.5f,22.35f,9.6f,key+" reverse west");
            HillRun(28.5f,22.35f,9.6f,key+" reverse north");
            HillRun(28.5f,-21,0,key+" reverse east");
            HillRun(-27.5f,-21,0,key+" reverse south");
            yield return null;
            HillStart(2,role);
            HillRun(21.25f,-14.4f,5.6f,key+" playground to market");
            HillRun(2,-14.4f,5.6f,key+" market to roof");
            HillStart(2,role);
            HillRun(21.25f,6.85f,5.6f,key+" cut through");
            HillRun(1.7f,6.85f,5.6f,key+" market to square");
            HillRun(-18.15f,6.85f,5.6f,key+" square to workshop");
            HillStart(3,role);HillRun(3.6f,6.4f,5.6f,key+" court");
            HillRun(7.5f,7.3f,5.6f,key+" turn");
            HillRun(7.5f,17.5f,9.6f,key+" play");
            HillStart(4,role);HillRun(-13,-5.43f,0,key+" factory");
            HillStart(5,role);HillRun(21.25f,3.95f,0,key+" stalls");
            HillRun(16.4f,4.1f,0,key+" exit");
            HillRun(16.15f,-6.31f,0,key+" underpass return");
            HillRun(12.5f,-6.31f,0,key+" stair foot");
            HillRun(12.5f,6.85f,5.6f,key+" stairs to square");
            HillStart(6,role);
            bool hit=false,aim=false;
            for(int f=0;f<165;f++){
                var p=Selected.Position;
                bool jump=!hit&&p.z>=7.46f;hit|=jump;
                aim|=Selected.Ticking&&Selected.TicAge>.088f;
                TickHill(aim,jump,hit);
                if(Selected.climbs>0)break;
            }
            Check(Selected.climbs>0&&Selected.ticCount>0,key+" cross-wall kicks="+Selected.ticCount+" climbs="+Selected.climbs);
            HillStart(0,role);
            Check(Selected.jumps==0&&Selected.climbs==0&&Selected.grounded&&Selected.Speed==0,key+" reset");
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
