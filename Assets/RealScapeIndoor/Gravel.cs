using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorFly {
    const float TrackTime=62.5f;
    bool trail;
    int gravel=1;
    static readonly string[] Options={"Original","Enhanced","Comparison"};
    static readonly float[] East={-10.65f,-12.5f,-14.12f,-15.05f,-15.55f,-16.45f,-17.9f,-18.6f,-19.8f,-21.55f,-23.1f};
    static float Spine(float d){
        int i=Mathf.Clamp((int)(d/10),0,9);
        return Mathf.LerpUnclamped(East[i],East[i+1],d*.1f-i);
    }
    Vector3[] grade;
    float Ground(float x,float z){
        float u=x+240,v=146-z;
        int a=(int)u,b=(int)v,i=b*601+a;
        u-=a;v-=b;
        return u+v<=1 ? grade[i].y*(1-u-v)+grade[i+1].y*u+grade[i+601].y*v
            : grade[i+602].y*(u+v-1)+grade[i+1].y*(1-v)+grade[i+601].y*(1-u);
    }
    Vector3 TrackPoint(float d,float s){
        float x=Spine(d)+s,z=-131-d;
        float t=Mathf.Abs(s-.08f*Mathf.Sin(.37f*d))-.78f;
        float rut=Mathf.Exp(-t*t*35);
        float height=.011f+(.019f*(1-rut)+.012f*Mathf.PerlinNoise(s*5+22,d*3))*Mathf.Clamp01(2-Mathf.Abs(s));
        return new Vector3(x,Ground(x,z)+height,z);
    }
    sealed class Patch {
        public Mesh bed,close,mid;
        public Material mat;
        public MeshCollider foundation;
        public Vector3[] nearPoints,midPoints;
        public bool dirty;
    }
    Patch[] patches;
    Material grit;
    Mesh Stones(List<Vector4> data,bool coarse){
        var v=new List<Vector3>();var uv=new List<Vector2>();var c=new List<Color>();var f=new List<int>();
        foreach(var r in data){
            if(coarse && r.z<.026f)continue;
            Vector3 center=TrackPoint(r.x,r.y);
            float size=r.z*(1.07f+.6f*Mathf.Abs(Mathf.Sin(r.x*76)));
            float seed=r.x*94;
            int sides=coarse?4:6;
            Color albedo=new Color(.74f,.67f,.55f)+new Color(1,1,1)*r.w/255f;
            if(QualitySettings.activeColorSpace==ColorSpace.Linear)albedo=albedo.linear;
            Vector3 Ring(int j){
                float a=seed+(j%sides)*Mathf.PI*2/sides;
                return center+new Vector3(Mathf.Cos(a),-.19f,.71f*Mathf.Sin(a))*size*(.9f+.21f*Mathf.Cos(a*3));
            }
            for(int j=0;j<sides;j++){
                var a=Ring(j);var b=Ring(j+1);
                var top=center+new Vector3(.21f*Mathf.Cos(seed),.62f,.2f*Mathf.Sin(seed))*size;
                var n=Vector3.Cross(top-a,b-a).normalized;
                var paint=albedo*(.54f+.57f*Mathf.Max(0,Vector3.Dot(n,new Vector3(-.44f,.82f,-.36f))));
                f.Add(v.Count);f.Add(v.Count+1);f.Add(v.Count+2);
                v.Add(a);v.Add(top);v.Add(b);
                for(int q=0;q<3;q++){uv.Add(Vector2.left);c.Add(paint);}
            }
        }
        if(v.Count==0)return null;
        var m=site.Keep(new Mesh{name="Limestone chips"});
        m.SetVertices(v);m.SetColors(c);m.SetUVs(0,uv);m.SetTriangles(f,0);
        return m;
    }
    void BuildTrail(){
        string root=Path.Combine(Application.streamingAssetsPath,"Gravel");
        var land=site.transform.Find("Terrain ENU").GetComponent<MeshFilter>();
        grade=land.sharedMesh.vertices;
        patches=new Patch[40];
        var chips=new List<Vector4>[40];
        for(int i=0;i<40;i++)chips[i]=new List<Vector4>();
        using(var reader=new BinaryReader(File.OpenRead(Path.Combine(root,"rocks.bytes")))){
            while(reader.BaseStream.Position<reader.BaseStream.Length){
                Vector4 r=new Vector4(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                chips[2*(int)(r.x/5)+(r.y>=0?1:0)].Add(r);
            }
        }
        grit=site.Keep(new Material(site.surface));
        Material current=null;
        for(int i=0;i<40;i++){
            if(i%10==0){
                var tex=site.Keep(new Texture2D(2,2,TextureFormat.RGB24,true));
                if(!tex.LoadImage(File.ReadAllBytes(Path.Combine(root,"track"+i/10+".jpg")),true))throw new IOException("Gravel texture");
                tex.wrapMode=TextureWrapMode.Clamp;tex.filterMode=FilterMode.Trilinear;tex.anisoLevel=8;
                current=site.Keep(new Material(site.surface));current.mainTexture=tex;
            }
            const int nx=20,ny=50;
            var verts=new Vector3[(nx+1)*(ny+1)];var uv=new Vector2[verts.Length];var faces=new int[nx*ny*6];
            int t=0;
            for(int y=0;y<=ny;y++)for(int x=0;x<=nx;x++){
                float s=2*(i%2-1)+2f*x/nx,d=(i/2)*5+5f*y/ny;
                int j=y*(nx+1)+x;
                verts[j]=TrackPoint(d,s);
                uv[j]=new Vector2(.5f+s*.25f,1-(d-(i/10)*25)/25f);
                if(y==ny||x==nx)continue;
                faces[t++]=j;faces[t++]=j+1;faces[t++]=j+nx+1;
                faces[t++]=j+1;faces[t++]=j+nx+2;faces[t++]=j+nx+1;
            }
            var bed=site.Keep(new Mesh{name="SouthTrack ENU",vertices=verts,uv=uv,triangles=faces});
            patches[i]=new Patch{bed=bed,mat=current,close=Stones(chips[i],false),mid=Stones(chips[i],true)};
        }
        BuildStonePhysics(chips);
        Debug.Log("Gravel ready: 100 m SouthTrack");
    }
    readonly Plane[] trackPlanes=new Plane[6];
    void LateUpdate(){
        if(gravel==0||site.MapOn||patches==null)return;
        GeometryUtility.CalculateFrustumPlanes(site.view,trackPlanes);
        for(int i=0;i<40;i+=gravel==2?2:1){
            var p=patches[i];
            if(p.dirty)UploadChips(p);
            float d=p.bed.bounds.SqrDistance(transform.position);
            if(d>=10000||!GeometryUtility.TestPlanesAABB(trackPlanes,p.bed.bounds))continue;
            Graphics.DrawMesh(p.bed,Matrix4x4.identity,p.mat,0,site.view);
            var m=d<100?p.close:d<900?p.mid:null;
            if(m)Graphics.DrawMesh(m,Matrix4x4.identity,grit,0,site.view);
        }
    }
    void TrailPose(float d){
        float x=Spine(d),z=-131-d;
        transform.position=new Vector3(x,Ground(x,z)+1.62f,z);
        float dx=(Spine(d+3)-Spine(d-3))/6;
        transform.rotation=Quaternion.LookRotation(new Vector3(dx,-.41f,-1));
    }
    void TrailTour(){
        if(trail){EndTour();return;}
        if(site.MapOn)site.SetMap(false);
        BeginTour();trail=true;site.view.nearClipPlane=.045f;site.view.fieldOfView=68;
        TrailPose(0);
        Debug.Log("Gravel walk started");
    }
    void TrailControls(float w){
        if(site.MapOn)return;
        if(gravel!=0){
            if(GUI.Button(new Rect(w-201,284,187,38),stonePhysics?"Physics ON    L":"Physics OFF    L",button))stonePhysics=!stonePhysics;
            if(stonePhysics){
                if(GUI.Button(new Rect(w-201,328,187,38),"Kick gravel    K",button))KickStone();
                if(hud)GUI.Box(new Rect(w-201,372,187,28),$"Dynamic {nearCount}   Static {staticCount}");
            }
        }
        if(GUI.Button(new Rect(w-201,196,187,38),trail?"Stop walk    G":"Gravel walk    G",button))TrailTour();
        if(GUI.Button(new Rect(w-201,240,187,38),Options[gravel]+"    J",button))gravel=(gravel+1)%3;
    }
}
}
