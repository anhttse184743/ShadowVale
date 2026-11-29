using System;
using System.IO;
using System.Linq;
using ShadowVale.Map01;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public static class SetupMap2AlliedCommander {
 public static void Run() {
  const string modelPath="Assets/_Project/Map01/Resources/Characters/AlliedCommanderVisual.prefab";
  const string oldPath="Assets/_Project/Map01/Resources/Characters/Map02Roles/Thanh.prefab";
  const string newPath="Assets/_Project/Map01/Resources/Characters/Map02Roles/Thanh_ChiHuyMoi.prefab";
  const string layoutPath="Assets/_Project/Map01/Resources/Story/Map02ChapterLayout.asset";
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);var old=AssetDatabase.LoadAssetAtPath<GameObject>(oldPath);var layout=AssetDatabase.LoadAssetAtPath<Map02ChapterLayout>(layoutPath);
  if(model==null||old==null||layout==null)throw new Exception("Missing source prefab/layout");
  var roles=layout.actors.Where(x=>x.role=="Anh Thành").ToArray();if(roles.Length!=1||roles[0].prefab!=old)throw new Exception("Unexpected existing Anh Thành layout");
  var controller=old.GetComponentInChildren<Animator>()?.runtimeAnimatorController;if(controller==null)throw new Exception("Missing original role controller");
  if(AssetDatabase.LoadAssetAtPath<GameObject>(newPath)!=null)throw new Exception("Refusing overwrite");
  var instance=(GameObject)PrefabUtility.InstantiatePrefab(model);
  try{
   instance.name="Thanh_ChiHuyMoi";var actor=instance.GetComponentInChildren<Animator>();
   if(actor==null||!actor.isHuman||!actor.avatar.isValid)throw new Exception("New commander is not humanoid");
   actor.runtimeAnimatorController=controller;actor.applyRootMotion=false;
   var prefab=PrefabUtility.SaveAsPrefabAsset(instance,newPath);if(prefab==null)throw new Exception("Saving variant failed");
   roles[0].prefab=prefab;EditorUtility.SetDirty(layout);AssetDatabase.SaveAssets();
   File.WriteAllText("C:/Users/Admin/Documents/Codex/2026-11-06/b-n-x20/outputs/ChiHuy/map2_setup.txt",$"PASS prefab={newPath}\ncontroller={controller.name}\navatar={actor.avatar.name}\n");
   Debug.Log("MAP2_COMMANDER_SETUP_OK");
  }finally{Object.DestroyImmediate(instance);}
 }
}
