using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

// Library keys exported by Motion/Extract.py. The controller owns world travel.
// Both skins use the same joint names, with different segment lengths and hip heights.
public sealed class MotionBank {
    public sealed class Take {
        public readonly Vector3[] root;
        public readonly Quaternion[,] pose;
        public Take(BinaryReader reader,int joints){
            int count=reader.ReadInt32();
            root=new Vector3[count];pose=new Quaternion[count,joints];
            for(int t=0;t<count;t++){
                root[t]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                for(int j=0;j<joints;j++)
                    pose[t,j]=new Quaternion(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            }
        }
    }
    public readonly Take slide,step;
    readonly Dictionary<string,int> _joint=new Dictionary<string,int>();
    static MotionBank _shared;
    public static MotionBank Shared=>_shared??(_shared=new MotionBank());
    MotionBank(){
        using(var reader=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("ChaseMotion").bytes))){
            if(reader.ReadInt32()!=3301)throw new InvalidDataException("Wrong motion version");
            int n=reader.ReadInt32();
            for(int j=0;j<n;j++)_joint.Add(reader.ReadString(),j);
            slide=new Take(reader,n);step=new Take(reader,n);
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException("Motion length");
            Debug.Log("V34 MOTION keys "+slide.root.Length+" + "+step.root.Length+" joints "+n);
        }
    }
    public int Index(string name,bool mirrored){
        if(mirrored){
            if(name.StartsWith("Left"))name="Right"+name.Substring(4);
            else if(name.StartsWith("Right"))name="Left"+name.Substring(5);
        }
        return _joint[name];
    }
}
