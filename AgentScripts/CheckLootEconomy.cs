using System;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using LyokhaVR;

public static class CheckLootEconomy
{
    static void Require(bool value,string message){if(!value)throw new Exception(message);}
    public static async Task<object> Run()
    {
        Require(UnityEditor.EditorApplication.isPlaying,"Enter Play first");
        SceneManager.LoadScene("CourtyardDesktop");await Task.Delay(900);
        var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var bins=UnityEngine.Object.FindObjectsByType<RandomContainerLoot>();
        Require(session&&bins.Length==3,"Courtyard initialization");int frame=Time.frameCount;
        var report=bins.Select(b=>new{b.name,finds=b.LastBatch.Length,food=b.GetComponentsInChildren<PhysicalRummageItem>().Count(i=>i.Kind==ItemKind.TrashApple||i.Kind==ItemKind.TrashBread),debris=b.GetComponentsInChildren<PhysicalRummageItem>().Count(i=>i.RubbishGroup=="SmallDebris")}).ToArray();
        foreach(var bin in bins)
        {
            Require(bin.LastBatch.Length>=5&&bin.LastBatch.Length<=7,"Find count");
            Require(bin.TrashFoodVariants.Length==2,"Food pool");
            Require(!bin.DenseJunkVariants.Any(i=>i.name=="CompleteTrash_085"||i.name=="CompleteTrash_086"),"Old debris group still referenced");
            Require(bin.DenseJunkVariants.Count(i=>i.RubbishGroup=="SmallDebris")==21,"Separate pieces missing");
            Require(bin.FindVariants.Any(i=>i.Kind==ItemKind.PhoneBox),"Phone box missing");
            int foods=bin.GetComponentsInChildren<PhysicalRummageItem>().Count(i=>i.Kind==ItemKind.TrashApple||i.Kind==ItemKind.TrashBread);
            Require(foods>=2&&foods<=5,"Physical food count");
        }
        var food=bins.SelectMany(b=>b.GetComponentsInChildren<PhysicalRummageItem>()).First(i=>i.Kind==ItemKind.TrashApple||i.Kind==ItemKind.TrashBread);
        string id=food.ItemId;Require(session.Rules.PickUp(id).Success,"Food pickup");food.MarkStored();session.SetMenu(true);
        session.Menu.Select(session.Rules.State.Inventory.ToList().FindIndex(i=>i.Id==id));
        var text=UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>().Where(t=>t.gameObject.activeInHierarchy).Select(t=>t.text).ToArray();
        Require(text.Any(t=>t.Contains("Можно съесть.")),"Food card missing");
        Require(!text.Any(t=>t.Contains("-1 HP")||t.Contains("−1 HP")||t.Contains("Восстановит до 0")),"Food consequence leaked");
        int hp=session.Rules.State.Health;Require(session.Use(id),"Food use");Require(session.Rules.State.Health==hp-1,"Food consequence");session.SetMenu(false);
        var target=bins[0];int generation=target.Generation;
        foreach(var item in session.FindObjects.Where(i=>i&&i.IsContainerReward&&target.Contains(i.Body.worldCenterOfMass)).ToArray())item.Body.position+=Vector3.up*4;
        Require(target.UsefulCount==0,"Food blocked empty state");target.Clock.Tick(0,false);target.Clock.Tick(60,false);
        await Task.Delay(350);Require(target.Generation==generation+1,"Refill after rewards gone");Require(Time.frameCount>frame,"Game stalled");
        var result=new{passed=true,bins=report,refill=true,foodCardHidesEffect=true,frames=Time.frameCount-frame};
        System.IO.Directory.CreateDirectory("Verification/LootEconomy");System.IO.File.WriteAllText("Verification/LootEconomy/short-play.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        SceneManager.LoadScene("MainMenuDesktop");return result;
    }
}
