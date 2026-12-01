using System;using System.Linq;using System.IO;using System.Reflection;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine;using LyokhaVR;
public static class ApplyTicketEconomy
{
 const string Prefabs="Assets/_Project/Prefabs/CompleteTrash/";
 public static object Apply()
 {
  if(EditorApplication.isPlaying)throw new Exception("Stop Play first");
  var config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Settings/CourtyardConfig.asset");
  config.CashGoal=1500;config.WalletCash=100;config.WalletCashMaximum=300;config.WalletReturnReward=100;config.SpawnTestWalletInEditor=true;
  config.FoodPrice=40;config.FoodHealing=3;config.ShopBatteryPrice=25;config.HungerIntervalSeconds=90;config.MaxHealth=5;config.InventorySlots=6;
  config.InitialBatterySeconds=120;config.BatteryRefillSeconds=120;config.BatteryCapacitySeconds=300;
  config.Catalog=(ItemDefinition[])typeof(GameConfig).GetMethod("DefaultCatalog",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);EditorUtility.SetDirty(config);
  foreach(string id in new[]{"032","060","061","062","063","064","065","066"})
  {
   string path=Prefabs+"CompleteTrash_"+id+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
   try{var item=root.GetComponent<PhysicalRummageItem>();item.Kind=id=="032"?ItemKind.PhoneBox:id=="063"?ItemKind.EnergyCan: int.Parse(id)<63?ItemKind.PlasticBottle:ItemKind.AluminumCan;item.Valuable=true;PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}
  }
  var all=AssetDatabase.FindAssets("t:Prefab",new[]{Prefabs.TrimEnd('/')}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<PhysicalRummageItem>()).Where(i=>i).ToArray();
  var debris=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs/SeparateDebris"}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<PhysicalRummageItem>()).ToArray();
  var reward=all.Where(i=>i.IsContainerReward).ToArray();var food=all.Where(i=>i.Kind==ItemKind.TrashApple||i.Kind==ItemKind.TrashBread).ToArray();
  var junk=all.Where(i=>!i.Valuable&&!i.name.EndsWith("085")&&!i.name.EndsWith("086")).Concat(debris).ToArray();
  var reports=new System.Collections.Generic.List<object>();
  foreach(string mode in new[]{"Desktop","VR"})
  {
   var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Courtyard"+mode+".unity");var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
   foreach(var bin in UnityEngine.Object.FindObjectsByType<RandomContainerLoot>()){bin.FindVariants=reward;bin.TrashFoodVariants=food;bin.DenseJunkVariants=junk;bin.FindPrefab=reward.First(i=>i.Kind==ItemKind.Scrap);}
   foreach(var product in UnityEngine.Object.FindObjectsByType<ShopShelfProduct>())
   {
    product.Price=product.Battery?25:40;product.Healing=3;
    var action=product.GetComponent<WorldAction>();if(action)action.Label=product.ProductName+" · "+product.Price+" руб.";
    if(product.Battery)
    {
     foreach(var child in product.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
     var visual=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Art/RestoredTrash/CompleteTrash_099.fbx"));visual.name="RestoredBattery";visual.transform.SetParent(product.transform,false);
     foreach(var t in visual.GetComponentsInChildren<Transform>())t.gameObject.layer=6;
     foreach(var r in visual.GetComponentsInChildren<Renderer>()){r.receiveShadows=false;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
    }
   }
   var kits=UnityEngine.Object.FindObjectsByType<PhysicalRummageItem>().Where(i=>i.Kind==ItemKind.Medkit).OrderBy(i=>Vector3.Distance(i.transform.position,s.PlayerRoot.position)).ToArray();
   foreach(var kit in kits.Skip(1))UnityEngine.Object.DestroyImmediate(kit.gameObject);s.FindObjects=s.FindObjects.Where(i=>i).ToArray();
   var bed=UnityEngine.Object.FindObjectsByType<Renderer>().Single(r=>r.name=="Old abandoned bed.001");
   foreach(var wallet in s.FindObjects.Where(i=>i.FixedKind&&i.Kind==ItemKind.Wallet))
   {
    wallet.transform.rotation=Quaternion.Euler(0,20,90);wallet.transform.position=new Vector3(bed.bounds.center.x+.30f,bed.bounds.max.y+.05f,bed.bounds.center.z+.15f);Physics.SyncTransforms();
    wallet.transform.position+=Vector3.up*(bed.bounds.max.y+.012f-wallet.GetComponent<Collider>().bounds.min.y);
   }
   EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);reports.Add(new{mode,rewardVariants=reward.Length,junkVariants=junk.Length,foodVariants=food.Length,medicalKits=1});
  }
  AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");Directory.CreateDirectory("Verification/TicketEconomy");
  File.WriteAllText("Verification/TicketEconomy/applied.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{ticket=1500,food=40,battery=25,walletReward=100,scenes=reports},Newtonsoft.Json.Formatting.Indented));return reports;
 }
}
