using UnityEngine;

public partial class ParkourLab
{
    // These anchors only draw instructions, never count hits.
    static readonly Vector3 LineB = new Vector3(4.58f,.03f,-10.74f);
    static readonly Vector3 FootB = new Vector3(6.02f,1.16f,-11.61f);
    static readonly Vector3 LipB = new Vector3(8.55f,2.88f,-8.03f);
    static readonly Vector3 TakeB = new Vector3(10.02f,2.88f,-6.26f);
    static readonly Vector3 DeckB = new Vector3(15.23f,1.74f,-6.24f);
    static readonly Vector3 StartC = new Vector3(8.68f,0,.51f);
    static readonly Vector3 LineC = new Vector3(8.72f,.02f,1.49f);
    static readonly Vector3 CartC = new Vector3(8.72f,1.51f,4.02f);
    static readonly Vector3 LipC = new Vector3(8.68f,3.57f,5.55f);
    static readonly Vector3 TopC = new Vector3(8.68f,3.57f,6.64f);

    void MapAnchor(Vector3 p,float dx,float dy,string title,bool active){
        var at=RoutePoint(p);float x=at.x+dx,y=at.y+dy;
        var tint=active?Gold:Light;
        int n=Mathf.CeilToInt(new Vector2(dx,dy).magnitude/2);
        for(int i=0;i<n;i++){
            float t=(float)i/n;
            Panel(at.x+dx*t-2,at.y+dy*t-2,4,4,Navy,1);
        }
        Panel(at.x-8,at.y-8,16,16,Navy,8);
        Panel(at.x-5,at.y-5,10,10,tint,5);
        Panel(x-103,y-21,206,42,Navy,10);
        if(active)Panel(x-101,y-19,202,38,Gold,8);
        Text(x-101,y-19,202,38,title,16,active?TextInk:Light,true,TextAnchor.MiddleCenter);
    }
    void Map353(){
        if(Event.current.type!=EventType.Repaint)return;
        bool b=_drill==1;
        if(b){
            Trace352(YardStart,LineB);Trace352(LineB,FootB);Trace352(FootB,LipB);
            Trace352(LipB,TakeB);Trace352(TakeB,DeckB);
            MapAnchor(LineB,-69,-88,"주황 선   Space 유지",_step==0);
            MapAnchor(FootB,51,65,"오른벽 디딜 때   A",_step==0);
            MapAnchor(LipB,-149,-102,"1   왼쪽 맞은벽 잡기",_step==0);
            MapAnchor(TakeB,77,-109,"끝에서   Space",_step==1);
            MapAnchor(DeckB,32,82,"2   하역대 착지",_step==1);
        }else{
            Trace352(StartC,LineC);Trace352(LineC,CartC);Trace352(CartC,LipC);Trace352(LipC,TopC);
            MapAnchor(LineC,-192,-20,"주황 선   Space 유지",_step==0);
            MapAnchor(CartC,199,28,"1   원단 수레 오르기",_step==0&&!_overCart);
            MapAnchor(LipC,-208,17,"다시   Space 유지",_step==1||_overCart);
            MapAnchor(TopC,186,-21,"2   청록 천막 착지",_step==1||_overCart);
        }
        var a=RoutePoint(Selected.Position);
        float px=Mathf.Clamp(a.x,20,W-20),py=Mathf.Clamp(a.y,26,H-30);
        Panel(px-10,py-10,20,20,Navy,10);Panel(px-7,py-7,14,14,Mint,7);
        float lx=px+(b?-122:22);float ly=py-15;
        Panel(lx,ly,100,30,Navy,8);Text(lx,ly,100,30,Mathf.Abs(px-a.x)+Mathf.Abs(py-a.y)>1?"지도 밖":"내 위치",15,Mint,true,TextAnchor.MiddleCenter);
        Panel(24,24,526,52,Navy,12);
        Text(24,24,526,52,b?"2번 코스    /    오른벽에서 맞은벽으로       M  돌아가기":"3번 코스    /    원단 수레에서 천막까지       M  돌아가기",18,Light,true,TextAnchor.MiddleCenter);
        Panel(W/2-409,H-81,818,50,Navy,12);
        string tip=b?"오른벽을 발로 차고 왼쪽 높은 턱에 올라서세요. 그 위에서 뛰어야 하역대가 인정돼요.":"수레 위에 올라선 뒤 다시 점프하세요. 수레 위를 넘어 곧장 천막을 잡아도 돼요.";
        Text(W/2-409,H-81,818,50,_attempt&&!_ended?"기록 측정 중    ·    M으로 복귀하거나 R로 다시 시작하세요":tip,17,Light,true,TextAnchor.MiddleCenter);
    }
    enum Cue353 { Wall, Kick, Catch, Up, Jump, Land, Cart, CartUp, Tent, MissB, MissDeck, MissC }
    Cue353 ReadCue(){
        var r=Selected;var p=r.Position;
        if(_drill==1){
            if(_step==0){
                // The low green deck can be grabbed directly without visiting the high ledge.
                if(p.x>11.85f||(p.x>6.4f&&p.y<.56f&&r.grounded)||
                   (r.OnWall&&p.x>6&&p.z> -9&&r.ticCount==0))return Cue353.MissB;
                if(r.OnWall&&p.z> -9)return Cue353.Up;
                if(r.Ticking&&r.TicAge<RunnerMotor.PushTime)return Cue353.Kick;
                if(r.ticCount>0&&!r.grounded)return Cue353.Catch;
                return Cue353.Wall;
            }
            if(p.y<2.5f&&(r.grounded||r.OnWall||r.jumpStart.y<2.6f))return Cue353.MissDeck;
            return r.grounded?Cue353.Jump:Cue353.Land;
        }
        if(p.z>8.35f||(r.grounded&&p.y<.55f&&p.z>2.95f))return Cue353.MissC;
        if(r.OnWall)return p.z<4.6f?Cue353.CartUp:Cue353.Tent;
        return _overCart||_step==1?Cue353.Tent:Cue353.Cart;
    }
    static readonly string[] Tips353={
        "첫 주황 선에서 Space 유지 → 오른벽을 딛는 순간 A 추가", "W와 Space를 누른 채 A를 더 눌러 왼쪽으로 벽차기",
        "W + A + Space를 유지해 왼쪽 높은 턱 잡기",
        "Space를 유지해 올라선 뒤 A를 떼고 W로 직진",
        "높은 벽 위 주황 선에서 Space를 다시 눌러 하역대로 점프",
        "W를 유지하고 낮은 청록 하역대 위에 착지",
        "첫 주황 선에서 Space를 길게 눌러 원단 수레 오르기",
        "Space를 유지해 수레에 올라선 뒤 손을 떼세요",
        "수레 위에서 Space를 다시 길게 눌러 청록 천막 잡기",
        "오른벽을 차고 왼쪽 높은 턱에 먼저 올라야 해요. R로 재시작",
        "높은 벽 위에서 점프해 하역대에 착지하세요. R로 재시작",
        "수레 위를 지나 천막을 잡아야 해요. R로 재시작"
    };
    string Tip353(Cue353 cue){
        if(cue==Cue353.Tent&&(Selected.OnWall||!Selected.grounded))
            return "Space를 계속 눌러 천막의 흰 턱을 잡고 올라서세요";
        return Tips353[(int)cue];
    }
    void Next353(Cue353 cue){
        if(_ended)return;
        var p=Selected.Position;
        string action=null,title=null;
        Vector3 target=LineB;
        switch(cue){
            case Cue353.Wall:
                if(p.x<2.94f){target=FootB;title="오른벽   발 디딜 곳";}
                else action="주황 선   Space 유지   →   벽에서 A";
                break;
            case Cue353.Kick:action="←   A 추가    ·    Space 유지";break;
            case Cue353.Catch:target=LipB;title="1    맞은벽 잡기";action="←   W + A + Space 유지";break;
            case Cue353.Up:action="1   맞은벽    ·    Space 유지";break;
            case Cue353.Jump:action="A 떼고 직진   ·   주황 선에서 Space";break;
            case Cue353.Land:target=DeckB;title="2    하역대 착지";break;
            case Cue353.Cart:
                if(!_attempt){target=CartC;title="1    원단 수레";}
                else action="주황 선   ·   Space 길게";break;
            case Cue353.CartUp:action="수레 위에 설 때까지 Space 유지";break;
            case Cue353.Tent:
                if(Selected.grounded)action="2    다시 Space 길게";
                else {target=LipC;title="2    천막 잡기";action="천막까지 Space 유지";}break;
            case Cue353.MissB:action=p.x>11.85f?"맞은벽을 건너뛰었어요   ·   R 재시작":"맞은벽을 먼저 잡으세요   ·   R";break;
            case Cue353.MissDeck:action="하역대 착지 실패    ·    R 재시작";break;
            default:action="수레와 천막 사이 이탈    ·    R 재시작";break;
        }
        if(title!=null&&action==null){
            var loc=view.WorldToViewportPoint(target);
            float x=loc.x*W,y=(1-loc.y)*H;
            if(loc.z>.35f&&x>100&&x<W-100&&y>163&&y<H-113)
                Pin352(x,y,title,true,Mathf.Clamp(y-143,24,91));
            else if(action==null)action=title;
        }
        if(action!=null){
            float x=W/2-202,y=92;
            Panel(x-2,y-2,408,43,Navy,11);
            Panel(x,y,404,39,Gold,9);
            Text(x,y,404,39,action,17,TextInk,true,TextAnchor.MiddleCenter);
        }
        if(!_attempt){
            float x=W/2-313,y=H-166;
            Panel(x,y,626,43,Navy,12);
            Text(x,y,626,43,_drill==1?"오른벽 차기   →   왼쪽 맞은벽 오르기   →   하역대       M   경로 지도":"원단 수레 오르기   →   다시 점프   →   청록 천막       M   경로 지도",17,Light,true,TextAnchor.MiddleCenter);
        }
    }
}
