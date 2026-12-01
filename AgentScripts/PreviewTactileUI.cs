using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class PreviewTactileUI
{
 static void HideSimulatorUI(){foreach(var c in Object.FindObjectsByType<Canvas>())if(c.renderMode!=RenderMode.WorldSpace)c.enabled=false;}
 public static async Task<object> Main()
 {
  SceneManager.LoadScene("MainMenuVR");await Task.Delay(700);var room=Object.FindAnyObjectByType<DetentionRoom>();
  var input=Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator.AddComponent<XRSimulationProbe>();await Task.Delay(200);
  var tr=room.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  input.HeadRotation=Quaternion.Inverse(tr.rotation)*Quaternion.LookRotation(room.UI.MenuPanel.transform.position-room.View.transform.position);
  input.LeftPosition=new Vector3(-.30f,-.45f,.12f);input.RightPosition=new Vector3(.32f,-.45f,.12f);HideSimulatorUI();await Task.Delay(200);return "main menu ready";
 }
 public static async Task<object> Inventory()
 {
  SceneManager.LoadScene("CourtyardVR");await Task.Delay(1000);var s=Object.FindAnyObjectByType<CourtyardSession>();
  var input=Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator.AddComponent<XRSimulationProbe>();await Task.Delay(300);
  input.HeadPosition=Vector3.zero;input.HeadRotation=Quaternion.Euler(15,0,0);
  input.LeftPosition=new Vector3(-.35f,-.5f,.12f);input.RightPosition=new Vector3(.35f,-.5f,.12f);
  foreach(var kind in new[]{ItemKind.Phone,ItemKind.Wallet,ItemKind.LargeScrap,ItemKind.Battery,ItemKind.Bottle})
  {
   var item=s.FindObjects.FirstOrDefault(x=>x&&x.Kind==kind&&!x.Stored);
   if(item){s.Rules.PickUp(item.ItemId);item.MarkStored();}
  }
  await Task.Delay(150);s.SetMenu(true);s.Menu.Select(0);HideSimulatorUI();await Task.Delay(200);return new{count=s.Rules.State.Inventory.Count,miniatures=s.Menu.Panel.GetComponentsInChildren<Transform>().Count(t=>t.name=="FindMiniature")};
 }
 public static async Task<object> Terminal()
 {
  var s=Object.FindAnyObjectByType<CourtyardSession>();s.SetMenu(false);
  var input=Object.FindAnyObjectByType<XRSimulationProbe>();var cc=s.PlayerRoot.GetComponent<CharacterController>();cc.enabled=false;
  s.PlayerRoot.SetPositionAndRotation(s.SalePoint.position+new Vector3(0,0,1.05f),Quaternion.Euler(0,180,0));cc.enabled=true;
  var tr=s.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  input.HeadRotation=Quaternion.Inverse(tr.rotation)*Quaternion.LookRotation(s.TradePanelAnchor.position-s.View.transform.position);
  await Task.Delay(200);s.SetMenu(true);s.Menu.Select(0);await Task.Delay(200);return "terminal ready";
 }
}
