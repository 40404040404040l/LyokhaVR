using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using LyokhaVR;

void Check(bool ok,string why){if(!ok)throw new Exception(why);}
var evidence=new List<object>();var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
var origin=s.PlayerRoot.GetComponent<XROrigin>();var tracking=origin.CameraFloorOffsetObject.transform;
var simulator=UnityEngine.Object.FindAnyObjectByType<LyokhaVR.VRSimulatorAvailability>().Simulator;
var xr=simulator.AddComponent<XRSimulationProbe>();var right=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First(h=>h.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Right")));
var cc=s.PlayerRoot.GetComponent<CharacterController>();
void Teleport(Vector3 p,float yaw=0){cc.enabled=false;s.PlayerRoot.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));cc.enabled=true;}
void Away(){xr.LeftPosition=tracking.InverseTransformPoint(s.View.transform.position-s.View.transform.right*.3f);xr.RightPosition=tracking.InverseTransformPoint(s.View.transform.position+s.View.transform.right*.3f);}
async Task HandAt(Vector3 point){xr.RightPosition=tracking.InverseTransformPoint(point);await Task.Delay(150);xr.RightPosition+=tracking.InverseTransformVector(point-right.transform.position);await Task.Delay(150);}
int first=Time.frameCount;float oldScale=Time.timeScale;
try {
 await Task.Delay(300);Away();xr.LeftMove=Vector2.up;await Task.Delay(300);xr.LeftMove=Vector2.zero;await Task.Delay(150);
 Check(Mathf.Abs(cc.height-1.8f)<.035f,"VR moving collision body does not remain 180cm with nominal tracked eyes");
 evidence.Add(new{test="height",body=cc.height,eye=s.View.transform.position.y-s.PlayerRoot.position.y,frames=Time.frameCount-first});
 Teleport(new Vector3(-5.25f,.04f,2.25f),90);Away();
 var door=UnityEngine.Object.FindObjectsByType<HingedDoor>().First(d=>d.name=="Door_Steel");
 await HandAt(door.GetComponent<Collider>().bounds.center-Vector3.right*.12f);
 xr.RightGrip=true;await Task.Delay(200);xr.RightGrip=false;await Task.Delay(950);Check(door.IsOpen,"VR grip did not open door");
 Away();xr.LeftMove=Vector2.up;await Task.Delay(1100);xr.LeftMove=Vector2.zero;await Task.Delay(100);Check(s.PlayerRoot.position.x> -3.7f,"Actual XR thumbstick could not cross opened doorway");
 evidence.Add(new{test="door-grip-and-stick",opens=true,passes=true,position=s.PlayerRoot.position.ToString("F3")});
 Teleport(new Vector3(2f,.04f,2.03f),90);Away();await Task.Delay(200);
 var bin=UnityEngine.Object.FindObjectsByType<RandomContainerLoot>().First(b=>b.name.Contains("Rusty"));var item=s.FindObjects.First(i=>i&&bin.Contains(i.Body.worldCenterOfMass)&&i.Kind!=ItemKind.LargeScrap);
 item.Body.useGravity=false;item.Body.position=new Vector3(2.90f,1.03f,2.03f);item.Body.linearVelocity=Vector3.zero;await Task.Delay(150);
 Check(s.Demo.IsExposed(item),"Prepared topmost real find must be physically exposed");
 await HandAt(item.Body.worldCenterOfMass);xr.RightGrip=true;await Task.Delay(250);Check(item.Grab.isSelected,"Actual simulated grip did not hold real trash model");
 int before=s.Rules.State.Inventory.Count;xr.RightTrigger=true;await Task.Delay(180);xr.RightTrigger=false;xr.RightGrip=false;await Task.Delay(180);Check(item.Stored&&s.Rules.State.Inventory.Count==before+1,"Trigger did not stash held find inside real bin");Away();
 evidence.Add(new{test="real-trash",gripSelects=true,triggerStoresInsideBin=true,kind=item.Kind.ToString(),prefab=item.name});
 xr.LeftMenuButton=true;await Task.Delay(140);xr.LeftMenuButton=false;await Task.Delay(150);Check(s.MenuOpen,"X did not open inventory");xr.LeftMenuButton=true;await Task.Delay(140);xr.LeftMenuButton=false;await Task.Delay(150);Check(!s.MenuOpen,"X did not close inventory");
 xr.RightFlashlightButton=true;await Task.Delay(140);xr.RightFlashlightButton=false;await Task.Delay(150);Check(s.Rules.State.FlashlightOn,"A did not toggle lamp");
 Teleport(new Vector3(8.7f,.20f,23.7f),90);Away();s.Rules.TickSurvival(90);
 for(int i=0;i<4;i++){var sale=s.Rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];Check(s.Rules.PickUp(sale.Id).Success,"VR sale setup failed");Check(s.Rules.SellItem(sale.Id).Success,"VR sale setup sale failed");}
 var food=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>!p.Battery&&p.name.Contains("Шоколад"));int cash=s.Rules.State.Cash;int health=s.Rules.State.Health;
 await HandAt(food.GetComponent<Collider>().bounds.center);xr.RightGrip=true;await Task.Delay(250);xr.RightGrip=false;await Task.Delay(200);Check(food.Sold&&s.Rules.State.Cash==cash-30&&s.Rules.State.Health>health,"Actual VR grip did not buy food once");Away();
 evidence.Add(new{test="VR-shop-and-buttons",gripBuysFood=true,charged=30,heals=true,XInventory=true,AFlashlight=true});
 // Exhaust one real bin and advance game time, leaving thrown/removed useful finds alive.
 foreach(var find in s.FindObjects.Where(i=>i&&!i.Stored&&bin.Contains(i.Body.worldCenterOfMass))){find.Body.isKinematic=true;find.Body.position=new Vector3(1f,1,8f);}
 await Task.Delay(150);Check(bin.UsefulCount==0,"Bin not exhausted");Check(Math.Abs(bin.Clock.Delay-60)<.01,"Refill delay is not one minute");
 int generation=bin.Generation;float start=Time.time;Time.timeScale=8;
 for(int i=0;i<90&&bin.Generation==generation;i++)await Task.Delay(150);
 Time.timeScale=oldScale;Check(bin.Generation==generation+1&&bin.UsefulCount>0,"Exhausted real bin did not refill after one game minute");
 evidence.Add(new{test="container-refill",delay=bin.Clock.Delay,gameSeconds=Time.time-start,generation=bin.Generation,useful=bin.UsefulCount});
 var report=new{passed=true,frames=Time.frameCount-first,controllerFrames=xr.AppliedFrames,headsetTested=false,evidence};File.WriteAllText("Verification/PADIK/vr-play.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
} finally {Time.timeScale=oldScale;xr.LeftMove=Vector2.zero;xr.RightGrip=false;xr.RightTrigger=false;xr.LeftMenuButton=false;xr.RightFlashlightButton=false;UnityEngine.Object.Destroy(xr);}
