using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class PreviewEntryDetails
{
 public static async Task<object> AngleInventory()
 {
  var s=Object.FindAnyObjectByType<CourtyardSession>();var input=Object.FindAnyObjectByType<XRSimulationProbe>();
  var tr=s.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  input.HeadPosition+=new Vector3(.18f,.025f,0);await Task.Delay(150);
  input.HeadRotation=Quaternion.Inverse(tr.rotation)*Quaternion.LookRotation(s.Menu.Panel.transform.position-s.View.transform.position,Vector3.up);await Task.Delay(150);return "three-quarter view ready";
 }
 public static async Task<object> Watch()
 {
  var s=Object.FindAnyObjectByType<CourtyardSession>();s.SetMenu(false);
  var input=Object.FindAnyObjectByType<XRSimulationProbe>();input.HeadRotation=Quaternion.Euler(25,0,0);input.HeadPosition=Vector3.zero;await Task.Delay(150);
  var tr=s.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  var target=s.View.transform.position+s.View.transform.forward*.45f;
  var watchRotation=Quaternion.LookRotation(target-s.View.transform.position,s.View.transform.up);
  var handRotation=watchRotation*Quaternion.Inverse(Quaternion.Euler(90,0,0));
  input.LeftPosition=tr.InverseTransformPoint(target-handRotation*new Vector3(0,.045f,-.105f));input.LeftRotation=Quaternion.Inverse(tr.rotation)*handRotation;
  input.RightPosition=new Vector3(.55f,-.5f,.2f);await Task.Delay(200);return "watch ready";
 }
 public static async Task<object> Wallet()
 {
  var s=Object.FindAnyObjectByType<CourtyardSession>();s.SetMenu(false);
  var input=Object.FindAnyObjectByType<XRSimulationProbe>();var tr=s.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  var cc=s.PlayerRoot.GetComponent<CharacterController>();cc.enabled=false;s.PlayerRoot.SetPositionAndRotation(new Vector3(-5.6f,.04f,2.25f),Quaternion.Euler(0,90,0));cc.enabled=true;
  input.HeadPosition=Vector3.zero;await Task.Delay(120);
  var wallet=s.FindObjects.Single(i=>i&&i.FixedKind);
  input.HeadRotation=Quaternion.Inverse(tr.rotation)*Quaternion.LookRotation(wallet.transform.position-s.View.transform.position,Vector3.up);
  input.LeftPosition=new Vector3(-.5f,-.5f,.1f);input.RightPosition=new Vector3(.5f,-.5f,.1f);await Task.Delay(150);return "wallet ready";
 }
}
public static class PreviewDetentionPanel
{
 public static async Task<object> Run()
 {
  UnityEngine.SceneManagement.SceneManager.LoadScene("DetentionVR");await Task.Delay(700);
  var room=Object.FindAnyObjectByType<DetentionRoom>();room.SetMenu(true);
  var input=Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator.AddComponent<XRSimulationProbe>();await Task.Delay(150);
  var tr=room.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  input.HeadRotation=Quaternion.Inverse(tr.rotation)*Quaternion.LookRotation(room.UI.MenuPanel.transform.position-room.View.transform.position,Vector3.up);
  input.LeftPosition=new Vector3(-.4f,-.5f,.12f);input.RightPosition=new Vector3(.4f,-.5f,.12f);
  foreach(var c in Object.FindObjectsByType<Canvas>())if(c.renderMode!=RenderMode.WorldSpace)c.enabled=false;
  await Task.Delay(150);return "detention panel ready";
 }
}
