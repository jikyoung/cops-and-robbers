using UnityEngine;
using System.Collections;
public partial class ParkourLab
{
    IEnumerator CornerCases()
    {
        _hz=60;
        for(int i=0;i<2;i++){
            _who=i;_follow=true;
            for(int s=-1;s<=1;s+=2){
                Restart(0);Until(3);
                var side=Vector3.right*s;
                for(int k=0;k<6;k++)Drive(side,true,false,false,Dt);
                Check(Vector3.Dot(Selected.Velocity,side)>Selected.Speed*.78f,"side 100ms "+s+" "+i);
                for(int k=0;k<11;k++)Drive(side,true,false,false,Dt);
                for(int k=0;k<10;k++)Tick();
                Check(Vector3.Dot(Selected.Velocity,side)>Selected.Speed*.90f,"turn then forward "+s+" "+i);
                Restart(0);Until(2.5f);for(int k=0;k<4;k++)Drive(Ahead+side,true,false,false,Dt);
                Check(Vector3.Dot(Selected.Velocity,side)>Selected.Speed*.52f,"diagonal 67ms "+s+" "+i);
            }
            for(int s=-1;s<=1;s+=2){
                Restart(0);_follow=false;
                Selected.ResetAt(new Vector3(s<0?14.35f:7.3f,4.56f,38.43f));_yaw=90*s;Reframe();_snap=true;
                Tick(true,true);
                for(int k=0;k<80&&!Selected.Hanging;k++)Tick(false,true);
                Check(Selected.Hanging,"market grip "+i+" "+s);
                if(Selected.Hanging&&i==0&&s<0)yield return "21-Grip";
                for(int k=0;k<35;k++)Tick(false,true);
                Check(Selected.climbs==1&&Selected.Position.y>7.81f,"market mantle "+i+" "+s);
                for(int k=0;k<45;k++)Tick();
                Check(Selected.Position.y<7.5f&&s*(Selected.Position.x-10.82f)>1,"market over "+i+" "+s);
            }
        }
        for(int i=0;i<2;i++){
            _who=i;_follow=true;MarketDrill();
            Check(_station==6 && !_chase && view.transform.forward.x<-.7f,"market drill "+i);
            Check(Visible(new Vector3(11.74f,8.03f,38.43f))&&Visible(Selected.Position+Vector3.up*.12f),"step to lip visible "+i);
            if(i==0)yield return "23-Steps";
            Tick(true,true);
            for(int j=0;j<62 && !Selected.Hanging;j++)Tick(false,true);
            Check(Selected.Hanging,"market drill jump "+i);
            for(int j=0;j<36;j++)Tick(false,true);
            Check(Selected.Position.y>7.85f,"drill lands "+i);
            if(i==0)yield return "24-Summit";
            MarketDrill();Selected.ResetAt(new Vector3(14,0,28.93f));
            for(int j=0;j<8;j++)Tick();Tick(true,true);float high=0;bool ran=false;
            for(int j=0;j<155;j++){Tick(false,true);high=Mathf.Max(high,Selected.Position.y);ran|=Selected.RunningWall;}
            Check(ran&&high>1f&&high<3.2f&&Selected.grounded&&!Selected.OnWall&&Selected.climbs==0,"partial wall run "+i+" "+high);
        }
        for(int k=0;k<4;k++){
            if(k==0)RoofDrill();
            else {
                StartRound(1);
                Selected.ResetAt(new Vector3(k==2?-5.5f:-6.6f,4.30f,k==2?13.86f:12.63f));
            }
            if(k==1)Opponent.ResetAt(new Vector3(-9.68f,1.80f,12.2f));
            if(k==2)Opponent.ResetAt(new Vector3(-7.15f,1.80f,16.6f));
            if(k==3)Opponent.ResetAt(new Vector3(-6.47f,1.80f,9.1f));
            Selected.Ignore(Opponent);_started=true;_snap=true;bool picture=false;
            for(int j=0;j<60*14&&!_over;j++){
                Drive(Vector3.zero,false,false,false,Dt);
                if(k==0&&Opponent.climbs>0&&!picture){picture=true;yield return "22-Police";}
                if(j%180==0)Debug.Log("ROOF "+k+" t"+j/60+" "+Opponent.Position+" "+_bot.Link+" sight="+_seen);
            }
            Check(_caught&&Opponent.climbs>0,"police workshop "+k+" time="+(60-_left)+" cop="+Opponent.Position);
        }
        for(int s=-1;s<=1;s+=2){
            StartRound(1);
            Selected.ResetAt(new Vector3(10.82f,7.95f,38.65f));
            Opponent.ResetAt(new Vector3(s<0?7.55f:14.25f,4.56f,38.42f));
            Selected.Ignore(Opponent);_started=true;
            for(int k=0;k<420&&!_over;k++)Drive(Vector3.zero,false,false,false,Dt);
            Check(_caught&&Opponent.climbs>0,"police market wall "+s+" "+Opponent.Position);
        }
        for(int i=0;i<2;i++){
            _who=i; _follow=true;
            foreach(int rate in new[]{30,60,120}){
                _hz=rate;
                for(int s=-1;s<=1;s+=2){
                    Restart(0);Until(2.1f);var side=Vector3.right*s;
                    for(int k=0;k<rate*.1f;k++)Drive(side,true,false,false,Dt);
                    Check(Vector3.Dot(Selected.Velocity,side)>Selected.Speed*.78f,"90 turn "+i+" "+rate+" "+s);
                    Restart(0);Until(2.1f);
                    for(int k=0;k<rate*.23f;k++)Drive(side+Ahead,true,false,false,Dt);
                    Check(Vector3.Dot(Selected.Velocity.normalized,(side+Ahead).normalized)>.94f,"45 hold "+i+" "+rate+" "+s);
                }
                MarketDrill();Tick(true,true);
                for(int t=0;t<rate*1.06f;t++)Tick(false,true);
                Check(Selected.climbs==1,"9 sprint grip "+i+" "+rate);
            }
        }
        _follow=true;_who=0;_hz=60;Restart(0);
    }
}
