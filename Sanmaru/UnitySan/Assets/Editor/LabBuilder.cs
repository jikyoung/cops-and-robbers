using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

public static class LabBuilder
{
    const string Dir = "Assets/Gym/";
    const string ScenePath = Dir + "Training.unity";
    const string MagPath = Dir + "Magpie.prefab";
    const string TigerPath = "Assets/Alley/TigerPolice.prefab";
    static T Save<T>(T obj, string path) where T : UnityEngine.Object
    {
        var existing=AssetDatabase.LoadAssetAtPath<T>(Dir+path);
        if (!existing) { AssetDatabase.CreateAsset(obj,Dir+path); return obj; }
        EditorUtility.CopySerialized(obj,existing);
        EditorUtility.SetDirty(existing);
        UnityEngine.Object.DestroyImmediate(obj);
        return existing;
    }
    static GameObject Place(string path,string name)
    {
        var obj=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
        obj.name=name;
        return obj;
    }
    static void ImportMagpie()
    {
        var template=Place(TigerPath,"Magpie");
        PrefabUtility.UnpackPrefabInstance(template,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        var root=template.transform;
        var skin=root.Find("Tiger").GetComponent<SkinnedMeshRenderer>();
        var rig=skin.bones;
        RunnerPose.SetNeutral(root,skin);
        UnityEngine.Object.DestroyImmediate(root.Find("Yoke").gameObject);
        skin.gameObject.name="MagpieMesh";
        root.localScale=Vector3.one;
        using(var reader=new BinaryReader(File.OpenRead("../Source/Magpie.bin")))
        {
            int Int() => reader.ReadInt32();
            float Float() => reader.ReadSingle();
            Vector3 Point() => new Vector3(Float(),Float(),Float());
            int pivots=Int();
            for(int i=0; i<pivots; i++)
            {
                int id=Int();
                rig[id].position=Point();
            }
            int count=Int();
            Mesh mesh=new Mesh {name="Magpie",indexFormat=IndexFormat.UInt32};
            var xyz=new Vector3[count];var norms=new Vector3[count];var uv=new Vector2[count];
            for(int i=0;i<count;i++)xyz[i]=Point();
            for(int i=0;i<count;i++)norms[i]=Point();
            for(int i=0;i<count;i++)uv[i]=new Vector2(Float(),Float());
            var b=reader.ReadBytes(count*4);
            var weights=new BoneWeight[count];
            for(int i=0;i<count;i++)
                weights[i]=new BoneWeight{boneIndex0=b[i*4],boneIndex1=b[i*4+1],boneIndex2=b[i*4+2],boneIndex3=b[i*4+3],
                    weight0=Float(),weight1=Float(),weight2=Float(),weight3=Float()};
            var faces=new int[Int()];
            for(int i=0;i<faces.Length;i++)faces[i]=Int();
            mesh.vertices=xyz;mesh.normals=norms;mesh.uv=uv;
            mesh.boneWeights=weights;
            mesh.bindposes=Array.ConvertAll(rig,t=>t.worldToLocalMatrix*root.localToWorldMatrix);
            mesh.triangles=faces;mesh.RecalculateBounds();
            if(faces.Length!=300000 || reader.BaseStream.Position!=reader.BaseStream.Length) throw new Exception("Magpie data mismatch");
            skin.sharedMesh=Save(mesh,"Magpie.asset");
            skin.localBounds=new Bounds(Vector3.zero,Vector3.one*4f);
            Debug.Log("Fitted Magpie: "+count+" vertices, "+faces.Length/3+" triangles, "+pivots+" anatomical pivots.");
        }
        var tex=(TextureImporter)AssetImporter.GetAtPath(Dir+"Magpie.png");
        tex.mipmapEnabled=true;tex.sRGBTexture=true;tex.maxTextureSize=2048;tex.anisoLevel=4;
        tex.textureCompression=TextureImporterCompression.Uncompressed;
        tex.SaveAndReimport();
        var mat=new Material(skin.sharedMaterial){name="Magpie",mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Magpie.png")};
        skin.sharedMaterial=Save(mat,"Magpie.mat");
        PrefabUtility.SaveAsPrefabAsset(template,MagPath);
        UnityEngine.Object.DestroyImmediate(template);
    }
    static void Bake()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        if(!File.Exists(MagPath))ImportMagpie();
        var a=Place(TigerPath,"Tiger Police");
        var b=Place(MagPath,"Magpie");
        a.transform.position=new Vector3(-1.12f,.02f,0);
        b.transform.position=new Vector3(1.12f,.02f,0);
        var paint=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Court.shader")){name="Ground paint"},"Court.mat");
        var court=new CourtKit();
        var mesh=Save(court.Create(),"Training.asset");
        var park=court.Root;
        park.AddComponent<MeshFilter>().sharedMesh=mesh;
        park.AddComponent<MeshRenderer>().sharedMaterial=paint;
        var sun=new GameObject("Sun").AddComponent<Light>();
        sun.type=LightType.Directional;sun.color=new Color(1,.936f,.846f);
        sun.transform.rotation=Quaternion.LookRotation(new Vector3(8,-15,6));
        sun.intensity=1.04f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.68f;
        sun.shadowBias=.02f;sun.shadowNormalBias=.155f;
        RenderSettings.sun=sun;
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.72f,.765f,.86f);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
        RenderSettings.fogColor=new Color(.985f,.89f,.771f);
        RenderSettings.fogStartDistance=26;RenderSettings.fogEndDistance=110;
        var view=new GameObject("Chase").AddComponent<Camera>();
        view.clearFlags=CameraClearFlags.Skybox;
        RenderSettings.skybox=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Vista.shader")),"Vista.mat");
        view.backgroundColor=new Color(.50f,.776f,.91f);
        view.transform.position=new Vector3(.8f,2.58f,-4.41f);
        view.transform.LookAt(new Vector3(.8f,1.16f,1.38f));
        view.nearClipPlane=.048f;view.farClipPlane=190;view.tag="MainCamera";view.fieldOfView=54;
        var lab=new GameObject("Sanmaru Villa").AddComponent<ParkourLab>();
        lab.signPaint=Save(new Material(AssetDatabase.LoadAssetAtPath<Shader>(Dir+"Sign.shader")),"Sign.mat");
        lab.shutter=park.transform.Find("셔터 통과 판정").GetComponent<Collider>();
        lab.canopy=park.transform.Find("청록 차양").GetComponent<Collider>();
        lab.tailorAwning=park.transform.Find("재봉소 천막").GetComponent<Collider>();
        var rail=new CourtKit();var lane=rail.Root;lane.name="틱택 연습 골목";
        lane.AddComponent<MeshFilter>().sharedMesh=Save(rail.Create(true),"RunLine.asset");
        lane.AddComponent<MeshRenderer>().sharedMaterial=paint;
        lane.SetActive(false);lab.runLane=lane;
        lab.view=view; lab.tiger=a.transform; lab.magpie=b.transform;
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        AssetDatabase.SaveAssets();
        if(!EditorSceneManager.SaveScene(scene,ScenePath))throw new Exception("Failed to save scene");
    }

    [MenuItem("Training/Bake new layout and build")]
    public static void Rebuild() { Bake(); Build(); }

    [MenuItem("Training/Build Mac app")]
    public static void Build()
    {
        if (!File.Exists(ScenePath)) Bake();
        PlayerSettings.companyName="Villa Studio";
        PlayerSettings.productName="Sanmaru370";PlayerSettings.bundleVersion="3.7.0";
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"games.villa.sanmaru370");
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        // Use screen points in a macOS window, so a maximized 2x desktop
        // does not also rasterize the control panel at 4K.
        PlayerSettings.macRetinaSupport=false;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{ScenePath},locationPathName=Path.GetFullPath("../Sanmaru370.app"),
            target=BuildTarget.StandaloneOSX, options=BuildOptions.CleanBuildCache
        });
        Debug.Log("ParkourLab "+report.summary.result+" errors="+report.summary.totalErrors+" bytes="+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors>0)throw new Exception("Build failed");
    }
}
