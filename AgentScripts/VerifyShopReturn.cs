using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LyokhaVR;
var s=Object.FindAnyObjectByType<CourtyardSession>();var m=s.PlayerRoot.GetComponent<DesktopMotor>();s.GetComponent<TimedPoliceSearch>().enabled=false;
var previousBg=InputSystem.settings.backgroundBehavior;var previousInput=InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
void Check(bool b,string why){if(!b)throw new Exception(why);}
async Task Click(){InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(MouseButton.Left,true));await Task.Delay(110);InputSystem.QueueStateEvent(Mouse.current,new MouseState());await Task.Delay(110);}
void Aim(Vector3 p){var direction=p-s.View.transform.position;m.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(direction,Vector3.up));float pitch=-Mathf.Asin(direction.normalized.y)*Mathf.Rad2Deg;typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(m,pitch);s.View.transform.localRotation=Quaternion.Euler(pitch,0,0);}
try {
 m.Teleport(new Vector3(8.7f,.20f,23.7f),Quaternion.Euler(0,90,0));Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;await Task.Delay(200);
 var p=Object.FindObjectsByType<ShopShelfProduct>().First(p=>p.ProductName=="Шоколад");var item=p.GetComponent<PhysicalRummageItem>();var shelf=item.Body.position;
 item.Body.position=s.View.transform.position+Vector3.right*.65f-Vector3.up*.2f;Aim(item.Body.position);await Task.Delay(130);await Click();Check(m.CarriedBody==item.Body,"Did not pick up product");
 await Click();await Task.Delay(600);Check(Vector3.Distance(item.Body.position,shelf)<.01f&&item.Body.isKinematic&&!p.Sold,"Unpaid food did not return to shelf");
 var water=Object.FindObjectsByType<ShopShelfProduct>().First(p=>p.name=="ShelfProduct_0_Вода");Check(water.ProductName=="Вода"&&water.Price==15&&water.Healing==1,"Wrong compound product name");
 item.Body.position=s.View.transform.position+s.View.transform.forward*.65f;Aim(item.Body.position);await Task.Delay(130);await Click();
 var money=s.Rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];s.Rules.PickUp(money.Id);s.Rules.SellItem(money.Id);
 Check(p.PurchaseToInventory(),"Could not buy held product");string id=item.ItemId;Check(s.Drop(id),"Could not drop owned food");
 Check(!item.Stored&&!item.Body.isKinematic&&item.Body.useGravity,"Dropped food did not become physical");
 await Task.Delay(800);Aim(item.Body.position);await Task.Delay(100);await Click();Check(m.CarriedBody==item.Body,"Could not re-grab dropped food under shop ceiling");Check(s.Demo.TryStore(item),"Could not re-store owned food");
 Check(s.Rules.State.Cash==85-p.Price,"Owned item charged twice");
 var door=Object.FindObjectsByType<HingedDoor>().First(d=>d.name.Contains("Боковая"));var point=door.GetComponentInChildren<BoxCollider>().bounds.center;door.BeginDesktopGrab(point);door.MoveDesktopGrab(point+Vector3.forward*.65f);await Task.Delay(1000);door.EndDesktopGrab();Check(Mathf.Abs(door.Angle)>40,"Shop door does not open");
 var report=new{passed=true,unpaidReturns=true,correctProductNames=true,paidCanDropAndRegrab=true,chargedOnce=true,shopDoorAngle=door.Angle};Directory.CreateDirectory("Verification/GrabUpdate");File.WriteAllText("Verification/GrabUpdate/shop-return.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
} finally {InputSystem.QueueStateEvent(Mouse.current,new MouseState());InputSystem.settings.backgroundBehavior=previousBg;InputSystem.settings.editorInputBehaviorInPlayMode=previousInput;m.ReleaseCarry();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
