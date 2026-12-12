using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace ShadowVale.Map01.Editor
{
    /// <summary>Claude 04/12: installs the redone Night 1 supper ("Lời hứa") approved by the director on 04/12 — the two takes and the
    /// props track exported by chuyen_dong\bua_com_04-12\scripts\xuat_bua_com.py. DryRun reports only; Run backs the current files up
    /// once (never over an earlier backup), copies the new ones in and re-imports the two takes through Map02MocapImport.</summary>
    public static class BuaComInstall
    {
        const string Source="D:/DO_AN_GAME/chuyen_dong/bua_com_tay_vai_12-12/xuat/",Backup="D:/DO_AN_GAME/chuyen_dong/bua_com_04-12/sao_luu_truoc_khi_cai/";
        static readonly (string file,string asset)[] Files=
        {
            ("LoiHua_Nam.fbx","Assets/_Project/Art/Map02DayOne/Mocap/LoiHua_Nam.fbx"),
            ("LoiHua_Hung.fbx","Assets/_Project/Art/Map02DayOne/Mocap/LoiHua_Hung.fbx"),
            ("LoiHuaProps.json","Assets/Resources/Map02DayOne/LoiHuaProps.json"),
        };
        const string ArtAsset="Assets/_Project/Map01/Resources/Story/Map02DayOneArt.asset";
        static string Full(string asset)=>Path.Combine(Path.GetDirectoryName(Application.dataPath),asset).Replace('\\','/');

        [MenuItem("ShadowVale/Map 2/Bữa cơm 04-12/Dry run")]
        public static void DryRun()
        {
            foreach(var (file,asset) in Files)
            {
                var src=new FileInfo(Source+file);var dst=new FileInfo(Full(asset));
                Debug.Log($"BUACOM_DRY {file}: new {(src.Exists?src.Length/1024+" KB":"MISSING")} -> {asset} (now {(dst.Exists?dst.Length/1024+" KB":"none")})");
            }
            Debug.Log($"BUACOM_DRY backup to {Backup} ({(Directory.Exists(Backup)&&Directory.GetFiles(Backup).Length>0?"exists, kept":"will be made")})");
            Debug.Log(Files.All(f=>File.Exists(Source+f.file))?"BUACOM_DRY_PASS":"BUACOM_DRY_FAIL");
        }

        [MenuItem("ShadowVale/Map 2/Bữa cơm 04-12/Install")]
        public static void Run()
        {
            foreach(var (file,_) in Files)if(!File.Exists(Source+file)){Debug.LogError("BUACOM missing "+Source+file);return;}
            if(!Directory.Exists(Backup)||Directory.GetFiles(Backup).Length==0)
            {
                Directory.CreateDirectory(Backup);
                foreach(var (_,asset) in Files.Append(((string)null,ArtAsset)))
                    foreach(var path in new[]{Full(asset),Full(asset)+".meta"})if(File.Exists(path))File.Copy(path,Backup+Path.GetFileName(path),false);
                Debug.Log("BUACOM backup "+Backup);
            }
            else Debug.Log("BUACOM backup already there, kept: "+Backup);
            foreach(var (file,asset) in Files)File.Copy(Source+file,Full(asset),true);   // the .meta files stay: same GUIDs, references hold
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Map02MocapImport.Run(new[]{"LoiHuaNam","LoiHuaHung"});
            var art=AssetDatabase.LoadAssetAtPath<Map02DayOneArt>(ArtAsset);
            foreach(var id in new[]{"LoiHuaNam","LoiHuaHung"}){var clip=art.actions.First(a=>a.id==id).clip;Debug.Log($"BUACOM {id} {clip.length:F2}s human={clip.humanMotion}");}
            Debug.Log("BUACOM_INSTALL_PASS");
        }
    }
}
