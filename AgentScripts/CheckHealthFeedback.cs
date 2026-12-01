using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using LyokhaVR;

public static class CheckHealthFeedback
{
    static void Require(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Eat(GameRules rules,ItemKind kind)
    {var item=rules.SpawnGroundItem(kind).Items[0];Require(rules.PickUp(item.Id).Success,"Pickup failed");Require(rules.Use(item.Id).Success,"Use failed");}
    public static async Task<object> Run()
    {
        Require(UnityEditor.EditorApplication.isPlaying,"Start Play first");
        SceneManager.LoadScene("CourtyardDesktop");await Task.Delay(600);
        var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var rules=session.Rules;
        var feedback=session.View.GetComponent<PlayerHealthFeedback>();Require(feedback&&feedback.EffectMaterial,"Effect not initialized");
        var material=feedback.EffectMaterial;int frame=Time.frameCount;var rotation=session.View.transform.localRotation;float timeScale=Time.timeScale;
        Require(!feedback.HasEffect,"Effect active at full health");
        rules.Use("missing-item");await Task.Delay(60);Require(!feedback.HasEffect,"Refused use caused effect");
        Eat(rules,ItemKind.TrashApple);await Task.Delay(160);
        float poisonRed=material.GetFloat("_RedStrength"),poisonBlur=material.GetFloat("_BlurStrength");
        Require(poisonRed>.04f&&poisonBlur>.2f,"Poison visual missing");
        var voice=session.View.GetComponents<AudioSource>().FirstOrDefault(s=>s.clip&&s.clip.name=="Original stomach reaction");
        Require(voice&&voice.isPlaying,"Stomach cue missing");var samples=new float[voice.clip.samples];voice.clip.GetData(samples,0);Require(samples.Any(v=>Mathf.Abs(v)>.05f),"Stomach cue silent");
        await Task.Delay(2450);Require(material.GetFloat("_RedStrength")<.015f&&material.GetFloat("_BlurStrength")<.035f,"Poison effect never clears");
        rules.ApplyHazard(HazardKind.Glass);rules.ApplyHazard(HazardKind.Glass);await Task.Delay(1250);
        float twoRed=material.GetFloat("_RedStrength");Require(rules.State.Health==2&&twoRed>.06f&&twoRed<.12f,"2 HP border");Require(material.GetFloat("_BlurStrength")<.02f,"2 HP blurred");
        rules.ApplyHazard(HazardKind.Glass);await Task.Delay(1250);
        float oneRed=material.GetFloat("_RedStrength"),oneBlur=material.GetFloat("_BlurStrength");
        Require(rules.State.Health==1&&oneRed>twoRed&&oneBlur>.25f,"1 HP effect");Require(voice.clip.name=="Original pain reaction","Pain cue missing");
        session.SetMenu(true);await Task.Delay(60);Require(material.GetFloat("_BlurStrength")==0,"Inventory text blurred");session.SetMenu(false);
        Eat(rules,ItemKind.Medkit);await Task.Delay(1700);Require(rules.State.Health==5&&!feedback.HasEffect,"Healing does not clear effects");
        Require(Quaternion.Angle(rotation,session.View.transform.localRotation)<.01f&&Time.timeScale==timeScale,"Camera or time scale changed");
        var result=new{passed=true,frames=Time.frameCount-frame,poisonRed,poisonBlur,twoHpRed=twoRed,oneHpRed=oneRed,oneHpBlur=oneBlur,healingClears=true,inventorySharp=true,trackingUntouched=true,originalAudio=true};
        System.IO.Directory.CreateDirectory("Verification/HealthFeedback");System.IO.File.WriteAllText("Verification/HealthFeedback/desktop.json",Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
        SceneManager.LoadScene("MainMenuDesktop");return result;
    }
}
