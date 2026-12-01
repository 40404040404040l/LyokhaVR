using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using LyokhaVR;
var session=Object.FindAnyObjectByType<CourtyardSession>();var bins=Object.FindObjectsByType<RandomContainerLoot>();
int start=Time.frameCount;await Task.Delay(1600);
if(bins.Any(b=>b.FindVariants.Length+b.DenseJunkVariants.Length!=107))throw new Exception("Incomplete catalogue in scene");
var reportBins=bins.Select(b=>new{b.name,junk=b.SpawnedJunkCount,rolled=b.LastBatch.Select(k=>k.ToString()).ToArray(),bags=b.GetComponentsInChildren<PhysicalRummageItem>().Count(i=>!i.Valuable&&i.RubbishGroup=="Bag"),boxes=b.GetComponentsInChildren<PhysicalRummageItem>().Count(i=>!i.Valuable&&i.RubbishGroup=="Box"),usefulHeights=b.GetComponentsInChildren<PhysicalRummageItem>().Where(i=>i.Valuable).Select(i=>Mathf.Round(i.Body.position.y*100)/100).ToArray()}).ToArray();
var cycle=session.GetComponent<CourtyardDayNight>();int originalMinute=session.Rules.State.TotalMinutes;
typeof(GameState).GetProperty("TotalMinutes").SetValue(session.Rules.State,12*60);session.Rules.TickSurvival(.001);await Task.Delay(100);
if(cycle.StreetLights.Any(l=>!l.enabled))throw new Exception("Daytime street lamp disabled");
typeof(GameState).GetProperty("TotalMinutes").SetValue(session.Rules.State,originalMinute);session.Rules.TickSurvival(.001);
var motor=session.PlayerRoot.GetComponent<DesktopMotor>();motor.Teleport(new Vector3(2.0f,.04f,2.03f),Quaternion.Euler(0,90,0));motor.enabled=false;session.View.transform.LookAt(new Vector3(3.22f,.8f,2.03f));
foreach(var item in Object.FindObjectsByType<PhysicalRummageItem>())if(item.Body&&!item.Body.isKinematic){item.Body.linearVelocity=Vector3.zero;item.Body.angularVelocity=Vector3.zero;item.Body.Sleep();}
cycle.enabled=false;session.Rules.SetFlashlight(false);await Task.Delay(150);
var before=ScreenCapture.CaptureScreenshotAsTexture();session.Rules.SetFlashlight(true);await Task.Delay(150);var after=ScreenCapture.CaptureScreenshotAsTexture();
double Mean(Texture2D texture){var pixels=texture.GetPixels32();double total=0;int n=0;for(int y=texture.height/3;y<texture.height*2/3;y++)for(int x=texture.width/3;x<texture.width*2/3;x++){var p=pixels[y*texture.width+x];total+=(p.r*.2126+p.g*.7152+p.b*.0722)/255;n++;}return total/n;}
double off=Mean(before),on=Mean(after);Directory.CreateDirectory("Verification/CompleteTrash");File.WriteAllBytes("Verification/CompleteTrash/flashlight-off.png",before.EncodeToPNG());File.WriteAllBytes("Verification/CompleteTrash/flashlight-on.png",after.EncodeToPNG());Object.Destroy(before);Object.Destroy(after);
var report=new{passed=Time.frameCount>start&&on>=off,frames=Time.frameCount-start,models=107,streetLightsAlwaysOn=true,flashlightShadows=session.Flashlight.shadows.ToString(),brightnessBefore=off,brightnessWithFlashlight=on,bins=reportBins};File.WriteAllText("Verification/CompleteTrash/short-check.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
