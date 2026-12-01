using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class CheckTactileUI
{
 static XRSimulationProbe input;static Transform tracking;static Camera view;static XRPokeInteractor poke;static NearFarInteractor near;
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static async Task Until(Func<bool> condition,string message)
 {float end=Time.realtimeSinceStartup+4;while(!condition()&&Time.realtimeSinceStartup<end)await Task.Delay(40);Check(condition(),message);}
 static async Task Devices(Transform player,Camera camera)
 {
  view=camera;tracking=player.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  await Until(()=>player.GetComponentsInChildren<XRPokeInteractor>(true).Length>=2,"Poke tips missing");
  input=UnityEngine.Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator.AddComponent<XRSimulationProbe>();
  poke=player.GetComponentsInChildren<XRPokeInteractor>(true).First(h=>h.GetComponentsInParent<Transform>(true).Any(t=>t.name.Contains("Right")));
  near=player.GetComponentsInChildren<NearFarInteractor>(true).First(h=>h.GetComponentsInParent<Transform>(true).Any(t=>t.name.Contains("Right")));
  await Until(()=>input.AppliedFrames>5,"Simulator frames missing");
 }
 static async Task Tip(Vector3 point,Quaternion rotation)
 {
  input.RightRotation=Quaternion.Inverse(tracking.rotation)*rotation;
  input.RightPosition=tracking.InverseTransformPoint(point-rotation*Vector3.forward*.13f);
  await Task.Delay(130);
  input.RightPosition+=tracking.InverseTransformVector(point-poke.GetAttachTransform(null).position);await Task.Delay(90);
 }
 static async Task<float> Press(string name,Action after=null)
 {
  var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name==name);
  int count=0;UnityEngine.Events.UnityAction record=()=>count++;button.onClick.AddListener(record);
  var center=button.transform.TransformPoint(((RectTransform)button.transform).rect.center);var normal=button.transform.forward;
  var rotation=Quaternion.LookRotation(normal,button.transform.up);
  await Tip(center-normal*.06f,rotation);
  var offset=tracking.InverseTransformVector(poke.GetAttachTransform(null).position-tracking.TransformPoint(input.RightPosition));
  bool highlighted=false;float travel=0;
  for(int i=0;i<=24;i++)
  {
   input.RightPosition=tracking.InverseTransformPoint(center+normal*Mathf.Lerp(-.045f,.004f,i/24f))-offset;
   await Task.Delay(35);highlighted|=button.GetComponent<TactileButton>().Highlighted;
   travel=Mathf.Max(travel,button.GetComponent<TactileButton>().Depression);
  }
  Check(highlighted,"Touch did not highlight "+name);await Task.Delay(350);
  Check(count==1,"Poke must click exactly once while held: "+name+" got "+count);
  after?.Invoke();await Tip(center-normal*.07f,rotation);button.onClick.RemoveListener(record);
  return travel;
 }
 static async Task Menu(){input.LeftMenuButton=true;await Task.Delay(110);input.LeftMenuButton=false;await Task.Delay(150);}
 public static async Task<object> Run()
 {
  var room=UnityEngine.Object.FindAnyObjectByType<DetentionRoom>();Check(room&&room.IsMainMenu,"Start MainMenuVR");
  await Devices(room.PlayerRoot,room.View);int first=Time.frameCount;
  input.HeadRotation=Quaternion.Inverse(tracking.rotation)*Quaternion.LookRotation(room.UI.MenuPanel.transform.position-view.transform.position);await Task.Delay(180);
  float depression=await Press("PreviewPolice");Check(depression>.1f,"Key did not move before click");
  // Ray/trigger remains available on the same physical control.
  var preview=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="PreviewFire");
  var target=preview.transform.TransformPoint(((RectTransform)preview.transform).rect.center);
  input.RightPosition=tracking.InverseTransformPoint(view.transform.position+view.transform.right*.20f-view.transform.up*.15f);
  input.RightRotation=Quaternion.Inverse(tracking.rotation)*Quaternion.LookRotation(target-(tracking.TransformPoint(input.RightPosition)),Vector3.up);
  await Until(()=>{
   var hand=view.transform.position+view.transform.right*.20f-view.transform.up*.15f+view.transform.right*(Mathf.Sin(Time.unscaledTime*10)*.0002f);
   input.RightPosition=tracking.InverseTransformPoint(hand);
   input.RightRotation=Quaternion.Inverse(tracking.rotation)*Quaternion.LookRotation(target-hand,Vector3.up);
   return near.TryGetCurrentUIRaycastResult(out var h)&&h.gameObject&&h.gameObject.transform.IsChildOf(preview.transform);
  },"Ray fallback blocked");
  int ray=0;UnityEngine.Events.UnityAction rayCount=()=>ray++;preview.onClick.AddListener(rayCount);
  input.RightTrigger=true;await Task.Delay(120);input.RightTrigger=false;await Task.Delay(120);Check(ray==1,"Ray fallback duplicate click");
  // Grab only the dedicated handle, move the panel, and release.
  var skin=room.UI.MenuPanel.GetComponent<TactilePanel>();var old=room.UI.MenuPanel.transform.parent.position;
  var handle=skin.HandleCollider.bounds.center;await Tip(handle+Vector3.forward*.13f,Quaternion.identity);
  input.RightPosition=tracking.InverseTransformPoint(handle);input.RightRotation=Quaternion.Inverse(tracking.rotation);await Task.Delay(180);
  input.RightGrip=true;await Task.Delay(220);Check(skin.HandleGrab.isSelected,"Grip did not grab panel handle");
  input.RightPosition+=Vector3.right*.12f;await Task.Delay(200);input.RightGrip=false;await Task.Delay(140);
  Check(Vector3.Distance(old,room.UI.MenuPanel.transform.parent.position)>.07f,"Grab did not move board");
  var released=room.UI.MenuPanel.transform.parent.position;input.HeadRotation=Quaternion.Euler(0,35,0);await Task.Delay(180);
  Check(Vector3.Distance(released,room.UI.MenuPanel.transform.parent.position)<.002f,"Released board follows head");
  UnityEngine.Object.Destroy(input);
  SceneManager.LoadScene("CourtyardVR");await Task.Delay(1000);
  var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();await Until(()=>s.Menu!=null,"Menu loading");await Devices(s.PlayerRoot,s.View);
  var battery=s.Rules.SpawnGroundItem(ItemKind.Battery).Items.Single();s.Rules.PickUp(battery.Id);float charge=s.Rules.State.BatterySeconds;
  await Menu();Check(s.MenuOpen,"X opens organizer");await Press("ItemSlot0");await Press("UseSelected");
  Check(s.Rules.State.Inventory.Count==0&&s.Rules.State.BatterySeconds>charge,"Touch use did not consume battery");
  await Menu();var cc=s.PlayerRoot.GetComponent<CharacterController>();cc.enabled=false;
  s.PlayerRoot.SetPositionAndRotation(s.SalePoint.position+new Vector3(0,0,.95f),Quaternion.Euler(0,180,0));cc.enabled=true;
  input.HeadPosition=Vector3.zero;input.HeadRotation=Quaternion.identity;await Task.Delay(150);
  var phone=s.Rules.SpawnGroundItem(ItemKind.Phone).Items.Single();s.Rules.PickUp(phone.Id);int money=s.Rules.State.Cash;
  await Menu();Check(s.Menu.IsTrading&&!s.Menu.Panel.GetComponent<TactilePanel>().HandleGrab.enabled,"Terminal must stay mounted");
  await Press("ItemSlot0");await Press("SellSelected");Check(s.Rules.State.Cash==money+phone.Price,"Touch sale failed");
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>().Length==1,"Duplicate EventSystem");
  var report=new{passed=true,frames=Time.frameCount-first,headsetTested=false,pokeHighlight=true,depression,singleClickWhileHeld=true,rayFallback=true,gripMovesBoard=true,releasedBoardStatic=true,pokeUsesBattery=true,pokeSellsItem=true,terminalMounted=true};
  System.IO.Directory.CreateDirectory("Verification/TactileUI");System.IO.File.WriteAllText("Verification/TactileUI/check.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
  input.RightGrip=input.RightTrigger=false;UnityEngine.Object.Destroy(input);return report;
 }
}
