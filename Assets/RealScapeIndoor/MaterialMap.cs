using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;
namespace RealScapeIndoor {
public sealed partial class RealScapeIndoorSite {
    public bool MapOn {get;private set;}
    internal static readonly string[] Names={"לא מזוהה","אדמה","חול","חצץ","אספלט","סלע","כסות ירוקה","עלווה","עץ טבעי","עץ מעובד","בטון","אבן בנייה","טיח","חרס","מתכת","פח","זכוכית","פלסטיק","גומי"};
    internal static readonly int[] VisibleIds={1,3,6,7,8,9,10,11,12,13,14,15,17,18,0};
    static readonly int[] Palette={0x65657b,0xc48954,0xffdd98,0xffda49,0x444455,0xac8c80,0x9ce14b,0x109454,0x6c391f,0xd77a32,0xaab5c4,0xc093ca,0xfff0cf,0xd74938,0x26cfea,0x526bcf,0x9edeee,0xf964bb,0x292338};
    internal static Color32 Paint(int id){
        int rgb=Palette[id];return new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    }
    const int West=-240,South=-342,Width=600,Depth=488,Scale=4;
    byte[] landIds,levels,sources,views,agreement;
    internal string ViewEvidence {get; private set;}
    internal bool ConfidenceOn {get; private set;}
    internal static readonly string[] Ranks={"לא מזוהה","נמוכה","בינונית","גבוהה"};
    static readonly string[] Reasons={"ללא זיהוי","תצלום","תיקון צל","תוואי משוער","מרקם","חופת עץ","דרך • שני מקורות","מסווג רב־זוויתי"};
    internal static readonly Color32[] RankColors={
        new Color32(213,44,81,255),new Color32(242,132,44,255),
        new Color32(255,227,94,255),new Color32(25,177,119,255)};
    Texture2D qualityLand;
    Material qualityCard;
    static int SurfaceRank(string n,bool infra){
        if(n.StartsWith("Low -")||n=="Farm and sheds")return 1;
        return infra||n=="White Roof"||n=="Stone House"||n.StartsWith("Cottage")?2:3;
    }
    Texture2D mapLand;
    Texture2D ReadTexture(Texture source,int w,int h){
        var old=RenderTexture.active;
        var temp=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        try{
            Graphics.Blit(source,temp);RenderTexture.active=temp;
            var texture=Keep(new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp});
            texture.ReadPixels(new Rect(0,0,w,h),0,0,false);return texture;
        }finally{RenderTexture.active=old;RenderTexture.ReleaseTemporary(temp);}
    }
    bool PrepareLand(){
        int w=Width*Scale,h=Depth*Scale;
        try{
            landIds=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.streamingAssetsPath,"MaterialENU.bin"));
            levels=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.streamingAssetsPath,"ConfidenceENU.bin"));
            sources=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.streamingAssetsPath,"SourceENU.bin"));
            views=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.streamingAssetsPath,"ViewsENU.bin"));
            agreement=System.IO.File.ReadAllBytes(System.IO.Path.Combine(Application.streamingAssetsPath,"AgreementENU.bin"));
            if(views.Length!=w*h||agreement.Length!=w*h||levels.Length!=w*h||sources.Length!=w*h||landIds.Length!=w*h)throw new System.IO.InvalidDataException("MaterialENU size");
            var colors=new Color32[Palette.Length];
            for(int i=0;i<colors.Length;i++)colors[i]=Paint(i);
            int[] counts=new int[Palette.Length];
            var tex=Keep(new Texture2D(w,h,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp});
            var pixels=tex.GetRawTextureData<Color32>();
            for(int i=0;i<landIds.Length;i++){
                byte id=landIds[i];if(agreement[i]>views[i]||(sources[i]==7&&(views[i]<2||agreement[i]*5<views[i]*4))||levels[i]>3||sources[i]>=Reasons.Length||(id==0)!=(levels[i]==0))throw new System.IO.InvalidDataException("Material metadata");pixels[i]=colors[id];counts[id]++;
            }
            tex.Apply(true,true);mapLand=tex;
            Debug.Log($"MAP cells={landIds.Length} soil={counts[1]} track={counts[3]} grass={counts[6]} unknown={counts[0]}");
            return true;
        }catch(System.Exception e){Debug.LogError("Material Map unavailable: "+e.Message);return false;}
    }
    internal int LandAt(V p)=>landIds[Cell(p)];
    int Cell(V p){
        int x=Mathf.Clamp(Mathf.FloorToInt((p.x-West)*Scale),0,Width*Scale-1);
        int z=Mathf.Clamp(Mathf.FloorToInt((p.z-South)*Scale),0,Depth*Scale-1);
        return x+z*Width*Scale;
    }

    sealed class Surface {
        public MeshFilter filter;
        public MeshRenderer renderer;
        public Material original;
        public Mesh normal,mapped;
        public int[] ids;
        public V[] points;
        public int rank;
        public Color32[] normalColors,qualityColors;
    }
    readonly List<Surface> mapped=new List<Surface>();
    Material flat;
    void AddSurface(MeshFilter filter,bool house){
        string n=filter.name;
        if(n=="Review"||n=="Terrain ENU")return;
        var m=filter.sharedMesh;var v=m.vertices;var t=m.triangles;var tags=m.uv2;
        var tint=house?null:m.colors32;
        var points=new V[t.Length];var colors=new Color32[t.Length];var uv=new Vector2[t.Length];
        var seq=new int[t.Length];var ids=new int[t.Length/3];
        for(int i=0;i<t.Length;i+=3){
            var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];
            var normal=V.Cross(b-a,c-a).normalized;
            float y=(a.y+b.y+c.y)/3;
            int id=14;
            float slope=Mathf.Abs(normal.y);
            if(!house){
                if(n.Contains("CourtWest")||n.Contains("CourtEast"))id=10;
                else if(tint.Length==v.Length){
                    var color=tint[t[i]];
                    // Only porcelain has this tint in FieldWorks, including shaded faces.
                    if(color.g>color.r*1.25f && color.b>color.r*1.20f)id=13;
                }
            }else if(n=="Stone House"){
                id=slope>.25f && slope<.97f && y>-51.5f?13:slope>.8f?10:y>-49.6f?12:11;
            }else if(n=="White Roof"){
                id=y< -54.75f && slope>.8f?10:15;
            }else if(n=="Farm and sheds"){
                // Tall masonry walls reach the flat roof at U=-51.4, even
                // where their triangle centroids overlap the adjacent sheds.
                float top=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                id=top> -52.3f?(slope>.45f?10:12):slope>.85f && y< -58?10:15;
            }else if(tags.Length==v.Length)id=Mathf.RoundToInt(tags[t[i]].x);
            else if(n=="CottageInside")id=y<.05f?10:y>2.7f?9:12;
            else id=y>2.7f && slope>.4f?13:slope>.9f?10:11;
            ids[i/3]=id;
            Color shade=(Color)Paint(id)*(.82f+.18f*Mathf.Abs(normal.y));shade.a=1;
            for(int j=i;j<i+3;j++){points[j]=v[t[j]];seq[j]=j;colors[j]=shade;uv[j]=Vector2.left;}
        }
        var mesh=Keep(new Mesh{name=n+" | material IDs",indexFormat=IndexFormat.UInt32});
        mesh.vertices=points;mesh.uv=uv;mesh.colors32=colors;mesh.triangles=seq;
        var r=filter.GetComponent<MeshRenderer>();
        mapped.Add(new Surface{rank=SurfaceRank(n,!house),filter=filter,renderer=r,original=r.sharedMaterial,normal=m,mapped=mesh,ids=ids,points=points});
    }
    readonly V[][] treePoints=new V[48][];
    readonly Vector2[][] treeUV=new Vector2[48][];
    readonly Mesh[] mapTrees=new Mesh[72];
    Material mapLeaf,mapCard;
    Texture2D Mask(Texture src,int limit,Color32 color){
        float factor=Mathf.Min(1,limit/(float)Mathf.Max(src.width,src.height));
        var tex=ReadTexture(src,(int)(src.width*factor),(int)(src.height*factor));
        var px=tex.GetRawTextureData<Color32>();
        for(int i=0;i<tex.width*tex.height;i++){color.a=px[i].a;px[i]=color;}
        tex.Apply(true,true);return tex;
    }
    void PrepareTrees(){
        mapLeaf=Mat(impostor,Mask(leaf.mainTexture,1024,Color.white));mapLeaf.SetFloat("_Branches",1);
        mapCard=Mat(impostor,Mask(card.mainTexture,2048,Paint(7)));
        for(int j=0;j<72;j++){
            if(j>=48){mapTrees[j]=meshes[j];continue;}
            var clone=Keep(Instantiate(meshes[j]));var uv=clone.uv;var col=clone.colors32;
            treePoints[j]=clone.vertices;treeUV[j]=uv;
            for(int k=0;k<uv.Length;k++)col[k]=uv[k].x<0?Paint(8):(Color32)((Color)Paint(7)*.75f);
            clone.colors32=col;mapTrees[j]=clone;
        }
        Debug.Log($"MAP plants={types.Length} meshes={mapped.Count}");
    }
    readonly Color32[][] treeBase=new Color32[48][],treeQuality=new Color32[48][];
    Material normalCard;
    internal void SetConfidence(bool on){
        if(!MapOn)SetMap(true);
        if(!MapOn||ConfidenceOn==on)return;
        if(!qualityLand){
            var tex=Keep(new Texture2D(Width*Scale,Depth*Scale,TextureFormat.RGBA32,true){wrapMode=TextureWrapMode.Clamp});
            var pixels=tex.GetRawTextureData<Color32>();
            for(int i=0;i<levels.Length;i++)pixels[i]=RankColors[levels[i]];
            tex.Apply(true,true);qualityLand=tex;
            foreach(var item in mapped){
                item.normalColors=item.mapped.colors32;
                item.qualityColors=new Color32[item.normalColors.Length];
                for(int i=0;i<item.qualityColors.Length;i++)item.qualityColors[i]=RankColors[item.rank];
            }
            normalCard=mapCard;qualityCard=Mat(impostor,Mask(card.mainTexture,2048,RankColors[1]));
            for(int j=0;j<48;j++){
                treeBase[j]=mapTrees[j].colors32;
                treeQuality[j]=new Color32[treeBase[j].Length];
                for(int k=0;k<treeQuality[j].Length;k++)
                    treeQuality[j][k]=treeUV[j][k].x<0?RankColors[2]:(Color32)((Color)RankColors[2]*.75f);
            }
        }
        foreach(var item in mapped)item.mapped.colors32=on?item.qualityColors:item.normalColors;
        for(int j=0;j<48;j++)mapTrees[j].colors32=on?treeQuality[j]:treeBase[j];
        mapCard=on?qualityCard:normalCard;
        ground.mainTexture=on?qualityLand:mapLand;
        ConfidenceOn=on;
        Debug.Log("Confidence Map "+on);
    }
    internal void SetMap(bool enabled){
        if(ConfidenceOn)SetConfidence(false);
        if(enabled && !mapLand){
            if(!PrepareLand())return;
            flat=Mat(surface,null);
            foreach(var f in GetComponentsInChildren<MeshFilter>(true)){
                if(f==terrainFilter)continue;
                AddSurface(f,!f.transform.IsChildOf(infrastructure.transform));
            }
            PrepareTrees();
        }
        foreach(var s in mapped){
            s.filter.sharedMesh=enabled?s.mapped:s.normal;
            s.renderer.sharedMaterial=enabled?flat:s.original;
        }
        ground.mainTexture=enabled?mapLand:groundImage;MapOn=enabled;
        Debug.Log("Material Map "+enabled);
    }
    // Inspect the visible shell rather than the coarse collision boxes inside the rooms.
    static float Hit(Ray ray,V a,V b,V c){
        V ab=b-a,ac=c-a,h=V.Cross(ray.direction,ac);
        float det=V.Dot(ab,h);if(Mathf.Abs(det)<1e-9f)return -1;
        V s=ray.origin-a;float u=V.Dot(s,h)/det;if(u<0||u>1)return -1;
        V q=V.Cross(s,ab);float v=V.Dot(ray.direction,q)/det;
        return v<0||u+v>1?-1:V.Dot(ac,q)/det;
    }
    internal int Inspect(Ray ray,out V point,out string source){
        int id=-1;float best=1700;float groundDistance=-1;ViewEvidence=null;source="מחוץ לשטח";
        if(terrainCollider.Raycast(ray,out var land,best)){
            groundDistance=best=land.distance;id=LandAt(land.point);
            int cell=Cell(land.point);
            source=Reasons[sources[cell]]+" • "+Ranks[levels[cell]];
        }
        foreach(var s in mapped){
            if(!s.renderer.isVisible||!s.renderer.gameObject.activeInHierarchy||!s.renderer.bounds.IntersectRay(ray))continue;
            var tr=s.filter.transform;
            var local=new Ray(tr.InverseTransformPoint(ray.origin),tr.InverseTransformDirection(ray.direction));
            for(int i=0;i<s.points.Length;i+=3){
                float t=Hit(local,s.points[i],s.points[i+1],s.points[i+2]);if(t<=0||t>=best)continue;
                best=t;id=s.ids[i/3];
                string name=s.filter.name;
                source=(s.filter.transform.IsChildOf(infrastructure.transform)?"תשתית":s.rank==3?"רכיב מודל":"מבנה")+" • "+Ranks[s.rank];
            }
        }
        if(vegetation)for(int j=0;j<72;j++)for(int k=0;k<count[j];k++){
            var m=groups[j][k];var inv=m.inverse;
            var r=new Ray(inv.MultiplyPoint3x4(ray.origin),inv.MultiplyVector(ray.direction));
            if(j>=48){
                var box=new Bounds(V.up*.62f,new V(1.5f,.75f,1.5f));
                if(box.IntersectRay(r,out float t)){
                    float distance=V.Distance(ray.origin,m.MultiplyPoint3x4(r.GetPoint(t)));
                    if(distance<best){best=distance;id=7;source="נוף מרוחק • נמוכה";}
                }
                continue;
            }
            Mesh tree=mapTrees[j];if(!tree.bounds.IntersectRay(r))continue;
            var p=treePoints[j];var uv=treeUV[j];
            for(int i=0;i<p.Length;i+=3){
                float t=Hit(r,p[i],p[i+1],p[i+2]);if(t<=0)continue;
                float distance=V.Distance(ray.origin,m.MultiplyPoint3x4(r.GetPoint(t)));
                if(distance<best){best=distance;id=uv[i].x<0?8:7;source="עץ • ודאות בינונית";}
            }
        }
        point=ray.GetPoint(best);
        if(best==groundDistance){
            int k=Cell(point);
            ViewEvidence=sources[k]==7?$"AI   {agreement[k]} / {views[k]}   "+RealScapeIndoorFly.Visual("זוויות תומכות")
                :$"{views[k]}   "+RealScapeIndoorFly.Visual("זוויות זמינות");
        }
        return id;
    }
}
public sealed partial class RealScapeIndoorFly {
    int selected=-2;
    string evidence;
    V selectedPoint;
    GUIStyle mapText,mapTitle,mapSmall;
    void ToggleMap(){if(site.ConfidenceOn)site.SetConfidence(false);else site.SetMap(!site.MapOn);selected=-2;}
    void ToggleConfidence(){site.SetConfidence(!site.ConfidenceOn);selected=-2;}
    void MapView(int index){
        EndTour();Go(0);
        if(index==0){
            transform.position=RealScapeIndoorCottage.World(13,7,-5);
            transform.LookAt(RealScapeIndoorCottage.World(0,1.4f,0));
        }else if(index==1){
            transform.position=new V(-1,-37,-170);transform.LookAt(new V(-21,-56,-150));
        }else if(index==2)EnterCottage(1);
        else if(index==3){
            transform.position=new V(60,565,-98);
            transform.rotation=Quaternion.Euler(89.99f,0,0);
        }else if(index==4)Go(1);
        else if(index==5){
            transform.position=new V(-1,-38,-82);
            transform.LookAt(new V(-4,-53,-66));
        }
        else Go(3);
        yaw=transform.eulerAngles.y;pitch=Mathf.DeltaAngle(0,transform.eulerAngles.x);selected=-2;
    }
    static readonly string[] mapViews={"בית","דרך","פנים","כל השטח","אבן","סככה","משק"};
    void DrawMap(float w,float h){
        if(GUI.Button(new Rect(w-201,106,187,40),site.MapOn&&!site.ConfidenceOn?"Exit Map    M":"Material Map    M",button))ToggleMap();
        if(GUI.Button(new Rect(w-201,152,187,38),site.ConfidenceOn?"Back to Materials   C":"Confidence Map   C",button))ToggleConfidence();
        if(!site.MapOn)return;
        if(mapText==null){
            mapText=new GUIStyle(hebrew){fontSize=17};
            mapTitle=new GUIStyle(heading){fontSize=20};
            mapSmall=new GUIStyle(keys){fontSize=14};
        }
        float x=w-269,y=198;
        Fill(new Rect(x,y,255,690),new Color(.025f,.076f,.096f,.96f));
        Fill(new Rect(x,y,255,4),new Color(.35f,.9f,.78f));
        void TextAt(float dy,string text,GUIStyle style){
            GUI.Label(new Rect(x+8,y+dy,232,26),Visual(text),style);
        }
        TextAt(10,site.ConfidenceOn?"מפת ודאות • כל האתר":"מפת חומרים • כל האתר",mapTitle);
        for(int j=0;j<7;j++){
            float left=j<3?168-j*79:j==3?10:168-(j-4)*79;
            float top=j<3?44:j==3?120:82;
            if(GUI.Button(new Rect(x+left,y+top,j==3?234:76,33),Visual(mapViews[j]),button))MapView(j);
        }
        if(site.ConfidenceOn){
            for(int j=0;j<4;j++){
                float dy=174+j*43;
                Fill(new Rect(x+214,y+dy,22,22),RealScapeIndoorSite.RankColors[3-j]);
                GUI.Label(new Rect(x+10,y+dy-2,192,26),Visual(RealScapeIndoorSite.Ranks[3-j]),mapText);
            }
            TextAt(363,"ודאות בזיהוי החומר",mapTitle);
            TextAt(402,"סיווג לפי צבע ומרקם",mapText);
            TextAt(432,"הסכמה בין זוויות צילום",mapText);
            TextAt(462,"דרכים, עצים ותמיכת גבהים",mapText);
            TextAt(510,"הדרגות אינן הסתברויות",mapText);
        }else{
        int row=0;
        foreach(int id in RealScapeIndoorSite.VisibleIds){
            float dy=162+row++*26;
            if(selected==id)Fill(new Rect(x+6,y+dy,243,26),new Color(.2f,.46f,.48f));
            Fill(new Rect(x+221,y+dy+4,18,18),RealScapeIndoorSite.Paint(id));
            GUI.Label(new Rect(x+11,y+dy,194,26),Visual(RealScapeIndoorSite.Names[id]),mapText);
            GUI.Label(new Rect(x+10,y+dy,33,26),id.ToString("00"),mapSmall);
        }
        }
        Fill(new Rect(x+13,y+560,229,1),new Color(.25f,.45f,.45f));
        if(selected==-2){
            TextAt(570,"לחצו על משטח לבדיקת החומר",mapText);
            TextAt(603,site.ConfidenceOn?"הסתירו עצים לבדיקת קרקע":"חצץ מציין דרך משוערת",mapText);
            TextAt(637,"הסיווג הוא הערכה",mapText);
        }else if(selected<0)TextAt(578,"אין סיווג בנקודה זו",mapTitle);
        else{
            TextAt(566,RealScapeIndoorSite.Names[selected],mapTitle);
            TextAt(593,evidence,mapText);
            if(site.ViewEvidence!=null)GUI.Label(new Rect(x+8,y+621,232,26),site.ViewEvidence,mapText);
            GUI.Label(new Rect(x+3,y+651,249,26),$"E {selectedPoint.x:F1}  N {selectedPoint.z:F1}  U {selectedPoint.y:F1}",mapSmall);
        }
        var ev=Event.current;
        if(ev.type==EventType.MouseDown && ev.button==0 && !(ev.mousePosition.x>x && ev.mousePosition.y<y+690)
            && !(touring && ev.mousePosition.y>h-100)){
            selected=site.Inspect(site.view.ScreenPointToRay(Input.mousePosition),out selectedPoint,out evidence);
            Debug.Log($"MAP pick {selected} {selectedPoint}");ev.Use();
        }
    }
}
}
