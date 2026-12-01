using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LyokhaVR;

public static class ApplyLootEconomy
{
    const string Prefabs="Assets/_Project/Prefabs/CompleteTrash/";
    static void Change(string id,ItemKind kind)
    {
        string path=Prefabs+"CompleteTrash_"+id+".prefab";var root=PrefabUtility.LoadPrefabContents(path);
        try {var item=root.GetComponent<PhysicalRummageItem>();item.Kind=kind;item.Valuable=true;PrefabUtility.SaveAsPrefabAsset(root,path);}
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    public static object Apply()
    {
        if(EditorApplication.isPlaying)throw new Exception("Stop Play before authoring.");
        Change("101",ItemKind.PhoneBox);Change("015",ItemKind.TrashApple);Change("056",ItemKind.TrashBread);
        var config=AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Project/Settings/CourtyardConfig.asset");
        var items=config.Catalog.ToList();
        foreach(var entry in new[]{
            new ItemDefinition(ItemKind.Bottle,"Бутылка",ItemCategory.Glass,1,5),
            new ItemDefinition(ItemKind.Can,"Жестяная банка",ItemCategory.Metal,1,8),
            new ItemDefinition(ItemKind.Scrap,"Металлолом",ItemCategory.Metal,1,20),
            new ItemDefinition(ItemKind.LargeScrap,"Радиоприёмник",ItemCategory.Electronics,2,150),
            new ItemDefinition(ItemKind.Phone,"Телефон",ItemCategory.Electronics,1,500),
            new ItemDefinition(ItemKind.PhoneBox,"Коробка от iPhone",ItemCategory.Electronics,1,500),
            new ItemDefinition(ItemKind.Wallet,"Кошелёк с деньгами",ItemCategory.Special,1,0),
            new ItemDefinition(ItemKind.TrashApple,"Яблоко из мусорки",ItemCategory.Special,1,0),
            new ItemDefinition(ItemKind.TrashBread,"Хлеб из мусорки",ItemCategory.Special,1,0)})
        {items.RemoveAll(i=>i.Kind==entry.Kind);items.Add(entry);}
        config.Catalog=items.ToArray();config.WalletCash=100;config.WalletCashMaximum=300;EditorUtility.SetDirty(config);
        var all=AssetDatabase.FindAssets("t:Prefab",new[]{Prefabs.TrimEnd('/')}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<PhysicalRummageItem>()).Where(i=>i).ToArray();
        var debris=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/_Project/Prefabs/SeparateDebris"}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)).GetComponent<PhysicalRummageItem>()).ToArray();
        var food=all.Where(i=>i.Kind==ItemKind.TrashApple||i.Kind==ItemKind.TrashBread).ToArray();
        var reward=all.Where(i=>i.IsContainerReward).ToArray();
        var junk=all.Where(i=>!i.Valuable&&i.name!="CompleteTrash_085"&&i.name!="CompleteTrash_086").Concat(debris).ToArray();
        foreach(string mode in new[]{"Desktop","VR"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/_Project/Scenes/Courtyard"+mode+".unity");
            foreach(var bin in UnityEngine.Object.FindObjectsByType<RandomContainerLoot>())
            {bin.FindVariants=reward;bin.TrashFoodVariants=food;bin.DenseJunkVariants=junk;bin.FindPrefab=reward.First(i=>i.Kind==ItemKind.Scrap);}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/_Project/Scenes/MainMenuDesktop.unity");
        var report=new{rewardVariants=reward.Length,foodVariants=food.Length,junkVariants=junk.Length,separateDebris=debris.Length,prices=config.Catalog.Select(i=>new{kind=i.Kind.ToString(),i.Name,i.Price}).ToArray()};
        Directory.CreateDirectory("Verification/LootEconomy");File.WriteAllText("Verification/LootEconomy/applied.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
    }
}
