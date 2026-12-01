using System.Linq;
using UnityEngine;
using LyokhaVR;
public static class ReviewGrabVisuals
{
 public static object Heap()
 {
  var s=Object.FindAnyObjectByType<CourtyardSession>();var m=s.PlayerRoot.GetComponent<DesktopMotor>();
  m.Teleport(new Vector3(2.1f,.04f,2.03f),Quaternion.Euler(0,90,0));
  s.View.transform.localPosition=Vector3.up*1.68f;s.View.transform.LookAt(new Vector3(3.25f,.8f,2.03f));
  typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(m,s.View.transform.localEulerAngles.x);
  var bin=Object.FindObjectsByType<RandomContainerLoot>().First(b=>b.name.Contains("Rusty"));
  var inside=bin.GetComponentsInChildren<PhysicalRummageItem>().Where(i=>i.gameObject.activeInHierarchy&&bin.Contains(i.Body.worldCenterOfMass)).ToArray();
  return new{bin.SpawnedJunkCount,inside=inside.Length,top=inside.Max(i=>i.GetComponent<Collider>().bounds.max.y),rim=bin.FillRim,sleeping=inside.Count(i=>i.Body.IsSleeping())};
 }
}
