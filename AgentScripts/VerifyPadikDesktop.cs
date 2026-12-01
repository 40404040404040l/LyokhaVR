using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LyokhaVR;

var evidence=new List<object>();
void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
var motor=s.PlayerRoot.GetComponent<DesktopMotor>();var body=s.PlayerRoot.GetComponent<CharacterController>();
var oldBg=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
async Task Press(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(100);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(100);}
void Aim(Vector3 target){var delta=target-s.View.transform.position;motor.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up));float pitch=-Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg;typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,pitch);s.View.transform.localRotation=Quaternion.Euler(pitch,0,0);}
try {
 int first=Time.frameCount;await Task.Delay(250);Check(Time.frameCount>first,"Frames did not advance");
 Check(Mathf.Abs(body.height-1.8f)<.001f&&Mathf.Abs(s.View.transform.localPosition.y-1.68f)<.001f,"Nominal height incorrect");
 Check(UnityEngine.Object.FindObjectsByType<RandomContainerLoot>().Length==3,"Expected three real bins");
 Check(UnityEngine.Object.FindObjectsByType<PhysicalRummageItem>().All(i=>i.PreserveAppearance),"Placeholder rubbish still active");
 Check(motor.transform.position.y>-.1f,"Player fell through entrance floor");
 Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
 motor.Teleport(new Vector3(-5.6f,.04f,2.25f),Quaternion.Euler(0,90,0));
 for(int i=0;i<30;i++){body.Move(Vector3.right*.08f);await Task.Delay(20);}
 Check(motor.transform.position.x< -4.15f,"Closed entrance door did not block movement");
 await Task.Delay(100);Check(motor.AimedAction&&motor.AimedAction.GetComponent<HingedDoor>(),"Desktop did not aim at entrance door");
 var door=motor.AimedAction.GetComponent<HingedDoor>();await Press(Key.E);await Task.Delay(1000);Check(door.IsOpen,"E did not open entrance door");
 for(int i=0;i<24;i++){body.Move(Vector3.right*.08f);await Task.Delay(20);}
 Check(motor.transform.position.x> -3.7f,"Player could not pass opened entrance door");
 door.GetComponent<WorldAction>().Activate();await Task.Delay(1000);Check(!door.IsOpen,"Door did not close again");
 evidence.Add(new{test="entrance-door",keyboardE=true,closedBlocks=true,openPasses=true,closeWorks=true,position=motor.transform.position.ToString("F3")});
 motor.Teleport(new Vector3(8.97f,.04f,20.60f),Quaternion.identity);await Task.Delay(150);
 var shopDoor=UnityEngine.Object.FindObjectsByType<HingedDoor>().First(d=>d.name.Contains("Боковая секция"));
 Aim(shopDoor.GetComponent<Collider>().bounds.center);await Task.Delay(150);
 Check(motor.AimedAction&&motor.AimedAction.GetComponent<HingedDoor>()==shopDoor,"Shop door not reachable by E");
 await Press(Key.E);await Task.Delay(1000);Check(shopDoor.IsOpen,"Shop door did not open");
 for(int i=0;i<25;i++){body.Move(Vector3.forward*.07f);await Task.Delay(20);}
 Check(motor.transform.position.z>21.6f&&motor.transform.position.y>.1f,"Could not step into shop");
 evidence.Add(new{test="shop-entry",doorOpens=true,inside=s.CanShop,position=motor.transform.position.ToString("F3")});
 motor.Teleport(new Vector3(8.7f,.20f,23.7f),Quaternion.Euler(0,90,0));await Task.Delay(200);Check(s.CanShop,"Shop volume did not detect player");
 s.Rules.TickSurvival(90);
 var food=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>!p.Battery&&p.name.Contains("Шоколад"));
 Aim(food.GetComponent<Collider>().bounds.center);await Task.Delay(200);
 Check(motor.AimedAction&&motor.AimedAction.GetComponent<ShopShelfProduct>(),"Food could not be aimed at");food=motor.AimedAction.GetComponent<ShopShelfProduct>();Check(!food.Battery,"Aimed at a battery instead of food");
 int health=s.Rules.State.Health;int cash=s.Rules.State.Cash;await Press(Key.E);Check(!food.Sold&&s.Rules.State.Cash==cash&&s.Rules.State.Health==health,"Insufficient-money purchase changed state");
 for(int i=0;i<4;i++){var item=s.Rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];Check(s.Rules.PickUp(item.Id).Success,"Test sale setup pickup failed");Check(s.Rules.SellItem(item.Id).Success,"Test sale setup failed");}
 cash=s.Rules.State.Cash;await Press(Key.E);Check(food.Sold&&!food.gameObject.activeSelf,"Food did not disappear after purchase");Check(s.Rules.State.Cash==cash-s.Demo.Config.FoodPrice&&s.Rules.State.Health>health,"Food payment/healing mismatch");
 evidence.Add(new{test="shelf-food",keyboardE=true,rejectedWithoutMoney=true,charged=s.Demo.Config.FoodPrice,healthBefore=health,healthAfter=s.Rules.State.Health});
 var another=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>!p.Battery);cash=s.Rules.State.Cash;another.GetComponent<WorldAction>().Activate();Check(!another.Sold&&s.Rules.State.Cash==cash,"Full-health food spent money");
 var battery=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>p.Battery);cash=s.Rules.State.Cash;int count=s.Rules.State.Inventory.Count;battery.GetComponent<WorldAction>().Activate();Check(battery.Sold&&s.Rules.State.Cash==cash-s.Demo.Config.ShopBatteryPrice&&s.Rules.State.Inventory.Count==count+1,"Shelf battery not charged and stored once");
 evidence.Add(new{test="battery-and-full-health",batteryStored=true,fullHealthRefusesFood=true});
 var report=new{passed=true,frames=Time.frameCount-first,evidence};File.WriteAllText("Verification/PADIK/desktop-play.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
} finally { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.settings.backgroundBehavior=oldBg;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;Cursor.lockState=CursorLockMode.None;Cursor.visible=true; }
