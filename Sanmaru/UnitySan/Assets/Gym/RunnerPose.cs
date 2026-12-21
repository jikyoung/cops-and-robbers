using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class RunnerPose
{
    public readonly Transform model;
    readonly AnimationClip _walk,_run;
    readonly Transform[] _bones;
    readonly MotionBank _bank=MotionBank.Shared;
    readonly int[] _direct,_mirror;
    readonly float _hipScale;
    readonly Vector3[] _basePosition;
    readonly Quaternion[] _rest,_lo;
    readonly bool _bird;
    readonly List<int> _sole=new List<int>(),_palm=new List<int>(),_folded=new List<int>(),_heel=new List<int>();
    readonly Quaternion[] _shoes;
    readonly Quaternion[] _palmLocal=new Quaternion[2];
    readonly Vector3[] _points;
    readonly BoneWeight[] _weights;
    readonly Matrix4x4[] _bind;
    readonly Matrix4x4[] _world;
    readonly Vector3 _referenceHip;
    float _phase,_stride,_floatAmount,_runAmount,_elapsed,_landing;
    bool _wasAir;
    int _lead=55;
    Vector3 _hipLow;

    // Average opposite swing phases for shoulders and use the genuine relaxed leg bind pose.
    public static void SetNeutral(Transform model, SkinnedMeshRenderer skin)
    {
        var bones=skin.bones;
        var anim=model.GetComponent<Animation>();
        anim.enabled=false;
        var clip=anim.GetClip("Walking");
        clip.SampleAnimation(model.gameObject,.15f);
        var p=Array.ConvertAll(bones,b=>b.localPosition);
        var q=Array.ConvertAll(bones,b=>b.localRotation);
        clip.SampleAnimation(model.gameObject,.15f+.5f*clip.length);
        var bind=skin.sharedMesh.bindposes;
        for(int i=0;i<bones.Length;i++)
        {
            if(i==0 || i>=55)
            {
                int up=Array.IndexOf(bones,bones[i].parent);
                var local=(up<0?Matrix4x4.identity:bind[up])*bind[i].inverse;
                bones[i].localPosition=local.GetColumn(3);
                bones[i].localRotation=local.rotation;
            }
            else
            {
                bones[i].localPosition=Vector3.Lerp(p[i],bones[i].localPosition,.5f);
                bones[i].localRotation=Quaternion.Slerp(q[i],bones[i].localRotation,.5f);
            }
        }
    }
    public RunnerPose(Transform root,bool bird)
    {
        model=root;_bird=bird;
        var anim=root.GetComponent<Animation>();anim.enabled=false;
        _walk=anim.GetClip("Walking");_run=anim.GetClip("Running");
        var skin=model.Find(bird?"MagpieMesh":"Tiger").GetComponent<SkinnedMeshRenderer>();
        if(!bird)SetNeutral(model,skin);
        _bones=skin.bones;
        _shoes=new[]{Quaternion.Inverse(root.rotation)*_bones[57].rotation,Quaternion.Inverse(root.rotation)*_bones[62].rotation};
        // Derive the flat of each palm from its knuckles. Aiming along the
        // first child alone aligns the thumb on these rigs and tips the fingers up.
        for(int k=0;k<2;k++){
            var hand=_bones[k==0?10:34];
            string side=k==0?"Left":"Right";
            var middle=Array.Find(_bones,b=>b.name==side+"MiddleProximal");
            var index=Array.Find(_bones,b=>b.name==side+"IndexProximal");
            var little=Array.Find(_bones,b=>b.name==side+"LittleProximal");
            if(!middle||!index||!little){_palmLocal[k]=Quaternion.identity;continue;}
            var forward=middle.position-hand.position;
            var across=(little.position-index.position)*(k==0?-1:1);
            _palmLocal[k]=Quaternion.Inverse(Quaternion.LookRotation(forward,Vector3.Cross(forward,across)))*hand.rotation;
        }
        _direct=Array.ConvertAll(_bones,b=>_bank.Index(b.name,false));
        _mirror=Array.ConvertAll(_bones,b=>_bank.Index(b.name,true));
        _hipScale=_bones[0].localPosition.y/.54369593f;
        _basePosition=Array.ConvertAll(_bones,b=>b.localPosition);
        _rest=Array.ConvertAll(_bones,b=>b.localRotation);
        _lo=new Quaternion[_bones.Length];
        _referenceHip=new Vector3(-.001854898f,.543695927f,-.005564699f);
        var mesh=skin.sharedMesh;
        _points=mesh.vertices;_weights=mesh.boneWeights;
        _bind=mesh.bindposes;_world=new Matrix4x4[_bind.Length];
        for(int i=0;i<_points.Length;i++)
            {
                if(_points[i].y*root.localScale.y<.13f)_sole.Add(i);
                int bone=_weights[i].boneIndex0;
                if(bone==0||bone==60||bone==61)_folded.Add(i);
                if(bone>=62)_heel.Add(i);
                if(_weights[i].boneIndex0>=34&&_weights[i].boneIndex0<=54)_palm.Add(i);
            }
    }
    public void Reset()
    {
        _phase=_stride=_runAmount=_floatAmount=_elapsed=_landing=0;
        _wasAir=_traversing=false;
    }
    float SoleOffset(float origin)
    {
        for(int i=0;i<_bones.Length;i++)_world[i]=_bones[i].localToWorldMatrix*_bind[i];
        return Mathf.Clamp(origin+.012f-Lowest(_sole),-.095f,.084f);
    }
    float Lowest(List<int> group){
        float low=float.PositiveInfinity;
        foreach(int n in group)
        {
            var w=_weights[n];var p=_points[n];
            float y=_world[w.boneIndex0].MultiplyPoint3x4(p).y*w.weight0
                  + _world[w.boneIndex1].MultiplyPoint3x4(p).y*w.weight1
                  + _world[w.boneIndex2].MultiplyPoint3x4(p).y*w.weight2
                  + _world[w.boneIndex3].MultiplyPoint3x4(p).y*w.weight3;
            low=Mathf.Min(low,y);
        }
        return low;
    }
    public float HandError {get;private set;}
    void Aim(int joint,int end,Vector3 direction,float weight)
    {
        Transform root=_bones[joint];
        Quaternion delta=Quaternion.FromToRotation(_bones[end].position-root.position,direction);
        root.rotation=Quaternion.Slerp(Quaternion.identity,delta,weight)*root.rotation;
    }
    // Analytic two-bone solve, keeping original bone lengths.
    void Reach(int first,Vector3 goal,Vector3 pole,float weight)
    {
        Vector3 a=_bones[first].position,b=_bones[first+1].position,c=_bones[first+2].position;
        float ab=Vector3.Distance(a,b),bc=Vector3.Distance(b,c);
        Vector3 d=(goal-a).normalized;
        float distance=Mathf.Clamp((goal-a).magnitude,Mathf.Abs(ab-bc)+.002f,ab+bc-.002f);
        float along=(ab*ab-bc*bc+distance*distance)/(2*distance);
        Vector3 offset=Vector3.ProjectOnPlane(pole,d).normalized*Mathf.Sqrt(Mathf.Max(0,ab*ab-along*along));
        Aim(first,first+1,d*along+offset,weight);
        Aim(first+1,first+2,goal-_bones[first+1].position,weight);
    }
    static float Blend(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
    void Plant(float t,Vector3 grip,Vector3 start,Vector3 landing,float cut)
    {
        Vector3 f=model.forward,r=model.right,u=Vector3.up;
        var hips=_bones[0];
        float tuck=Blend(t/.36f)*Blend((1-t)/.34f);
        float press=Blend(t/.30f)*Blend((.81f-t)/.26f);
        float from=Vector3.Dot(start-grip,f);
        float to=Vector3.Dot(landing-grip,f);
        float along=t<.32f?Mathf.Lerp(from,-.43f,Blend(t/.32f)):
            t<.57f?Mathf.Lerp(-.43f,-.17f,(t-.32f)/.25f):Mathf.Lerp(-.17f,to,Blend((t-.57f)/.43f));
        float baseY=Mathf.Lerp(start.y,landing.y,t)+(_bird?.957f:.991f);
        float y=Mathf.Lerp(baseY,grip.y+(_bird?.248f:.365f),Blend(t/.33f)*Blend((1-t)/.38f));
        Vector3 center=grip+f*along+r*(_bird?.19f*tuck:0)+r*cut*Blend((t-.65f)/.35f);
        center.y=y;
        hips.position=Vector3.Lerp(hips.position,center,Blend(t/.095f)*Blend((1-t)/.115f));
        Aim(1,4,f*.94f+u*(_bird?.31f:.105f)-r*(_bird?.24f:0),press);
        Aim(4,5,u*.80f+f*.72f,tuck);
        HandError=0;
        for(int k=0;k<2;k++)
        {
            int arm=k==0?8:32,leg=k==0?55:60;
            float sign=k==0?-1:1;
            if(_bird && k==1)
            {
                Reach(arm,hips.position+r*.64f+u*.59f-f*.22f,r-f,tuck);
            }
            else
            {
                Vector3 wrist=grip+r*sign*(_bird?.17f:.32f)+u*(_bird?.031f:.064f);
                Reach(arm,wrist,r*sign-f*.55f,press);
                Aim(arm+2,arm+3,f*.84f-u*.55f,press);
                HandError=Mathf.Max(HandError,Vector3.Distance(wrist,_bones[arm+2].position));
            }
            Vector3 foot=_bird?r*(.558f+.115f*sign)-u*.038f+f*(sign*.31f+.035f):
                r*(sign*.122f)-u*.197f-f*(Mathf.Lerp(.374f,.018f,Blend((t-.325f)/.255f))+.038f*sign);
            Vector3 knee=_bird?f*.73f+u*.42f+r*.13f:f+r*(sign*.085f)+u*.1f;
            Reach(leg,hips.position+foot,knee,tuck);
            Aim(leg+2,leg+3,_bird?r*.31f+f*.7f-u*.23f:f*.91f-u*.38f,tuck);
        }
    }
    // Pull the upper body around two planted wrists, with staggered feet.
    public void Stagger(Vector3 p,float t){
        // Keep running through the impact with a short compression. No locked pose.
        float dip=Mathf.Sin(Mathf.PI*Mathf.Clamp01(t));
        var axis=model.right;
        _bones[1].rotation=Quaternion.AngleAxis(14*dip,axis)*_bones[1].rotation;
        _bones[4].rotation=Quaternion.AngleAxis(-8*dip,axis)*_bones[4].rotation;
        var down=Vector3.up*(.095f*dip);
        _bones[0].position-=down;
        for(int i=55;i<=60;i+=5){
            var foot=_bones[i+2];var q=foot.rotation;
            Reach(i,foot.position+down,_bones[i+1].position-_bones[i].position+model.forward*.16f,1);
            foot.rotation=q;
        }
    }
    public void LowPose(Vector3 p,float t,bool roll)
    {
        var hip=_bones[0];var u=Vector3.up;var f=model.forward;var r=model.right;
        if(!roll){Slide(p,t);return;}
        float w=Blend(t/.145f)*Blend((1-t)/.18f);
        hip.position=Vector3.Lerp(hip.position,p+u*.56f,w);
        Aim(1,4,u*.41f+f,w);
        Aim(4,5,f-u*.62f,w);
        for(int i=0;i<2;i++){
            int leg=i==0?55:60,arm=i==0?8:32;float s=i==0?-1:1;
            Reach(leg,p+r*(s*.166f)+u*.125f-f*.08f,u+f*.72f+r*s*.33f,w);
            Aim(leg+2,leg+3,f,w);
            Reach(arm,hip.position+f*.39f+r*s*.23f-u*.21f,r*s-u*.15f-f*.31f,w);
        }
        hip.rotation=Quaternion.AngleAxis(360*Blend((t-.06f)/.85f),r)*hip.rotation;
    }
    Vector3 Sample(MotionBank.Take take,float frame,float w,bool mirrored){
        frame=Mathf.Clamp(frame,0,take.root.Length-1);
        int a=(int)frame,b=Mathf.Min(a+1,take.root.Length-1);
        float f=frame-a;
        var map=mirrored?_mirror:_direct;
        for(int i=0;i<_bones.Length;i++){
            var bone=_bones[i];int j=map[i];
            var q=Quaternion.Slerp(take.pose[a,j],take.pose[b,j],f);
            if(mirrored)q=new Quaternion(q.x,-q.y,-q.z,q.w);
            bone.localRotation=Quaternion.Slerp(bone.localRotation,q,w);
        }
        return Vector3.Lerp(take.root[a],take.root[b],f);
    }
    void Slide(Vector3 p,float t){
        // Retain the recorded lead leg, palm sweep and rise. Compress the running strides at the ends.
        float w=Blend(t/.14f)*Blend((1-t)/.20f);
        float frame=t<.21f?Mathf.Lerp(1,10,t/.21f):t<.55f?Mathf.Lerp(10,22,(t-.21f)/.34f):Mathf.Lerp(22,41,(t-.55f)/.45f);
        var root=Sample(_bank.slide,frame,w,false);
        var hip=_bones[0];
        Vector3 local=new Vector3(root.x*.87f,root.y,-.005565f)*_hipScale;
        hip.localPosition=Vector3.Lerp(hip.localPosition,local,w);
        if(_bird){
            // Magpie has a single rigid hand weight. Its palm and curled finger axes differ
            // from those of the source skeleton. Flatten the hand before it takes weight.
            var source=Quaternion.LookRotation(new Vector3(-.08f,.99f,-.02f),new Vector3(-.61f,.027f,-.792f));
            var face=Quaternion.LookRotation(model.right-model.forward*.26f,Vector3.up);
            float open=Blend((t-.083f)/.126f)*Blend((.708f-t)/.132f);
            _bones[34].rotation=Quaternion.Slerp(_bones[34].rotation,face*Quaternion.Inverse(source),open);
        }
        float lift=SoleOffset(p.y-.019f)*w;
        // CharacterController floats by its skin width. Keep the recovering toe above the ground.
        lift=Mathf.Max(lift,p.y-.013f-Lowest(_sole));
        float settle=Blend((t-.135f)/.11f)*Blend((.665f-t)/.155f);
        if(settle>0){
            float sink=settle*Mathf.Clamp(Lowest(_folded)+lift-p.y+.002f,.018f,.176f);
            float trailing=Mathf.Clamp(Lowest(_heel)+lift-p.y+.010f,0,sink);
            float pad=Lowest(_palm)+lift-sink-p.y;
            hip.position-=Vector3.up*sink;
            // Keep the leading heel down as the hips carry the weight of the slide.
            for(int leg=55;leg<=60;leg+=5){
                var shoe=_bones[leg+2];var q=shoe.rotation;
                Reach(leg,shoe.position+Vector3.up*(leg==55?sink:sink-trailing),_bones[leg+1].position-_bones[leg].position,1);
                shoe.rotation=q;
            }
            var hand=_bones[34];var wrist=hand.rotation;
            // Extend the neck towards the exit. Do not rotate the torso and supporting shoulder.
            _bones[4].rotation=Quaternion.AngleAxis(-18*settle,model.right)*_bones[4].rotation;
            float correction=Mathf.Clamp(-.010f-pad,-.16f,.17f);
            Reach(32,hand.position+Vector3.up*correction,_bones[33].position-_bones[32].position,correction>0?1:settle);
            hand.rotation=wrist;
        }
        model.position+=Vector3.up*lift;
    }
    // Only the approach, single foot contact and push-off of Diagonal Wall Run are used.
    public void TicTac(Vector3 p,Vector3 normal,float age,Vector3 plant){
        bool right=Vector3.Dot(model.right,normal)<0;
        float w=Blend(age/.108f)*Blend((.53f-age)/.21f);
        float frame=age<.14f?Mathf.Lerp(2,11,age/.14f):Mathf.Lerp(11,24,(age-.14f)/.39f);
        Sample(_bank.step,frame,w,right);
        var hip=_bones[0];
        hip.localPosition=Vector3.Lerp(hip.localPosition,_basePosition[0],w);
        // Short planted interval. Fix the ankle in wall space and release it before travel.
        float pin=Blend((age-.003f)/.090f)*Blend((.245f-age)/.092f);
        if(pin>0){
            int leg=right?60:55;
            var target=plant+normal*(_bird?.154f:.188f);
            var q=_bones[leg+2].rotation;
            Vector3 bend=_bones[leg+1].position-_bones[leg].position;
            // Ease in position space to stop the toe sweeping the wall before the contact.
            var toe=_bones[leg+2].position;
            Reach(leg,Vector3.Lerp(toe,target,pin),bend+model.forward*(.12f*pin),1);
            var sole=Quaternion.LookRotation(Vector3.ProjectOnPlane(model.forward,normal).normalized+Vector3.up*.48f,normal)*_shoes[right?1:0];
            _bones[leg+2].rotation=Quaternion.Slerp(q,sole,pin);
        }
    }
    // Derive the grip cycle from actual travel along the ledge, including mirrored network frames.
    // A direction reversal retraces the same contacts. Neither posture nor IK moves the controller.
    const float GripSpan=.448f;
    Vector3 _reachOrigin,_lastEdge;
    float _gripPhase,_gripRest,_lastAge;
    bool _traversing;
    void UpdateGrips(Vector3 edge,bool hanging,float age,float dt){
        if(!hanging||!_traversing||age<_lastAge||(edge-_lastEdge).sqrMagnitude>.25f){
            _reachOrigin=_lastEdge=edge;_gripPhase=_gripRest=0;
        }
        _traversing=hanging;_lastAge=age;
        if(!hanging)return;
        float dx=Vector3.Dot(edge-_lastEdge,model.right);
        if(Mathf.Abs(dx)>.00005f){
            if(_gripRest>0){
                // A brief pause must not snap a half-settled reach back out.
                _gripPhase=Mathf.Lerp(_gripPhase,Mathf.Round(_gripPhase),Blend(_gripRest));
                _reachOrigin=_lastEdge-model.right*(_gripPhase*GripSpan);
            }
            _gripRest=0;
            _gripPhase=Mathf.Repeat(Vector3.Dot(edge-_reachOrigin,model.right)/GripSpan,1);
        }else{
            // On key-up finish placing the free hand, then bring the other hand under its shoulder.
            _gripRest=Mathf.Min(1,_gripRest+dt/.21f);
            if(_gripRest>=1){_gripPhase=0;_reachOrigin=edge;}
        }
        _lastEdge=edge;
    }
    void GripMotion(bool right,out float dx,out float arc,out float brace){
        float phase=_gripPhase;
        bool first=right==(phase<.5f);
        float settle=Blend((_gripRest-(first?0:.5f))*2);
        // Arms have non-overlapping flight intervals with a brief two-handed transfer.
        float swing=Blend((phase-(right?.03f:.53f))/.44f);
        dx=(swing-phase)*GripSpan*(1-settle);
        arc=Mathf.Sin(Mathf.PI*swing)*(1-settle)+Mathf.Sin(Mathf.PI*settle)*Mathf.Abs(swing-phase);
        float knee=Blend((phase-(right?.05f:.54f))/.41f);
        brace=(knee-phase)*GripSpan*(1-settle);
    }
    public void Wall(Vector3 edge,float age,float lift,bool hanging,float dt,Vector2 gripRise=default)
    {
        var u=Vector3.up;var f=model.forward;var r=model.right;
        float w=Blend(age/.09f)*Blend((1-lift)/.28f),t=Blend(lift/.63f);
        var hip=_bones[0];
        UpdateGrips(edge,hanging,age,dt);
        float transfer=Mathf.Sin(Mathf.PI*_gripPhase)*(1-Blend(_gripRest));
        float sway=-Mathf.Sin(2*Mathf.PI*_gripPhase)*(1-Blend(_gripRest));
        Vector3 basePose=model.position+u*(_bird?.91f:.96f)-f*.035f;
        // At a low wall the motor can catch near the jump apex. Let the pelvis
        // settle below the grip so the elbows carry weight instead of flaring sideways.
        float hangY=Mathf.Max(.84f,edge.y-(_bird?.592f:.646f));
        float settle=Blend(age/.155f)*(1-Blend(lift/.42f));
        if(edge.y>1.39f)
            basePose.y=Mathf.Lerp(basePose.y,Mathf.Clamp(hangY,basePose.y-.86f,basePose.y+.24f),settle);
        basePose+=r*(sway*.012f)+u*(transfer*.045f)+f*(settle*.107f+transfer*.044f);
        // Bring the shoulder girdle up to the higher tread rather than stretching the forearm.
        basePose.y+=Mathf.Max(0,Mathf.Max(gripRise.x,gripRise.y))*.88f*settle;
        Vector3 over=edge-u*.04f+u*.37f*Blend((lift-.26f)/.44f)-f*.235f;
        hip.position=Vector3.Lerp(hip.position,Vector3.Lerp(basePose,over,Blend((lift-.12f)/.46f)),w);
        Aim(1,4,u*(1-.68f*t)+f*(.32f+.60f*t)+r*(sway*.032f),w);
        Aim(4,5,u+f*.14f,w);
        HandError=0;
        for(int k=0;k<2;k++){
            float s=k==0?-1:1;
            int arm=k==0?8:32,leg=k==0?55:60;
            GripMotion(k==1,out float travel,out float arc,out float brace);
            Vector3 goal=edge+r*(s*(_bird?.209f:.238f)+travel)+u*(.033f+.061f*arc+(k==0?gripRise.x:gripRise.y))-f*(.021f+.044f*arc);
            Reach(arm,goal,r*s-f*.87f-u*.40f,w);
            var wrist=_bones[arm+2];
            var palm=Quaternion.LookRotation(f-u*(.105f+.26f*arc)+r*(travel*.51f-s*.075f),u);
            wrist.rotation=Quaternion.Slerp(wrist.rotation,palm*_palmLocal[k],w);
            HandError=Mathf.Max(HandError,Vector3.Distance(_bones[arm+2].position,goal));
            float pedal=.12f*Mathf.Sin(11*age)*Mathf.Clamp01(1-age*2.2f);
            Vector3 foot=hip.position+r*(s*.185f)+f*.243f-u*(k==0?.70f+pedal:.41f-pedal);
            foot+=r*(brace*.70f-sway*.012f)+u*(arc*.103f-transfer*.040f)-f*(arc*.082f+transfer*.044f+settle*.092f);
            foot=Vector3.Lerp(foot,edge+r*(s*.19f)+u*.115f+f*.17f,Blend((lift-(k==0?.54f:.34f))/.32f));
            Reach(leg,foot,r*s*.91f+f*.45f+u*.32f,w);
            Aim(leg+2,leg+3,f*.60f-u*(1-t),w);
        }
    }
    public void Render(Vector3 position,float yaw,float speed,bool grounded,float vertical,float vault,float dt,
        Vector3 grip,Vector3 start,Vector3 landing,float cut,float plant,float lean)
    {
        model.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));
        _elapsed+=dt;
        _stride=Mathf.MoveTowards(_stride,Mathf.Clamp01(speed/1.3f),dt*9);
        _runAmount=Mathf.MoveTowards(_runAmount,Mathf.InverseLerp(1.75f,3.65f,speed),dt*8);
        _floatAmount=Mathf.MoveTowards(_floatAmount,grounded?0:1,dt*8);
        bool leaving=!grounded && !_wasAir;
        if(grounded && _wasAir)_landing=.16f;
        _landing=Mathf.Max(0,_landing-dt);_wasAir=!grounded;
        float rate=Mathf.Lerp(speed/1.57f,Mathf.Clamp(speed/2.91f,1.22f,2.54f),_runAmount);
        _phase=Mathf.Repeat(_phase+dt*rate*_stride*(1-.82f*_floatAmount),1);
        if(_runAmount<1)
        {
            _walk.SampleAnimation(model.gameObject,_phase*_walk.length);
            _hipLow=_bones[0].localPosition;
            for(int i=0;i<_bones.Length;i++)_lo[i]=_bones[i].localRotation;
        }
        if(_runAmount>0)_run.SampleAnimation(model.gameObject,_phase*_run.length);
        Vector3 hip=Vector3.Lerp(_hipLow,_bones[0].localPosition,_runAmount)-_referenceHip;
        for(int i=0;i<_bones.Length;i++)
        {
            var bone=_bones[i];
            var q=_runAmount>=1?bone.localRotation:Quaternion.Slerp(_lo[i],bone.localRotation,_runAmount);
            bone.localRotation=Quaternion.Slerp(_rest[i],q,_stride);
            bone.localPosition=_basePosition[i];
        }
        _bones[0].localPosition+=hip*(_stride*(_bird?1.83f:1));
        if(vault>0){Plant(vault,grip,start,landing,cut);return;}
        float lift=_floatAmount*(.72f+.28f*Mathf.Clamp01(vertical*.3f));
        var right=model.right;
        void Bend(int index,float degrees)
        {
            var bone=_bones[index];
            bone.rotation=Quaternion.AngleAxis(degrees,right)*bone.rotation;
        }
        // A controlled tuck on the airborne leg, and a brief compression on contact.
        if(_floatAmount>0)
        {
            if(leaving)_lead=Vector3.Dot(_bones[56].position-_bones[61].position,model.forward)>0?55:60;
            int lead=_lead;
            int back=lead==55?60:55;
            Bend(lead,-23*lift);Bend(lead+1,26*lift);
            Bend(back+1,24*lift);Bend(1,6*lift);
        }
        if(_landing>0)
        {
            float t=Mathf.Sin(_landing*Mathf.PI/.16f);
            Bend(55,-12*t);Bend(56,21*t);Bend(60,-12*t);Bend(61,21*t);Bend(1,9*t);
        }
        if(grounded && plant>0){
            float hold=Mathf.SmoothStep(0,1,Mathf.Min(1,plant*1.7f));
            Bend(55,-23*hold);Bend(56,34*hold);
            Bend(60,-14*hold);Bend(61,34*hold);
            Bend(1,-12*hold);Bend(4,7*hold);
            Bend(8,23*hold);Bend(32,23*hold);
        }
        if(Mathf.Abs(lean)>.01f){
            _bones[1].rotation=Quaternion.AngleAxis(-lean*21,model.forward)*_bones[1].rotation;
            _bones[4].rotation=Quaternion.AngleAxis(lean*8,model.forward)*_bones[4].rotation;
        }
        Bend(2,Mathf.Sin(_elapsed*2.8f)*.72f*(1-_stride));
        if(grounded) model.position+=Vector3.up*SoleOffset(position.y);
        else model.position+=Vector3.up*.018f;
    }
}
