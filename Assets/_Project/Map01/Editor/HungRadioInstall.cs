using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace ShadowVale.Map01.Editor
{
    /// <summary>Claude 12/12: installs Hùng's manpack radio for Map 2 (exported by chuyen_dong\hung_dai_deo_12-12\dung_dai.py). It is skinned to
    /// V119's bones, so it takes V119's own import scale. Safe to run again.</summary>
    public static class HungRadioInstall
    {
        const string Source="D:/DO_AN_GAME/chuyen_dong/hung_dai_deo_12-12/xuat/",Folder="Assets/_Project/Map02/Resources/Map02DayOne/";
        const string Body="Assets/_Project/Art/Characters/NPCs/Hung_Meshy/Hung_V119_model_va_clip.fbx";
        [MenuItem("ShadowVale/Map 2/Cài đài đeo lưng của Hùng")]
        public static void Run()
        {
            foreach(var file in new[]{"HungRadio.fbx","HungRadio_BaseColor.png"})File.Copy(Source+file,Folder+file,true);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var paint=(TextureImporter)AssetImporter.GetAtPath(Folder+"HungRadio_BaseColor.png");paint.maxTextureSize=1024;paint.SaveAndReimport();
            var model=(ModelImporter)AssetImporter.GetAtPath(Folder+"HungRadio.fbx");var body=(ModelImporter)AssetImporter.GetAtPath(Body);
            model.globalScale=body.globalScale;model.useFileScale=body.useFileScale;model.bakeAxisConversion=body.bakeAxisConversion;model.isReadable=true;
            model.animationType=ModelImporterAnimationType.Generic;model.importAnimation=false;model.importCameras=model.importLights=false;model.optimizeGameObjects=false;
            model.materialImportMode=ModelImporterMaterialImportMode.None;model.SaveAndReimport();
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Folder+"HungRadio.mat");
            if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,Folder+"HungRadio.mat");}
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"HungRadio_BaseColor.png"));mat.SetColor("_BaseColor",Color.white);mat.SetFloat("_Smoothness",.25f);mat.SetFloat("_Metallic",0);
            EditorUtility.SetDirty(mat);AssetDatabase.SaveAssets();
            // The bones must be the same frames as the body's, or the set would hang off it.
            var mine=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"HungRadio.fbx");var theirs=AssetDatabase.LoadAssetAtPath<GameObject>(Body);
            var skin=mine.GetComponentInChildren<SkinnedMeshRenderer>(true);var shirt=theirs.GetComponentsInChildren<SkinnedMeshRenderer>(true).First();float worst=0;
            Matrix4x4 first=default;
            for(int i=0;i<skin.bones.Length;i++)
            {
                int j=System.Array.FindIndex(shirt.bones,b=>b.name==skin.bones[i].name);if(j<0){Debug.LogError("HUNGRADIO no bone "+skin.bones[i].name);return;}
                var across=skin.sharedMesh.bindposes[i].inverse*shirt.sharedMesh.bindposes[j];if(i==0)first=across;   // the body's mesh space as the set sees it: one and the same for every bone
                for(int c=0;c<16;c++)worst=Mathf.Max(worst,Mathf.Abs(across[c]-first[c]));
            }
            Debug.Log($"HUNGRADIO verts={skin.sharedMesh.vertexCount} bones={skin.bones.Length} bind mismatch={worst:F5} {(worst<.0001f?"HUNGRADIO_PASS":"HUNGRADIO_FAIL")}");
        }
    }
}
