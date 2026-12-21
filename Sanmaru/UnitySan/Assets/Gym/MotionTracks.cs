using UnityEngine;

public sealed partial class RunnerMotor
{
    // Rise to contact, support the weight at the lip, then pull up or push off.
    int _state;
    bool _spentWall,_waitRelease,_diagonalCatch;
    public bool RunningWall=>_state==4;
    Vector3 _lip,_toward,_catch,_hang,_stand;
    float _wallAge,_stageAge,_anchorY,_riseDuration,_kickLock;
    public float wallNotice;
    public string wallMessage;
    public int climbs,kicks;
    public bool OnWall=>_state!=0;
    public bool Hanging=>_state==2;
    public string WallStatus=>_state==4?"벽 질주":_state==1?"벽 타는 중":_state==2?"매달리기":_state==3?"올라서는 중":wallNotice>0?wallMessage:"";
    public float Limit=>equalLaunch?2.55f:tuning.wall;
    void Feedback(string s,float t=.8f){wallMessage=s;wallNotice=t;}
    public System.Collections.Generic.HashSet<Collider> StoneTreads;
    Vector2 _gripRise;
    public System.Collections.Generic.HashSet<Collider> GripSurfaces;
    readonly Collider[] _nearLips=new Collider[32];

    // Work in the top plane of each nearby structural box, including pitched
    // roofs. A world-space bounding corner isn't necessarily a real edge.
    bool CatchDrop(Vector3 forward,bool hold){
        if(GripSurfaces==null||grounded||_waitRelease||_vertical>=-1f||
           (!_inJump&&!hold)||_buffer>0)return false;
        var up=Vector3.up;
        float reach=_bird?1.67f:1.76f;
        int count=Physics.OverlapSphereNonAlloc(Position+up*1.27f+forward*.45f,
            1.02f,_nearLips,Ground,QueryTriggerInteraction.Ignore);
        float best=float.PositiveInfinity;
        Vector3 lip=default,dir=default,land=default;
        Vector2 hands=default;
        float footY=0;
        for(int i=0;i<count;i++){
            if(!(_nearLips[i] is BoxCollider box)||!GripSurfaces.Contains(box))continue;
            var t=box.transform;var normal=t.up;
            if(normal.y<.72f)continue;
            var center=t.TransformPoint(box.center+up*(box.size.y*.5f));
            for(int axis=0;axis<2;axis++){
                var inward=axis==0?t.right:t.forward;
                float depth=(axis==0?box.size.x:box.size.z);
                var f=Vector3.ProjectOnPlane(inward,up);
                float span=f.magnitude*depth;
                if(span<.18f)continue;
                f.Normalize();
                if(Vector3.Dot(forward,f)<0)f=-f;
                float aim=Vector3.Dot(forward,f);
                if(aim<.58f||(_spring>0&&Vector3.Dot(f,_priorFace)>.25f))continue;
                float gap=Vector3.Dot(center-Position,f)-span*.5f;
                if(gap<Radius-.045f||gap>.80f*aim)continue;
                var edge=Position+f*gap;
                float rise=Vector3.Dot(center-edge,normal)/normal.y;
                if(rise<.72f||rise>reach+.075f)continue;
                edge.y+=rise;
                // Only a genuine front edge may stop a fall. The palms must be
                // unoccluded and both have actual support, even across a seam.
                var side=Vector3.Cross(up,f);
                Vector2 levels=default;
                bool safe=true;
                for(int k=0;k<2;k++){
                    var hand=edge+side*((k==0?-1:1)*(_bird?.209f:.238f));
                    float dy=Vector3.Dot(center-hand,normal)/normal.y;
                    levels[k]=dy;
                    if(rise+dy>reach+.09f){safe=false;break;}
                    hand.y+=dy;
                    if(Physics.Raycast(hand-f*gap+up*.025f,f,gap-.018f,Ground)||
                       !Physics.Raycast(hand+f*.054f+up*.12f,-up,out var palm,.22f,Ground)||
                       !GripSurfaces.Contains(palm.collider)||Mathf.Abs(palm.point.y-hand.y)>.071f){
                        safe=false;break;
                    }
                }
                if(!safe)continue;
                float distance=Mathf.Min(.62f,span*.5f);
                var landing=edge+f*distance;
                landing.y+=Vector3.Dot(center-landing,normal)/normal.y;
                if(!Physics.Raycast(landing+up*.15f,-up,out var floor,.25f,Ground)||
                   !GripSurfaces.Contains(floor.collider)||floor.normal.y<.72f||
                   Mathf.Abs(floor.point.y-landing.y)>.07f)continue;
                landing.y=floor.point.y+.025f;
                float score=gap+(1-aim)*.24f+Mathf.Abs(reach-rise)*.12f;
                if(score>=best||!Clear(landing)||!Clear(edge+up*.095f)||
                   !Clear((edge+landing)*.5f+up*.095f))continue;
                var feet=edge-f*.416f-up*reach;
                // Low stone walls take the hands while the feet are still near ground.
                if(Physics.Raycast(feet+up*reach,-up,out var ground,reach,Ground))
                    feet.y=ground.point.y+.02f;
                if(edge.y-feet.y<.71f||!Clear(feet))continue;
                best=score;lip=edge;dir=f;land=landing;hands=levels;footY=feet.y;
            }
        }
        if(float.IsInfinity(best))return false;
        _diagonalCatch=Vector3.Dot(forward,dir)<.82f;
        BeginGrip(lip,dir,land,true);
        _hang.y=footY;_gripRise=hands;
        return true;
    }
    // A stair side consists of separate stone treads. Sample each hand and
    // the capsule footprint independently. Never accept gaps or open metal stairs.
    bool CatchStair(RaycastHit hit,Vector3 f){
        if(!_inJump||_vertical< -1f||Mathf.Abs(Vector3.Dot(hit.transform.right,f))<.98f||
           (_spring>0&&Vector3.Dot(_priorFace,f)>.25f))return false;
        Vector3 edge=hit.point,up=Vector3.up,side=Vector3.Cross(up,f);
        edge.y=hit.collider.bounds.max.y;
        float top=edge.y,half=_bird?.209f:.238f;
        Vector2 hands=default;
        for(int i=0;i<2;i++){
            var s=side*(i==0?-1:1);
            if(!Physics.Raycast(edge+f*.075f+s*half+up*.34f,-up,out var palm,.65f,Ground)||
               !StoneTreads.Contains(palm.collider)||Mathf.Abs(palm.point.y-edge.y)>.215f)return false;
            hands[i]=palm.point.y-edge.y;
            if(!Physics.Raycast(edge+f*.62f+s*.254f+up*.34f,-up,out var foot,.65f,Ground)||
               !StoneTreads.Contains(foot.collider)||Mathf.Abs(foot.point.y-palm.point.y)>.21f)return false;
            top=Mathf.Max(top,Mathf.Max(foot.point.y,palm.point.y));
        }
        float reach=_bird?1.67f:1.76f;
        float apex=Position.y+Mathf.Pow(Mathf.Max(0,_vertical),2)/(2*Gravity);
        if(edge.y<_anchorY+1.1f||top>Mathf.Max(_anchorY+Limit,apex+reach+.10f))return false;
        var landing=edge+f*.62f;landing.y=top+.025f;
        var over=edge;over.y=top+.07f;
        if(!Clear(landing)||!Clear(over)||!Clear((landing+over)*.5f))return false;
        BeginGrip(edge,f,landing,false);
        _gripRise=hands;
        return true;
    }
    bool CatchFace(Vector3 forward)
    {
        if(_waitRelease||_vertical < -8.2f)return false;
        var u=Vector3.up;
        if(_inJump&&_awnings!=null)foreach(var _canopy in _awnings){
            if(!_canopy)continue;
            var b=_canopy.bounds;
            float lipHeight=b.max.y-Position.y;
            // The awning has no lower wall. Check the actual thin fascia at hand
            // height, then use the same landing and headroom tests as a full wall.
            if(lipHeight>.14f&&lipHeight<=(_bird?1.76f:1.84f)&&_anchorY<b.max.y-1f&&
               _canopy.Raycast(new Ray(Position+u*(lipHeight-.08f),forward),out var fascia,.90f)&&
               Vector3.Dot(-fascia.normal,forward)>.59f&&fascia.distance>Radius-.025f){
                Vector3 edgePoint=fascia.point;edgePoint.y=b.max.y;
                _diagonalCatch=Vector3.Dot(-fascia.normal,forward)<.82f;
                if(GripEdge(edgePoint,-fascia.normal,_canopy))return true;
            }
        }
        // The other wall still has to be aimed at. Only consider a small extra
        // hand reach while travelling towards the opposite face after a push.
        bool cross=_inJump&&_spring>0&&Vector3.Dot(forward,_priorFace)<-.55f&&Vector3.Dot(_velocity,_priorFace)<-1.8f;
        if(!Physics.Raycast(Position+u*.36f,forward,out var face,cross?.93f:_inJump?.78f:.67f,Ground) ||
            Mathf.Abs(face.normal.y)>.05f || Vector3.Dot(-face.normal,forward)<(cross?.56f:.63f))return false;
        // Check real support instead of requiring a painted climbing marker. Thin poles,
        // railings, boundary strips and individual stair risers cannot support the body.
        if(StoneTreads!=null&&StoneTreads.Contains(face.collider)){
            _diagonalCatch=Vector3.Dot(-face.normal,forward)<.82f;
            return CatchStair(face,-face.normal);
        }
        var size=face.collider.bounds.size;
        // Thin structural masonry can take a foot plant. Check wall breadth across
        // the contact, not thickness along the normal. Exclude rails and furniture.
        bool broad=size.x>=.77f&&size.z>=.77f&&size.y>=1.08f;
        if(!broad){
            if(size.y<2.28f||Mathf.Min(size.x,size.z)<.19f)return false;
            var tangent=Vector3.Cross(u,face.normal)*.38f;
            for(int s=-1;s<=1;s+=2){
                if(!Physics.Raycast(face.point+tangent*s+face.normal*.16f,-face.normal,out var sideHit,.23f,Ground)||
                    sideHit.collider!=face.collider)return false;
            }
        }
        var f=-face.normal;
        if(_spring>0&&Vector3.Dot(_priorFace,f)>.25f)return false;
        // A final jump can still catch a reachable ledge. Additional kicks need
        // a genuine opposite face, clear separation, and a rise since takeoff.
        if(_spring>=WallLimit&&(!cross||Vector3.Dot(face.point-_takeoff,f)<1.02f||Position.y<_takeoff.y+.22f))return false;
        float reach=_bird?1.67f:1.76f;
        float rise=Mathf.Max(0,_vertical);
        float apex=Position.y+rise*rise/(2*Gravity);
        float ceiling=Mathf.Max(_anchorY+Limit,apex+reach+(_inJump?(_bird?.82f:.48f):0));
        float topY=face.collider.bounds.max.y;
        if(topY+0.22f<=ceiling+.25f && Physics.Raycast(face.point+f*.16f+u*(topY+.27f-face.point.y),-u,out var cap,.32f,Ground))
            topY=Mathf.Max(topY,cap.point.y);
        if(topY-_anchorY<1.10f)return false;
        _diagonalCatch=Vector3.Dot(f,forward)<.82f;
        if(topY>ceiling+(cross?.115f:.015f)){
            if(_spring>=WallLimit+1)return false;
            if(!_inJump||_vertical<-.8f)return false;
            // One bounded ascent per contact, even on a wall with no reachable lip.
            _gripRise=default;_catch=Position;_toward=f;_hang=face.point-f*.40f;
            _hang.y=Mathf.Min(Position.y+1.85f,ceiling-reach);
            if(_hang.y<Position.y+.12f)return false;
            _riseDuration=Mathf.Clamp(.18f+(_hang.y-Position.y)*.19f,.22f,.54f);
            _state=4;_wallAge=_stageAge=0;_spentWall=_waitRelease=true;
            _jumpPress=_vaultPress=_vertical=_grace=_boost=_lean=0;
            _velocity=Vector3.zero;_inJump=_hard=_stopping=_turning=grounded=false;
            _body.stepOffset=0;yaw=Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
            return true;
        }
        Vector3 high=face.point+f*.11f;high.y=topY+.16f;
        if(!Physics.Raycast(high,-u,out var top,.35f,Ground)||top.normal.y<.98f)return false;
        return GripEdge(top.point-f*.11f,f,top.collider);
    }
    bool GripEdge(Vector3 edge,Vector3 f,Collider surface,bool drop=false){
        var u=Vector3.up;
        for(int i=-1;i<=1;i+=2){
            var test=edge+f*.61f+u*.16f+Vector3.Cross(u,f)*.34f*i;
            if(!Physics.Raycast(test,-u,out var check,.30f,Ground)||check.collider!=surface)return false;
        }
        Vector3 landing=edge+f*.62f+u*.025f;
        if(!Clear(landing)||!Clear(edge+u*.08f))return false;
        BeginGrip(edge,f,landing,drop);
        return true;
    }
    void BeginGrip(Vector3 edge,Vector3 f,Vector3 landing,bool drop){
        _gripRise=default;
        _ticAge=0;_lip=edge;_catch=Position;_toward=f;_stand=landing;
        _hang=edge-f*.416f;
        _hang.y=drop?edge.y-(_bird?1.67f:1.76f):Mathf.Max(_anchorY+.12f,Mathf.Max(Position.y-.16f,edge.y-(_bird?1.67f:1.76f)));
        _riseDuration=Mathf.Clamp(.125f+(_hang.y-Position.y)/4.5f,.09f,.49f);
        _state=1;_stageAge=_wallAge=0;_spentWall=true;
        _jumpPress=_vaultPress=_vertical=_grace=_boost=_lean=0;
        _velocity=Vector3.zero;_inJump=_hard=_stopping=_turning=grounded=false;
        _body.stepOffset=0;
        yaw=Mathf.Atan2(f.x,f.z)*Mathf.Rad2Deg;
    }
    void ReleaseWall(float side,bool launch)
    {
        _state=0;
        Vector3 away=(Vector3.Cross(Vector3.up,_toward)*side*1.3f-_toward*(Mathf.Abs(side)>.4f?.46f:1)).normalized;
        _velocity=away*(launch?RunSpeed*.92f:1.1f);
        BeginFlight(launch?1.38f:0);
        _kickLock=launch?(Mathf.Abs(side)<.32f?.126f:.23f):.095f;
        if(launch){_spentWall=_waitRelease=false;_priorFace=_toward;_spring++;kicks++;yaw=Mathf.Atan2(away.x,away.z)*Mathf.Rad2Deg;}
        Feedback(launch?"벽차기":"손 놓기");
    }
    void WallStep(Vector3 input,bool hold,bool press,float dt)
    {
        _stageAge+=dt;_wallAge+=dt;
        float side=Vector3.Dot(input,Vector3.Cross(Vector3.up,_toward));
        float along=Vector3.Dot(input,_toward);
        if(_state!=3 && along<-.55f){ReleaseWall(side,hold||press);return;}
        Vector3 target=_hang;
        if(Mathf.Abs(side)<.48f)_diagonalCatch=false;
        if(_state==4){
            if(!hold){ReleaseWall(0,false);return;}
            if(!_diagonalCatch && Mathf.Abs(side)>.60f){ReleaseWall(Mathf.Sign(side),true);return;}
            float t=Mathf.Clamp01(_stageAge/_riseDuration);
            target=Vector3.Lerp(_catch,_hang,1-(1-t)*(1-t));
            _lip=target+_toward*.40f+Vector3.up*1.64f;
            if(_stageAge>=_riseDuration+.19f){ReleaseWall(0,false);Feedback("반대 벽 쪽으로 방향 전환");return;}
        }else if(_state==1){
            float t=Mathf.Clamp01(_stageAge/_riseDuration);
            target=Vector3.Lerp(_catch,_hang,1-(1-t)*(1-t));
            if(t>=1){_state=2;_stageAge=0;}
        }else if(_state==2){
            if(!_diagonalCatch&&(hold||press)&&Mathf.Abs(side)>.60f && _stageAge>.045f){ReleaseWall(Mathf.Sign(side),true);return;}
            if(!hold && Mathf.Abs(side)>.5f){Shimmy(side,dt);target=_hang;}
            if(!hold && _stageAge>(shifts>0?2.2f:.91f)){ReleaseWall(0,false);return;}
            if((hold&&_stageAge>.178f)||press){_state=3;_stageAge=0;}
        }else{
            // Finish the upward translation before crossing the wall plane.
            float t=Mathf.Clamp01(_stageAge/.32f);
            target=Vector3.Lerp(_hang,_stand,Mathf.SmoothStep(0,1,(t-.55f)/.45f));
            target.y=Mathf.Lerp(_hang.y,_stand.y+.08f,Mathf.SmoothStep(0,1,t/.58f))-.08f*Mathf.SmoothStep(0,1,(t-.78f)/.22f);
            if(t>=1){
                _body.Move(_stand-Position-Vector3.up*.06f);
                if(Position.y<_stand.y-.14f||Vector3.Dot(Position-_lip,_toward)<Mathf.Min(.2f,Vector3.Dot(_stand-_lip,_toward)*.6f)){ReleaseWall(0,false);return;}
                _state=0;_vertical=0;grounded=_body.isGrounded;climbs++;
                _velocity=_toward*(along>.12f?RunSpeed*.52f:0);_grace=.09f;
                Feedback("벽타기 성공",.52f);return;
            }
        }
        var flags=_body.Move(target-Position);
        if((flags&CollisionFlags.Above)!=0 || (target-Position).magnitude>.22f)ReleaseWall(0,false);
    }
}
