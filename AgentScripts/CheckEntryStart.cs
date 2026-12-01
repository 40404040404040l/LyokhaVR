using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using LyokhaVR;
public static class CheckEntryStart
{
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static async Task Until(Func<bool> ready,string message){float end=Time.realtimeSinceStartup+5;while(!ready()&&Time.realtimeSinceStartup<end)await Task.Delay(35);Check(ready(),message);}
 public static async Task<object> Run()
 {
  var room=UnityEngine.Object.FindAnyObjectByType<DetentionRoom>();Check(room&&room.IsMainMenu&&!room.VRMode,"Start desktop main menu");
  Check(GameObject.Find("MainMenu_PADIK_Courtyard")&&!GameObject.Find("Supplied_Avtozak_Interior"),"Menu not in entrance");
  Check(Vector3.Distance(room.PlayerRoot.position,new Vector3(-5.6f,.04f,2.25f))<.01f,"Main-menu spawn differs from game");
  UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().Single(b=>b.name=="RestartGame").onClick.Invoke();
  await Until(()=>SceneManager.GetActiveScene().name=="CourtyardDesktop"&&!GameSceneFlow.IsTransitioning,"New-game transition");
  await Task.Delay(500);var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var item=s.FindObjects.Single(i=>i&&i.FixedKind);
  var w=item.GetComponent<PhysicalWallet>();Check(item.Kind==ItemKind.Wallet&&w.Data!=null&&w.Data.WalletCash>0&&!w.Data.WalletCashTaken,"Guaranteed wallet not initialized");
  var bed=UnityEngine.Object.FindObjectsByType<Renderer>().Single(r=>r.name=="Old abandoned bed.001");
  Check(Vector3.Distance(item.transform.position,new Vector3(-5.48f,.20f,1.39f))<.20f,"Wallet moved away from bed");
  var motor=s.PlayerRoot.GetComponent<DesktopMotor>();var input=motor.gameObject.AddComponent<LyokhaVR.Testing.DesktopSimulationProbe>();input.QueuedEvents=true;
  try
  {
   Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
   var delta=item.GetComponent<Collider>().bounds.center-s.View.transform.position;
   motor.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up));float pitch=-Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg;
   typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,pitch);motor.View.transform.localRotation=Quaternion.Euler(pitch,0,0);
   await Task.Delay(150);input.LeftButton=true;await Task.Delay(90);input.LeftButton=false;await Task.Delay(120);
   Check(motor.CarriedBody==item.Body,"Cannot pick up bed wallet using mouse");
   int cash=s.Rules.State.Cash,amount=w.Data.WalletCash;int apartment=w.Data.OwnerApartment;
   input.Keys=new[]{Key.E};await Task.Delay(80);input.Keys=Array.Empty<Key>();await Task.Delay(400);
   Check(w.Data.WalletCashTaken&&s.Rules.State.Cash==cash+amount,"E did not withdraw wallet money");
   UnityEngine.Object.Destroy(input);motor.ReleaseCarry();SceneManager.LoadScene("CourtyardDesktop");await Task.Delay(700);
   s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();item=s.FindObjects.Single(i=>i&&i.FixedKind);w=item.GetComponent<PhysicalWallet>();
   Check(item.Kind==ItemKind.Wallet&&w.Data.WalletCash>0&&!w.Data.WalletCashTaken,"Fresh game did not restore guaranteed full wallet");
   var report=new{passed=true,mainMenuInEntrance=true,newGameWorks=true,guaranteedWallet=true,walletAtBed=true,mouseGrab=true,keyboardCash=true,amount,apartment,freshGameRestoresWallet=true};
   System.IO.Directory.CreateDirectory("Verification/EntryStart");System.IO.File.WriteAllText("Verification/EntryStart/check.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
  }
  finally{if(input){input.enabled=false;UnityEngine.Object.Destroy(input);}Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
 }
}
