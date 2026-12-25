using UnityEngine;
using System.Collections.Generic;

namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly {
    bool stonePhysics=true;
    int nearCount,staticCount,stepHits;
    PhysicsMaterial trackFriction;
    Transform stoneRoot;
    float lastFoot=-10;
    sealed class Chip {
        public Patch patch;
        public int side,nearIndex,midIndex;
        public Vector3 home,pos,dimensions;
        public Quaternion rot=Quaternion.identity;
        public Vector3[] shape,coarse;
        public BoxCollider fixedBox;
        public Rigidbody active;
        public bool hit;
    }
    readonly List<Chip> stones=new List<Chip>();
    readonly Stack<Rigidbody> available=new Stack<Rigidbody>();
    static Vector3[] LocalShape(Vector3[] verts,int first,int count,Vector3 pivot){
        var local=new Vector3[count];
        for(int i=0;i<count;i++)local[i]=verts[first+i]-pivot;
        return local;
    }
    BoxCollider MakeBox(string label){
        var go=new GameObject(label);
        go.transform.SetParent(stoneRoot,false);
        go.SetActive(false);
        var box=go.AddComponent<BoxCollider>();
        box.sharedMaterial=trackFriction;box.contactOffset=.001f;
        return box;
    }
    void BuildStonePhysics(List<Vector4>[] chips){
        stoneRoot=new GameObject("SouthTrack physics").transform;
        stoneRoot.SetParent(site.transform,false);
        trackFriction=site.Keep(new PhysicsMaterial("Dry gravel estimate"){
            staticFriction=.86f,dynamicFriction=.67f,bounciness=.03f
        });
        for(int i=0;i<patches.Length;i++){
            var p=patches[i];
            var floor=new GameObject("Gravel bed "+i);
            floor.transform.SetParent(stoneRoot,false);
            p.foundation=floor.AddComponent<MeshCollider>();
            p.foundation.sharedMesh=p.bed;p.foundation.sharedMaterial=trackFriction;
            p.foundation.contactOffset=.001f;
            p.nearPoints=p.close.vertices;
            if(p.mid)p.midPoints=p.mid.vertices;
            // Two stones per metre on each half, biased towards foot contact and large chips.
            var best=new int[10];
            for(int k=0;k<10;k++)best[k]=-1;
            for(int j=0;j<chips[i].Count;j++){
                var r=chips[i][j];int k=Mathf.Clamp((int)r.x-(i/2)*5,0,4)*2+(Mathf.Abs(r.y)<.32f?0:1);
                if(best[k]<0||r.z>chips[i][best[k]].z)best[k]=j;
            }
            int mid=0;
            for(int j=0;j<chips[i].Count;j++){
                var r=chips[i][j];int at=r.z>=.026f?mid:-1;if(at>=0)mid+=12;
                if(System.Array.IndexOf(best,j)<0)continue;
                float scale=r.z*(1.07f+.6f*Mathf.Abs(Mathf.Sin(r.x*76)));
                Vector3 pos=TrackPoint(r.x,r.y)+Vector3.up*(scale*.26f);
                bool overlaps=false;
                foreach(var other in stones)if((other.home-pos).sqrMagnitude<.01f){overlaps=true;break;}
                if(overlaps)continue;
                var chip=new Chip{patch=p,side=i%2,home=pos,pos=pos,nearIndex=j*18,midIndex=at,
                    dimensions=new Vector3(1.45f,.52f,1.06f)*scale,
                    shape=LocalShape(p.nearPoints,j*18,18,pos),
                    coarse=at<0?null:LocalShape(p.midPoints,at,12,pos),
                    fixedBox=MakeBox("Fixed chip")};
                chip.fixedBox.size=chip.dimensions;
                stones.Add(chip);
            }
        }
        Debug.Log($"Stone LOD ready: {stones.Count} candidates, 40 bed colliders");
    }
    void Activate(Chip c){
        c.fixedBox.gameObject.SetActive(false);
        Rigidbody rb;
        if(available.Count>0)rb=available.Pop();
        else{
            rb=MakeBox("Loose gravel").gameObject.AddComponent<Rigidbody>();
            rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            rb.linearDamping=.48f;rb.angularDamping=3.2f;
            rb.maxDepenetrationVelocity=.7f;
        }
        rb.transform.SetPositionAndRotation(c.pos,c.rot);
        rb.GetComponent<BoxCollider>().size=c.dimensions;
        rb.mass=1550f*c.dimensions.x*c.dimensions.y*c.dimensions.z;
        rb.gameObject.SetActive(true);
        rb.position=c.pos;rb.rotation=c.rot;
        rb.linearVelocity=Vector3.zero;rb.angularVelocity=Vector3.zero;
        rb.ResetInertiaTensor();
        c.active=rb;
    }
    // Move the existing triangles in their original batch. No second copy at the old pose.
    static void Capture(Chip c){
        var rb=c.active;
        if(c.pos==rb.position && c.rot==rb.rotation)return;
        c.pos=rb.position;c.rot=rb.rotation;
        for(int j=0;j<18;j++)c.patch.nearPoints[c.nearIndex+j]=c.pos+c.rot*c.shape[j];
        if(c.coarse!=null)for(int j=0;j<12;j++)c.patch.midPoints[c.midIndex+j]=c.pos+c.rot*c.coarse[j];
        c.patch.dirty=true;
    }
    static void UploadChips(Patch p){
        p.close.vertices=p.nearPoints;p.close.RecalculateBounds();
        if(p.mid){p.mid.vertices=p.midPoints;p.mid.RecalculateBounds();}
        p.dirty=false;
    }
    void Release(Chip c){
        Capture(c);
        c.active.gameObject.SetActive(false);
        available.Push(c.active);c.active=null;
    }
    void FixedUpdate(){
        if(!stoneRoot)return;
        bool enabledHere=stonePhysics&&gravel!=0&&!site.MapOn;
        for(int i=0;i<40;i++){
            bool on=enabledHere&&(gravel==1||i%2==0);
            if(patches[i].foundation.enabled!=on)patches[i].foundation.enabled=on;
        }
        Vector3 eye=transform.position;
        Vector3 focus=eye-Vector3.up*1.62f;
        bool stepping=trail&&!paused&&!help;
        float d=elapsed*1.6f;
        if(!stepping||d<lastFoot)lastFoot=d;
        nearCount=staticCount=0;
        foreach(var c in stones){
            if(c.active)Capture(c);
            float distance=enabledHere&&(gravel==1||c.side==0)?(focus-c.pos).sqrMagnitude:float.MaxValue;
            if(distance<=9){
                if(!c.active)Activate(c);
                nearCount++;
                // The tour camera has no legs. Model a toe strike with a velocity impulse.
                if(stepping&&!c.hit&&d>lastFoot&&Mathf.Abs(focus.x-c.pos.x)<.19f&&
                   Mathf.Abs(focus.z-c.pos.z)<.12f){
                    c.active.AddForce(new Vector3(c.pos.x<focus.x?-.38f:.38f,.64f,-.84f),ForceMode.VelocityChange);
                    c.hit=true;stepHits++;
                }
            }else{
                if(c.active)Release(c);
                bool fixedNow=distance<=100;
                if(fixedNow)staticCount++;
                if(c.fixedBox.gameObject.activeSelf!=fixedNow){
                    if(fixedNow)c.fixedBox.transform.SetPositionAndRotation(c.pos,c.rot);
                    c.fixedBox.gameObject.SetActive(fixedNow);
                }
                c.hit=false;
            }
        }
        lastFoot=d;
    }
    bool KickStone(){
        if(!stonePhysics||site.MapOn||gravel==0)return false;
        Vector3 forward=Vector3.ProjectOnPlane(transform.forward,Vector3.up).normalized;
        Vector3 target=transform.position-Vector3.up*1.62f+forward*1.9f;
        Chip pick=null;float best=2.25f;
        foreach(var c in stones){
            if(!c.active)continue;
            float score=(target-c.pos).sqrMagnitude;
            if(score<best){best=score;pick=c;}
        }
        if(pick==null)return false;
        pick.active.AddForce(forward*1.6f+Vector3.up*1.85f,ForceMode.VelocityChange);
        pick.active.AddTorque(Vector3.right*6,ForceMode.VelocityChange);
        return true;
    }
}
}
