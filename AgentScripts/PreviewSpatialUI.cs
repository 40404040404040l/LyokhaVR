using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using LyokhaVR;
public static class PreviewSpatialUI
{
 public static async Task<object> Yard()
 {
  SceneManager.LoadScene("CourtyardVR");await Task.Delay(1000);
  var session=Object.FindAnyObjectByType<CourtyardSession>();
  var sim=Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator;
  var input=sim.AddComponent<XRSimulationProbe>();input.HeadPosition=Vector3.zero;input.HeadRotation=Quaternion.Euler(25,0,0);
  var tracking=session.PlayerRoot.GetComponent<XROrigin>().CameraFloorOffsetObject.transform;
  await Task.Delay(350);
  var watch=Object.FindAnyObjectByType<VRWristHUD>();
  var desired=session.View.transform.position+session.View.transform.forward*.48f-session.View.transform.right*.10f;
  var watchRotation=Quaternion.LookRotation(desired-session.View.transform.position,session.View.transform.up);
  var handRotation=watchRotation*Quaternion.Inverse(Quaternion.Euler(90,0,0));
  input.LeftPosition=tracking.InverseTransformPoint(desired-handRotation*new Vector3(0,.045f,-.105f));
  input.LeftRotation=Quaternion.Inverse(tracking.rotation)*handRotation;
  input.RightPosition=tracking.InverseTransformPoint(session.View.transform.position+session.View.transform.right*.4f-Vector3.up*.5f);
  foreach(var kind in new[]{ItemKind.Bottle,ItemKind.TrashApple,ItemKind.LargeScrap,ItemKind.Wallet,ItemKind.Battery})
  {var item=session.Rules.SpawnGroundItem(kind).Items[0];session.Rules.PickUp(item.Id);}
  await Task.Delay(200);return new{watch=watch.Watch.position.ToString(),head=session.View.transform.position.ToString()};
 }
}
