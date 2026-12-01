using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class CheckSpatialVRUI
{
 static XRSimulationProbe input;
 static Camera view;
 static Transform tracking;
 static NearFarInteractor right;
 
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static async Task Devices(Transform player,Camera camera)
 {
  view=camera;tracking=player.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  var simulator=UnityEngine.Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator;
  input=simulator.AddComponent<XRSimulationProbe>();
  for(int attempt=0;attempt<40;attempt++)
  {
   right=player.GetComponentsInChildren<NearFarInteractor>(true).FirstOrDefault(h=>h.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Right")));
   if(right)break;
   await Task.Delay(100);
  }
  Check(right,"Rig did not finish creating controllers");
  var readyUntil=Time.realtimeSinceStartup+3;
  while(input.AppliedFrames<5&&Time.realtimeSinceStartup<readyUntil)await Task.Delay(40);
  Check(input.enabled&&input.AppliedFrames>=5,"Official simulator has not advanced");
 }
 static async Task Button(string name)
 {
  var button=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).First(b=>b.name==name);
  Check(button.interactable,"Disabled button "+name);
  var target=button.transform.TransformPoint(((RectTransform)button.transform).rect.center);
  var deadline=Time.realtimeSinceStartup+2.5f;
  while(true)
  {
   var hand=view.transform.position+view.transform.right*.22f-view.transform.up*.18f;
   input.RightPosition=tracking.InverseTransformPoint(hand);
   input.RightRotation=Quaternion.Inverse(tracking.rotation)*Quaternion.LookRotation(target-hand,Vector3.up);
   await Task.Delay(30);
   if(right.TryGetCurrentUIRaycastResult(out var hit)&&hit.gameObject&&hit.gameObject.transform.IsChildOf(button.transform))break;
   Check(Time.realtimeSinceStartup<deadline,"UI ray blocked at "+name+"; target "+target+"; origin "+right.transform.position);
  }
  input.RightTrigger=true;await Task.Delay(120);input.RightTrigger=false;await Task.Delay(160);
 }
 static async Task Menu(){input.LeftMenuButton=true;await Task.Delay(100);input.LeftMenuButton=false;await Task.Delay(150);}
 static async Task Still(Transform panel)
 {
  var p=panel.position;var r=panel.rotation;var hp=input.HeadPosition;var hr=input.HeadRotation;var cameraRotation=view.transform.rotation;
  input.HeadRotation=hr*Quaternion.Euler(12,50,0);input.HeadPosition=hp+new Vector3(.12f,0,0);var deadline=Time.realtimeSinceStartup+3;
  while(Quaternion.Angle(cameraRotation,view.transform.rotation)<20&&Time.realtimeSinceStartup<deadline)await Task.Delay(40);
  Check(Quaternion.Angle(cameraRotation,view.transform.rotation)>20,"Head input did not advance");
  Check(Vector3.Distance(panel.position,p)<.001f&&Quaternion.Angle(panel.rotation,r)<.05f,"Panel follows head");
  input.HeadPosition=hp;input.HeadRotation=hr;await Task.Delay(120);
 }
 public static async Task<object> Run()
 {
  int first=Time.frameCount;
  var room=UnityEngine.Object.FindAnyObjectByType<DetentionRoom>();Check(room&&room.IsMainMenu&&room.VRMode,"Start MainMenuVR first");
  await Devices(room.PlayerRoot,room.View);
  await Still(room.UI.MenuPanel.transform.parent);
  await Button("PreviewPolice");Check(room.UI.GetComponents<AudioSource>().Any(a=>a.isPlaying),"Siren preview did not play");
  await Button("RestartGame");await Task.Delay(900);
  var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();Check(session&&session.Demo.VRMode,"New-game controller button failed");
  await Devices(session.PlayerRoot,session.View);
  Check(UnityEngine.Object.FindObjectsByType<EventSystem>().Length==1,"Duplicate EventSystem after transition");
  var wrist=UnityEngine.Object.FindAnyObjectByType<VRWristHUD>();
  Check(wrist&&wrist.Watch&&wrist.Watch.gameObject.activeInHierarchy,"Tracked wrist display missing");
  Check(!wrist.Watch.IsChildOf(view.transform),"Watch attached to camera");
  await Still(wrist.Watch);
  var before=wrist.Watch.position;input.LeftPosition+=Vector3.left*.12f;await Task.Delay(150);
  Check(Vector3.Distance(before,wrist.Watch.position)>.08f,"Watch does not follow left hand");
  var kit=session.Rules.SpawnGroundItem(ItemKind.Medkit).Items.Single();session.Rules.PickUp(kit.Id);session.Rules.ApplyHazard(HazardKind.Glass);
  await Task.Delay(90);Check(wrist.HealthText.text.Contains("4/5"),"Watch HP not refreshed");
  await Menu();Check(session.MenuOpen&&!session.Menu.IsTrading,"X did not open pockets");
  await Still(session.Menu.Root);
  Check(!session.Menu.GetComponentsInChildren<Transform>(true).Any(t=>t.name=="ToggleLamp"),"Flashlight UI still present");
  await Button("ItemSlot0");await Button("UseSelected");Check(session.Rules.State.Health==5&&session.Rules.State.Inventory.Count==0,"Ray + trigger did not use medkit");
  input.RightFlashlightButton=true;await Task.Delay(100);input.RightFlashlightButton=false;await Task.Delay(120);Check(session.Flashlight.enabled,"A flashlight binding lost");
  await Menu();
  var cc=session.PlayerRoot.GetComponent<CharacterController>();cc.enabled=false;
  session.PlayerRoot.SetPositionAndRotation(session.SalePoint.position+new Vector3(0,0,1.65f),Quaternion.Euler(0,180,0));cc.enabled=true;
  input.HeadPosition=Vector3.zero;input.HeadRotation=Quaternion.identity;await Task.Delay(200);
  Check(session.CanTrade,"Trade setup outside radius");
  var phone=session.Rules.SpawnGroundItem(ItemKind.Phone).Items.Single();session.Rules.PickUp(phone.Id);int cash=session.Rules.State.Cash;
  await Menu();Check(session.Menu.IsTrading,"Counter did not open sale UI");
  Check(Vector3.Distance(session.Menu.Root.position,session.TradePanelAnchor.position)<.001f,"Sale UI not anchored at counter");
  await Still(session.Menu.Root);
  await Button("ItemSlot0");await Button("SellSelected");
  Check(session.Rules.State.Cash==cash+phone.Price&&session.Rules.State.Inventory.Count==0,"Controller sale failed");
  await Button("PocketsTab");Check(!session.Menu.IsTrading,"Cannot use pockets at counter");await Menu();
  // Trigger the real warning transition. Its identity stays off the watch until resolved.
  var search=session.GetComponent<TimedPoliceSearch>();search.Cycle.Tick(search.Cycle.Remaining+.01);await Task.Delay(150);
  Check(wrist.AlertText.text.Contains("СИРЕНА")&&!wrist.AlertText.text.Contains("Полиция"),"Warning not on wrist or reveals service");
  session.EndPoliceSearch("Проверка интерфейса автозака");await Task.Delay(900);
  room=UnityEngine.Object.FindAnyObjectByType<DetentionRoom>();Check(room&&!room.IsMainMenu,"Detention scene not loaded");
  await Devices(room.PlayerRoot,room.View);await Menu();Check(room.MenuOpen,"X did not open detention menu");
  await Still(room.UI.MenuPanel.transform.parent);await Button("CloseRoomMenu");Check(!room.MenuOpen,"Detention close button failed");
  await Menu();
  var report=new{passed=true,frames=Time.frameCount-first,headsetTested=false,mainMenuWorldFixed=true,wristFollowsHand=true,watchHpUpdated=true,inventoryWorldFixed=true,rayTriggerUse=true,flashlightControllerOnly=true,counterWorldFixed=true,rayTriggerSale=true,warningOnWrist=true,detentionWorldFixed=true,oneEventSystem=true};
  System.IO.Directory.CreateDirectory("Verification/SpatialVRUI");System.IO.File.WriteAllText("Verification/SpatialVRUI/check.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
  input.LeftMenuButton=input.RightTrigger=input.RightFlashlightButton=false;
  UnityEngine.Object.Destroy(input);return report;
 }
}
