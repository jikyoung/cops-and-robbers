using System.Collections;
using UnityEngine;

public partial class ParkourLab {
    const string ArtName="청실홍실 · 산마루 원단길";
    void DressCourt(){
        var root=shutter.transform.parent.GetComponent<MeshRenderer>();
        var kit=new TailorStreet(root.sharedMaterial,signPaint);
        kit.Build();
    }
    // Compact HUD for the cutting-table route. Leave map, results and all input bindings intact.
    static readonly string[] Tool356={"F","Space","Space","F"};
    static readonly string[] Gate356={"재단대 넘기","원단 수레","하역대 착지","셔터 슬라이딩"};
    void TailorHud(){
        var tone=Accent;
        var ink=new Color(.01f,.025f,.043f,.925f);
        int i=Mathf.Clamp(GuideStage352(),0,3);
        var p=Selected.Position;
        bool corner=i==3&&p.x<18.45f&&p.z< -1;
        float line=i==0?1.82f-p.x:i==1?5.48f-p.x:i==2?10.12f-p.x:3.45f-p.z;
        bool missed=_step<3&&Selected.grounded&&p.y<.55f&&p.x>(_step==0?3.5f:_step==1?7.3f:11.25f);
        bool close=!missed&&(i==3?Mathf.Abs(p.x-19.49f)<2.1f:Mathf.Abs(p.z+3.23f)<2)&&!corner&&line<1.6f&&line>-.47f;
        Panel(25,23,284,69,ink,10);
        Panel(25,23,5,69,tone,3);
        Text(45,30,120,30,"재봉골",21,Light,true);
        Text(116,32,90,26,"01   원단길",14,tone,true);
        Right(199,29,91,30,_clock.ToString("F2")+" 초",19,Light,true);
        for(int k=0;k<4;k++)Panel(45+k*62,69,56,5,k<_step?Mint:k==_step?tone:Field,2);
        if(Button(W-187,23,162,40,"Tab   "+_names[_who],true,tone,16)){Start351(0,1-_who);return;}
        if(!_checking||_profileRun){
            Panel(W-304,23,107,40,ink,8);
            Text(W-304,23,107,40,_fpsText,15,Light,true,TextAnchor.MiddleCenter);
        }
        if(_attempt&&_misses>0)Text(42,97,320,26,"실수  "+_misses+"회    "+_fault,15,Gold,true);
        if(!_attempt){
            Panel(25,H-119,436,93,ink,10);
            Text(43,H-111,390,29,"재단대    ›    수레    ›    하역대    ›    왼쪽 셔터",17,Light,true);
            Text(43,H-77,425,40,"Shift + W    달리기      ·      주황 선에서   F   넘기",17,Gold,true);
            Panel(W-407,H-70,382,44,ink,10);
            Text(W-390,H-70,363,43,"R  재시작     M  지도     5  자유     6  추격     H  숨김",14,Light,true);
            if(Button(W-145,71,120,31,"5    자유 연습",false,tone,14)){ShopStart(13);return;}
        }else{
            float left=W*.5f-171;
            Panel(left,H-94,342,55,ink,10);
            Panel(left+9,H-86,93,39,close?Gold:Field,7);
            Text(left+9,H-86,93,39,missed?"R":corner?"A":Tool356[i],18,close?TextInk:Light,true,TextAnchor.MiddleCenter);
            Text(left+119,H-94,219,55,missed?"발판 놓침  ·  다시 시도":corner?"끝에서 왼쪽으로":Gate356[i]+(close?"   ·   지금":""),18,Light,true);
            if(close||corner){
                Panel(W*.5f-64,H*.20f,128,36,Gold,12);
                Text(W*.5f-64,H*.20f,128,36,corner?"←   왼쪽":Tool356[i],18,TextInk,true,TextAnchor.MiddleCenter);
            }
        }
    }

    IEnumerator StitchChecks(){
        EndDrill();_recordPath=null;_runs.Clear();
        _hz=60;_follow=_firstPerson=_settings=_hide=_dual=_map=false;
        _distance=5.1f;_fov=55;_sideTarget=1;
        var deco=GameObject.Find(ArtName);
        Check(deco&&deco.GetComponentsInChildren<Collider>().Length==0,"356 visual layer only");
        for(int role=0;role<2;role++){
            Start351(0,role);
            var name=role==0?"tiger":"magpie";
            yield return "356-"+name+"-start";
            bool first=false,cart=false,deck=false,turn=false,slide=false;
            int blocked=0;
            for(int k=0;k<370&&!_ended;k++){
                var r=Selected;var p=r.Position;
                bool f=!first&&p.x>=1.82f;first|=f;
                bool j=!cart&&p.x>=5.48f;cart|=j;
                if(!deck&&r.grounded&&p.x>=10.19f&&p.y>1){j=true;deck=true;}
                if(!turn&&p.x>=18.8f){Orbit(-90,0,true,Dt);turn=true;}
                if(!slide&&p.z>=3.42f){slide=true;f=true;}
                Tick(j,false,f);
                if(Physics.CheckSphere(view.transform.position,.049f,RunnerMotor.Ground))blocked++;
                if(k==30||k==52||k==91||k==121||k==160||k==202||k==230){
                    _hide=k!=91;
                    yield return "356-"+name+"-"+k;
                    _hide=false;
                }
            }
            Check(_ended&&_step==4&&_misses==0&&blocked==0,"356 completed "+name+" time="+_clock+" contacts="+blocked);
        }
        Start351(0,0);_hide=true;
        view.transform.position=new Vector3(-.9f,4.4f,-.55f);
        view.transform.LookAt(new Vector3(10,2,-3.9f));yield return "356-yard";
        view.transform.position=new Vector3(10,5.5f,-8.99f);
        view.transform.LookAt(new Vector3(16,2.8f,4.2f));yield return "356-shop";
    }
}
