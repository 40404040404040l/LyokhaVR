using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LyokhaVR;
var s=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();
var motor=s.PlayerRoot.GetComponent<DesktopMotor>();var cc=s.PlayerRoot.GetComponent<CharacterController>();
var evidence=new List<object>();void Check(bool b,string m){if(!b)throw new Exception(m);}
var oldBg=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
async Task KeyPress(Key key){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Task.Delay(100);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Task.Delay(100);}
async Task MouseButton(bool down){InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left,down));await Task.Delay(130);}
void Aim(Vector3 target){var delta=target-s.View.transform.position;motor.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up));float pitch=-Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg;typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,pitch);s.View.transform.localRotation=Quaternion.Euler(pitch,0,0);}
int first=Time.frameCount;
try {
 await Task.Delay(1800);Check(Time.frameCount>first,"Not advancing");
 var police=s.GetComponent<TimedPoliceSearch>();police.enabled=false;
 var bins=UnityEngine.Object.FindObjectsByType<RandomContainerLoot>();
 foreach(var bin in bins){Check(bin.SpawnedJunkCount>=35,"Heap too small: "+bin.name+" "+bin.SpawnedJunkCount);Check(bin.UsefulCount>=3,"Missing useful finds in "+bin.name);}
 evidence.Add(new{test="heaps",bins=bins.Select(b=>new{b.name,junk=b.SpawnedJunkCount,useful=b.UsefulCount,kinds=b.LastBatch.Select(k=>k.ToString()).ToArray()}).ToArray()});
 var door=UnityEngine.Object.FindObjectsByType<HingedDoor>().First(d=>d.name=="Door_Steel_InteractiveHinge");
 Check(!door.GetComponentsInChildren<MeshCollider>().Any(),"Door still has non-convex colliders");
 motor.Teleport(new Vector3(-5.5f,.04f,2.25f),Quaternion.Euler(0,90,0));
 for(int i=0;i<55;i++){cc.Move(Vector3.right*.055f);await Task.Delay(20);}
 Check(Mathf.Abs(door.Angle)>25,"Walking into door did not swing hinge");
 Check(motor.transform.position.x> -3.7f,"Body could not push through door");
 evidence.Add(new{test="body-push",angle=door.Angle,player=motor.transform.position.ToString("F3")});
 motor.Teleport(new Vector3(-3.35f,.04f,2.25f),Quaternion.Euler(0,-90,0));
 var leaf=door.GetComponentInChildren<BoxCollider>();
 Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
 Aim(leaf.bounds.center);await Task.Delay(150);await MouseButton(true);
 Check(motor.HeldDoor==door,"LMB did not grip door");
 float previous=door.Angle;Aim(leaf.bounds.center+Vector3.forward*.75f);await Task.Delay(650);await MouseButton(false);
 Check(motor.HeldDoor==null,"Mouse release did not release door");
 Check(Mathf.Abs(Mathf.DeltaAngle(previous,door.Angle))>8,"Mouse grip did not move door");
 evidence.Add(new{test="desktop-grip",before=previous,after=door.Angle});
 motor.Teleport(new Vector3(8.7f,.20f,23.7f),Quaternion.Euler(0,90,0));await Task.Delay(150);
 Check(s.CanShop,"Not in shop");
 var food=UnityEngine.Object.FindObjectsByType<ShopShelfProduct>().First(p=>!p.Battery&&p.ProductName.Contains("Шоколад"));
 // Place this real authored product on the clear side of its shelf for input verification.
 food.transform.position=new Vector3(9.15f,1.45f,23.7f);food.GetComponent<Rigidbody>().position=food.transform.position;
 Aim(food.GetComponent<Collider>().bounds.center);await Task.Delay(160);await MouseButton(true);await MouseButton(false);
 Check(motor.CarriedBody==food.GetComponent<Rigidbody>(),"LMB did not pick up shelf product");
 Check(!food.Sold&&s.Rules.State.Cash==0,"Grab charged or purchased");
 Check(food.InspectionLabel.gameObject.activeSelf&&food.InspectionLabel.text.Contains("HP")&&food.InspectionLabel.text.Contains("руб."),"Missing held product information");
 await KeyPress(Key.E);Check(!food.Sold&&s.Rules.State.Inventory.Count==0,"No-money purchase allowed");
 for(int i=0;i<3;i++){var item=s.Rules.SpawnGroundItem(ItemKind.LargeScrap).Items[0];s.Rules.PickUp(item.Id);s.Rules.SellItem(item.Id);}
 int cash=s.Rules.State.Cash,health=s.Rules.State.Health;await KeyPress(Key.E);
 Check(food.Sold&&food.GetComponent<PhysicalRummageItem>().Stored,"Purchase did not store food");
 Check(s.Rules.State.Cash==cash-food.Price&&s.Rules.State.Health==health,"Purchase healed immediately or charged wrong");
 var bought=s.Rules.State.Inventory.Single(i=>i.Kind==ItemKind.Food);
 Check(!s.Use(bought.Id)&&s.Rules.State.Inventory.Count==1,"Full HP consumed food");
 s.Rules.TickSurvival(180);int hurt=s.Rules.State.Health;Check(s.Use(bought.Id),"Food use failed");
 Check(s.Rules.State.Health==Math.Min(s.Demo.Config.MaxHealth,hurt+food.Healing),"Food heal amount incorrect");
 Check(!s.Use(bought.Id),"Used food twice");
 evidence.Add(new{test="food",gripDoesNotBuy=true,label=food.ProductName,price=food.Price,healing=food.Healing,insufficientCashRejected=true,purchaseStores=true,useHeals=true});
 var cycle=s.GetComponent<CourtyardDayNight>();
 int day=s.Rules.State.MinuteOfDay;Check(!s.Rules.State.IsNight,"Expected day after hunger tick");await Task.Delay(100);
 Check(cycle.StreetLights.All(l=>!l.enabled&&l.intensity==0),"Street lamps not off at day");
 typeof(GameState).GetProperty("TotalMinutes").SetValue(s.Rules.State,21*60);s.Rules.TickSurvival(.01);await Task.Delay(120);
 Check(s.Rules.State.IsNight&&cycle.StreetLights.All(l=>l.enabled&&l.intensity>0),"Street lamps not on at night");
 evidence.Add(new{test="day-night",lamps=cycle.StreetLights.Length,dayOff=true,nightOn=true});
 var report=new{passed=true,frames=Time.frameCount-first,evidence};Directory.CreateDirectory("Verification/GrabUpdate");File.WriteAllText("Verification/GrabUpdate/desktop.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
} finally {InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.QueueStateEvent(Mouse.current,new MouseState());InputSystem.settings.backgroundBehavior=oldBg;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;motor.ReleaseCarry();Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
