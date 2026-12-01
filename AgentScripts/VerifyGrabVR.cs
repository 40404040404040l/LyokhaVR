using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using LyokhaVR;
var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var cc=s.PlayerRoot.GetComponent<CharacterController>();
var origin=s.PlayerRoot.GetComponent<XROrigin>();var tracking=origin.CameraFloorOffsetObject.transform;
var sim=UnityEngine.Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator;var xr=sim.AddComponent<XRSimulationProbe>();
var right=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First(h=>h.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Right")));
void Check(bool b,string m){if(!b)throw new Exception(m);}
void Teleport(Vector3 p,float yaw){cc.enabled=false;s.PlayerRoot.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));cc.enabled=true;}
void Away(){xr.LeftPosition=tracking.InverseTransformPoint(s.View.transform.position-s.View.transform.right*.3f);xr.RightPosition=tracking.InverseTransformPoint(s.View.transform.position+s.View.transform.right*.3f);}
async Task HandAt(Vector3 p){xr.RightPosition=tracking.InverseTransformPoint(p);await Task.Delay(160);xr.RightPosition+=tracking.InverseTransformVector(p-right.transform.position);await Task.Delay(160);}
var evidence=new List<object>();int first=Time.frameCount;
try {
 s.GetComponent<TimedPoliceSearch>().enabled=false;await Task.Delay(300);Away();
 Teleport(new Vector3(-5.0f,.04f,2.25f),90);Away();
 var door=UnityEngine.Object.FindObjectsByType<HingedDoor>().First(d=>d.name=="Door_Steel_InteractiveHinge");var panel=door.GetComponentInChildren<BoxCollider>();
 await HandAt(panel.bounds.center);xr.RightGrip=true;await Task.Delay(200);Check(door.Grab.isSelected,"VR grip did not select hinged door");
 float before=door.Angle;xr.RightPosition+=tracking.InverseTransformVector(Vector3.right*.55f);await Task.Delay(650);
 Check(Mathf.Abs(door.Angle-before)>20,"Moving hand did not rotate door");xr.RightGrip=false;await Task.Delay(150);Check(!door.Grab.isSelected,"Grip release failed");
 evidence.Add(new{test="VR-door-grip",before,after=door.Angle});Away();
 // Normal stick movement uses the same CharacterController body-push callback.
 xr.LeftMove=Vector2.up;await Task.Delay(1100);xr.LeftMove=Vector2.zero;await Task.Delay(120);Check(s.PlayerRoot.position.x> -3.7f,"XR stick could not push through door");
 evidence.Add(new{test="XR-door-passage",position=s.PlayerRoot.position.ToString("F3")});
 Teleport(new Vector3(8.98f,.04f,20.65f),0);Away();await Task.Delay(150);
 var shopDoor=UnityEngine.Object.FindObjectsByType<HingedDoor>().First(d=>d.name.Contains("\u0411\u043e\u043a\u043e\u0432\u0430\u044f"));
 await HandAt(shopDoor.GetComponentInChildren<BoxCollider>().bounds.center);xr.RightGrip=true;await Task.Delay(200);Check(shopDoor.Grab.isSelected,"VR shop door grip failed");
 xr.RightPosition+=tracking.InverseTransformVector(Vector3.forward*.65f);await Task.Delay(800);Check(Mathf.Abs(shopDoor.Angle)>30,"VR shop door did not swing");
 xr.RightGrip=false;await Task.Delay(130);Away();xr.LeftMove=Vector2.up;await Task.Delay(900);xr.LeftMove=Vector2.zero;await Task.Delay(100);Check(s.CanShop,"XR player did not enter store through its door");
 evidence.Add(new{test="VR-shop-door",gripOpens=true,stickEnters=true,angle=shopDoor.Angle});
 Teleport(new Vector3(8.7f,.20f,23.7f),90);Away();await Task.Delay(150);
 var food=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>!p.Battery&&p.ProductName.Contains("Шоколад"));var physical=food.GetComponent<PhysicalRummageItem>();
 physical.Body.position=new Vector3(9.15f,1.4f,23.7f);await Task.Delay(100);await HandAt(physical.Body.worldCenterOfMass);
 xr.RightGrip=true;await Task.Delay(300);Check(physical.Grab.isSelected,"Grip did not grab shelf food");
 Check(!food.Sold&&s.Rules.State.Cash==0&&food.InspectionLabel.gameObject.activeSelf,"Grip bought food or label missing");
 xr.RightTrigger=true;await Task.Delay(150);xr.RightTrigger=false;await Task.Delay(100);Check(!food.Sold&&s.Rules.State.Cash==0,"Purchase succeeded without funds");
 for(int i=0;i<3;i++){var sale=s.Rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];s.Rules.PickUp(sale.Id);s.Rules.SellItem(sale.Id);}
 int cash=s.Rules.State.Cash,hp=s.Rules.State.Health;xr.RightTrigger=true;await Task.Delay(180);xr.RightTrigger=false;xr.RightGrip=false;await Task.Delay(150);
 Check(food.Sold&&physical.Stored,"VR trigger did not buy held food");Check(s.Rules.State.Cash==cash-food.Price&&s.Rules.State.Health==hp,"Wrong charge or healed at purchase");
 evidence.Add(new{test="VR-food",gripInspects=true,triggerBuys=true,price=food.Price,healsOnPurchase=false});Away();
 xr.LeftMenuButton=true;await Task.Delay(120);xr.LeftMenuButton=false;await Task.Delay(120);Check(s.MenuOpen,"X inventory failed");
 var bought=s.Rules.State.Inventory.First(i=>i.Kind==ItemKind.Food);s.Rules.TickSurvival(180);s.Menu.Select(0);
 var use=UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name=="UseSelected");Check(use.interactable,"Use food button disabled");use.onClick.Invoke();
 Check(!s.Rules.State.Inventory.Any(i=>i.Id==bought.Id),"Menu did not consume food");evidence.Add(new{test="VR-inventory",foodUseButton=true});
 xr.LeftMenuButton=true;await Task.Delay(120);xr.LeftMenuButton=false;await Task.Delay(120);Check(!s.MenuOpen,"Close inventory failed");
 var report=new{passed=true,frames=Time.frameCount-first,controllerFrames=xr.AppliedFrames,headsetTested=false,evidence};Directory.CreateDirectory("Verification/GrabUpdate");File.WriteAllText("Verification/GrabUpdate/vr.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
} finally {xr.LeftMove=Vector2.zero;xr.RightGrip=false;xr.RightTrigger=false;xr.LeftMenuButton=false;UnityEngine.Object.Destroy(xr);}
