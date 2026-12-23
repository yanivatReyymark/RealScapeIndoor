using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using System.IO;
namespace RealScapeIndoor {
public class ImportRules : AssetPostprocessor {
 void OnPreprocessTexture(){
 if(!assetPath.StartsWith("Assets/RealScapeIndoor/"))return;
 var t=(TextureImporter)assetImporter;
 t.textureType=TextureImporterType.Default;t.textureShape=TextureImporterShape.Texture2D;t.mipmapEnabled=true;t.npotScale=TextureImporterNPOTScale.None;
 t.wrapMode=TextureWrapMode.Clamp;t.anisoLevel=8;t.maxTextureSize=8192;
 t.textureCompression=TextureImporterCompression.CompressedHQ;
 if(assetPath.EndsWith("lod.png")||assetPath.EndsWith("LeafSprays.png")){t.alphaIsTransparency=true;t.mipMapsPreserveCoverage=true;t.alphaTestReferenceValue=.39f;}
 }
}
public static class RealScapeIndoorTools {
 const string Dir="Assets/RealScapeIndoor/",Scene=Dir+"RealScapeIndoor.unity";
 [InitializeOnLoadMethod] static void Prepare(){EditorApplication.delayCall+=()=>{
 if(Application.isBatchMode||EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetBool("RealScapeIndoorOpened",false))return;
 SessionState.SetBool("RealScapeIndoorOpened",true);
 var current=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
 if(!current.isDirty&&(string.IsNullOrEmpty(current.path)||current.path==Scene))Open();
 };}
 static T Load<T>(string name) where T:UnityEngine.Object{
 var asset=AssetDatabase.LoadAssetAtPath<T>(Dir+name);
 if(!asset)throw new System.Exception("Missing "+name);return asset;}
 [MenuItem("RealScape Indoor/Open Site")]
 public static void Open(){
 if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
 var scene=EditorSceneManager.OpenScene(Scene);
 var s=Object.FindFirstObjectByType<RealScapeIndoorSite>();
 if(!s)s=new GameObject("RealScape Indoor ENU").AddComponent<RealScapeIndoorSite>();
 s.heights=Load<TextAsset>("h2.bytes");s.buildings=Load<TextAsset>("mesh.bytes");
 s.instances=Load<TextAsset>("instances.bytes");s.templates=Load<TextAsset>("veg.bytes");
 s.groundImage=Load<Texture2D>("sitebase.jpg");s.houseImage=Load<Texture2D>("sitetex.jpg");s.crowns=Load<Texture2D>("lod.png");
 s.surface=Load<Shader>("Site.shader");s.impostor=Load<Shader>("Canopy.shader");
 if(!s.view){var go=new GameObject("Survey Camera");go.tag="MainCamera";s.view=go.AddComponent<Camera>();go.transform.position=new Vector3(64,75,-177);go.transform.LookAt(new Vector3(-9,-55,-50));}
 if(!AssetDatabase.IsValidFolder(Dir+"Resources"))AssetDatabase.CreateFolder("Assets/RealScapeIndoor","Resources");
 foreach(var shader in new[]{s.surface,s.impostor}){
 string path=Dir+"Resources/"+shader.name.Split('/')[1]+".mat";
 if(!AssetDatabase.LoadAssetAtPath<Material>(path))AssetDatabase.CreateAsset(new Material(shader){enableInstancing=true},path);}
 EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
 EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Scene,true)};
 AssetDatabase.SaveAssets();Selection.activeObject=s;
 Debug.Log("RealScape Indoor is ready. Press Play to generate terrain, buildings and vegetation.");
 }
 [MenuItem("RealScape Indoor/Build Windows x64")]
 public static void Build(){
 if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
 PlayerSettings.productName="RealScape Indoor";
 Open();Directory.CreateDirectory("Builds/Windows");
 var report=BuildPipeline.BuildPlayer(new[]{Scene},"Builds/Windows/RealScape Indoor.exe",BuildTarget.StandaloneWindows64,BuildOptions.None);
 if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+report.summary.result);
 }
}
}

