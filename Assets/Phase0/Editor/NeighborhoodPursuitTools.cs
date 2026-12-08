using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using CopsAndRobbers.Phase0;

public static partial class ChasePrototypeTools
{
    private const string PursuitScene = "Assets/Scenes/NeighborhoodPursuitV3.unity";
    private const string MarketSteps = "Assets/ChaseArt/NeighborhoodPursuitApproaches.asset";

    public static void BuildNeighborhoodPursuitMac()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PursuitScene) == null || MovementPlayground.HasArgument("-regenerate-neighborhood"))
            CreatePursuitDistrict();
        BuildSoloApp(PursuitScene, "NeighborhoodPursuitV3", "Doran - Neighborhood Pursuit", "com.jikyoung.copsandrobbers.neighborhoodv3");
    }

    public static void CreatePursuitDistrict()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/CompleteGameMvpV1.unity");
        var arena = Object.FindFirstObjectByType<ChaseArena>().transform;
        var floor = arena.Find("Floor");
        floor.position = new Vector3(70, floor.position.y, 10);
        floor.localScale = new Vector3(300, 1, 280);
        var oldEdges = arena.Find("Doran Village A-01/Blockout boundaries");
        if (oldEdges != null) Object.DestroyImmediate(oldEdges.gameObject);
        foreach (var previousEdge in arena.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Airborne boundary").ToArray())
            Object.DestroyImmediate(previousEdge.gameObject);

        var town = DoranGroup(arena, "도란동 · 주택가와 시장");
        var map = town.gameObject.AddComponent<PursuitNeighborhood>();
        var streets = DoranGroup(town, "버스길과 시장 골목");
        var paving = Finish("Dark trim");
        var cream = Finish("Chalk ivory");
        void Street(string name, float x, float z, float width, float depth)
        {
            Trim(streets, name, new Vector3(x, .031f, z), new Vector3(width,.052f,depth), paving);
            bool across = width > depth;
            float length = across ? width : depth;
            if (Mathf.Min(width,depth) < 9) return;
            for (float d=-length*.5f+5; d<length*.5f-2; d+=14)
                Trim(streets, "차선", new Vector3(x+(across?d:0),.068f,z+(across?0:d)), across?new Vector3(5,.025f,.22f):new Vector3(.22f,.025f,5), cream);
        }
        Street("남부 버스길",70,-76,286,12); Street("북문로",70,114,282,12);
        Street("시장 큰길",146,15,12,236); Street("동부 하역로",192,10,10,250);
        Street("놀이터길",5,-92,11,67); Street("학교 앞길",60,46,8,126);
        Street("시장 가로길",133,6,144,7); Street("시장 이면도로",132,61,142,7);
        for (int i=0;i<6;i++)
            Trim(streets,"횡단보도",new Vector3(146, .084f, -69+i*1.15f),new Vector3(9,.03f,.55f),cream);

        var homes=DoranGroup(town,"연립주택과 세탁마당");
        foreach (var lot in new (float x,float z,float w,float d,float h)[] {
            (-62,-107,18,28,15),(-17,-108,20,23,14),(28,-108,22,25,18),(66,-103,25,22,13),
            (105,-107,28,22,17),(156,-105,23,24,14),(204,-104,14,27,12),
            (-59,90,20,27,16),(-22,90,25,24,16),(21,88,22,25,13),(51,85,17,21,16),
            (-61,130,20,18,13),(-14,132,30,16,13),(32,132,25,18,16),(82,131,24,17,12),
            (201,-49,15,23,13),(202,32,14,22,14),(201,78,15,21,12)})
            PursuitBuilding(homes, "도란빌라",lot.x,lot.z,lot.w,lot.d,lot.h,false);
        var shops=DoranGroup(town,"새벽시장 · 점포와 옥상");
        string[] names={"반찬가게","방앗간","세탁소","만물상회","분식집","철물점"};
        var roofPoints=new Transform[8];
        var roofGroup=DoranGroup(town,"시장 옥상 접근로");
        var steps=Finish("Painted curb");
        for(int i=0;i<6;i++)
        {
            float x=85+5*i, z=-38+24*i;
            float h=new float[]{6.8f,8.2f,9.1f,9.4f,8.8f,7.7f}[i];
            var body=PursuitBuilding(shops,names[i],x,z,20,21.6f,h,true);
            roofPoints[i+1]=PursuitMarker(roofGroup,names[i]+" 옥상",new Vector3(x,h,z));
            if(i==0 || i==5)
            {
                float sign=i==0?-1:1;
                Vector3 foot=new Vector3(x,0,z+sign*29);
                Physics.SyncTransforms();
                SolidApproach(shops,names[i]+" 서비스 계단",foot,body,6.8f,steps,MarketSteps);
                for(int s=1;s<13;s++)
                    Trim(shops,"미끄럼 방지 단",new Vector3(x,h*s/13f+.035f,Mathf.Lerp(foot.z,z+sign*12.85f,s/13f)),new Vector3(6.5f,.065f,.18f),cream);
                roofPoints[i==0?0:7]=PursuitMarker(roofGroup,"계단 입구",foot);
            }
            PursuitBuilding(shops,names[(i+2)%6],165,-48+24*i,24,17,9+i%3,true);
        }
        PursuitBuilding(shops,"시장지구대",174,129,30,22,14,true);
        PursuitBuilding(shops,"생선가게",130,-34,12,24,10,true);
        PursuitBuilding(shops,"청과상회",132,32,13,25,12,true);
        PursuitBuilding(shops,"약국",130,86,14,17,13,true);

        var park=DoranGroup(town,"북문 쌈지공원과 공영주차장");
        Trim(park,"공원 잔디",new Vector3(62,.07f,91),new Vector3(19,.06f,27),Finish("Fence green"));
        foreach (var at in new[]{new Vector3(60,0,98),new Vector3(67,0,82),new Vector3(-51,0,-90),new Vector3(36,0,-65),new Vector3(152,0,-68),new Vector3(187,0,109),new Vector3(-52,0,70)})
        {
            GroundBox(park,"가로수",at+Vector3.up*3.4f,new Vector3(1.0f,6.8f,1.0f),Finish("Chestnut"));
            Trim(park,"나뭇잎",at+Vector3.up*8,new Vector3(5.6f,4.5f,5.2f),Finish("Fence green"));
            Trim(park,"나뭇잎",at+new Vector3(-1.2f,9,.5f),new Vector3(4.1f,3.2f,3.9f),Finish("Garden wall"));
        }
        foreach(var at in new[]{new Vector3(-29,0,-88),new Vector3(12,0,-91),new Vector3(67,0,-63),new Vector3(66,0,55), new Vector3(186,0,-38),new Vector3(185,0,-22),new Vector3(184,0,79),new Vector3(154,0,107),new Vector3(152,0,123)})
            AddParkedVehicle(park,at,Finish("Cloud blue"),Finish("Dark trim"),3.6f);
        foreach(var at in new[]{new Vector3(-50,0,-86),new Vector3(-35,0,-116),new Vector3(80,0,40),new Vector3(154,0,91),new Vector3(182,0,91)})
        {
            GroundBox(park,"골목 돌담",at+Vector3.up*2.25f,new Vector3(9,4.5f,.85f),Finish("Garden wall"));
            GroundBox(park,"담 모퉁이",at+new Vector3(4.1f,2.25f,1.8f),new Vector3(.85f,4.5f,4.4f),Finish("Garden wall"));
        }
        for(int i=0;i<3;i++)
        {
            var at=new Vector3(119+i*12,0,-68);
            GroundBox(park,"정류장 기둥",at+Vector3.up*3,new Vector3(.38f,6,.38f),Finish("Blue masonry"));
            Trim(park,"버스 정류장 차양",at+Vector3.up*6.3f,new Vector3(12,.45f,3.7f),Finish("Blue masonry"));
            GroundBox(park,"대기의자",at+Vector3.up*.9f,new Vector3(5,1.8f,1.5f),Finish("Chestnut"));
        }
        var edge=DoranGroup(town,"동네 끝");
        foreach(float x in new[]{-80f,220f}) AddBoundary(edge,new Vector3(x,45,10),new Vector3(1,90,280));
        foreach(float z in new[]{-130f,150f}) AddBoundary(edge,new Vector3(70,45,z),new Vector3(300,90,1));
        var rails=Finish("Garden wall");
        foreach(float x in new[]{-79.5f,219.5f}) GroundBox(edge,"외곽 가로담",new Vector3(x,2.5f,10),new Vector3(.8f,5,280),rails);
        foreach(float z in new[]{-129.5f,149.5f}) GroundBox(edge,"외곽 가로담",new Vector3(70,2.5f,z),new Vector3(300,5,.8f),rails);

        var anchors=DoranGroup(town,"미션과 순찰 기준점");
        Transform M(string label,float x,float z,float y=0)=>PursuitMarker(anchors,label,new Vector3(x,y,z));
        var home=M("세탁마당", -42,-100); var trophy=M("시장지구대 마당",172,99);
        var hunter=M("추격 경찰 출동",129,102); var search=M("시장 수색 출동",178,82);
        var west=new[]{M("주택 뒷길",-44,-76),M("놀이터",0,-10),M("빌라 북문",-42,61),
            M("주차장",-57,24),M("버스 환승로",67,-76),M("북문 공원",66,91),M("중앙 횡단로",73,28),M("시장 서문",122,100)};
        var east=new[]{M("시장 초소",171,107),M("하역장",190,77),M("시장 뒷문",153,68),M("중앙 시장길",146,29),
            M("남부 정류장",146,-70),M("상가 서편",119,10),M("약국 골목",146,94),M("시장 북문",133,114)};
        map.SetMap(home,trophy,hunter,search,M("유인용 통",-35,-96),west,east,
            new[]{M("빌라 입구",0,-17.8f),M("주택 옥상",-23,-17.8f,13),M("다리 서쪽",-23,-2,13),M("공장 지붕",-23,8,13),M("물탱크",-23,28,24.2f)},
            roofPoints,new[]{M("시장 서쪽 출구",147,98),M("동측 하역장 출구",192,92)});
        var slots=GameObject.Find("Player spawn slots").transform;
        for(int i=0;i<slots.childCount;i++)
            slots.GetChild(i).SetPositionAndRotation(home.position+new Vector3(i*3.5f,3.4f,0),Quaternion.Euler(0,48,0));
        Physics.SyncTransforms();
        if(!EditorSceneManager.SaveScene(scene,PursuitScene,true)) throw new System.InvalidOperationException("Could not save the neighborhood");
        AssetDatabase.SaveAssets();
        Debug.Log("NEIGHBORHOOD_V3 scene saved; bounds 300x280, six connected market roofs and sixteen patrol blocks");
    }

    private static Transform PursuitMarker(Transform parent,string name,Vector3 at)
    {
        var marker=DoranGroup(parent,name);
        marker.position=at;
        return marker;
    }

    private static BoxCollider PursuitBuilding(Transform group,string name,float x,float z,float width,float depth,float height,bool shop)
    {
        var walls=Finish(shop?"Clay coping":"Clay wall"); var cream=Finish("Chalk ivory");
        var glass=Finish("Dark trim"); var color=Finish(((int)x%3) switch {0=>"Fence green",1=>"Blue masonry",_=>"Ochre canvas"});
        var body=GroundBox(group,name,new Vector3(x,height*.5f,z),new Vector3(width,height,depth),walls);
        // Keep the coping above the slab to avoid flickering across the roof at a distance.
        Trim(group,"옥상 두겁",new Vector3(x,height-.13f,z),new Vector3(width+.36f,.36f,depth+.36f),cream);
        float face=z-depth*.5f;
        if (shop)
            Trim(group,"상점 앞 보도",new Vector3(x,.048f,face-1.5f),new Vector3(width,.065f,3f),Finish("Garden wall"));
        Trim(group,"현관",new Vector3(x,2.75f,face-.09f),new Vector3(3.4f,5.5f,.15f),glass);
        Trim(group,"손잡이",new Vector3(x+1f,2.1f,face-.19f),new Vector3(.17f,.9f,.14f),cream);
        for(float y=3.2f;y<height-1;y+=5)
        foreach(float side in new[]{-1f,1f})
        {
            var window=new Vector3(x+side*width*.31f,y,face-.12f);
            Trim(group,"창틀",window,new Vector3(width*.24f,2.6f,.18f),cream);
            Trim(group,"창유리",window+Vector3.back*.12f,new Vector3(width*.21f,2.23f,.1f),glass);
            Trim(group,"측면 창",new Vector3(x+width*.5f+.08f,y,z+side*depth*.23f),new Vector3(.16f,2.2f,3.3f),glass);
        }
        Trim(group,shop?"시장 천막":"현관 차양",new Vector3(x,shop?5.8f:5.9f,face-1.25f),
            new Vector3(shop?width*.92f:6,.32f,2.65f),color);
        if(shop)
        {
            for(float off=-width*.4f;off<width*.45f;off+=3.1f)
                Trim(group,"천막 줄무늬",new Vector3(x+off,5.98f,face-1.25f),new Vector3(.7f,.065f,2.6f),cream);
            Sign(group,name,new Vector3(x,6.7f,face-.24f),0,Mathf.Min(13,width*.75f),"Blue masonry");
        }
        else
        {
            Trim(group,"옥탑",new Vector3(x-width*.25f,height+1.5f,z+depth*.22f),new Vector3(4.5f,3,5),color);
            Trim(group,"발코니",new Vector3(x+width*.28f,height-4,face-.65f),new Vector3(width*.31f,.36f,1.8f),cream);
        }
        return body.GetComponent<BoxCollider>();
    }
}
