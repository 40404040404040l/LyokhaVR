using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using LyokhaVR;
public static class CheckWalletXR
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    public static async Task<object> Run()
    {
        SceneManager.LoadScene("CourtyardVR");await Task.Delay(800);
        var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var origin=session.PlayerRoot.GetComponent<XROrigin>();var tracking=origin.CameraFloorOffsetObject.transform;
        var cc=session.PlayerRoot.GetComponent<CharacterController>();cc.enabled=false;session.PlayerRoot.SetPositionAndRotation(new Vector3(0,.04f,4),Quaternion.identity);cc.enabled=true;
        var sim=UnityEngine.Object.FindAnyObjectByType<VRSimulatorAvailability>().Simulator;var input=sim.AddComponent<XRSimulationProbe>();await Task.Delay(100);
        var left=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First(h=>h.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Left")));
        var right=UnityEngine.Object.FindObjectsByType<NearFarInteractor>().First(h=>h.GetComponentsInParent<Transform>().Any(t=>t.name.Contains("Right")));
        async Task At(bool isLeft,Vector3 p)
        {
            if(isLeft)input.LeftPosition=tracking.InverseTransformPoint(p);else input.RightPosition=tracking.InverseTransformPoint(p);
            await Task.Delay(140);
            if(isLeft)input.LeftPosition+=tracking.InverseTransformVector(p-left.transform.position);else input.RightPosition+=tracking.InverseTransformVector(p-right.transform.position);
            await Task.Delay(140);
        }
        try
        {
            input.LeftGrip=input.RightGrip=false;input.RightPosition=tracking.InverseTransformPoint(session.View.transform.position+Vector3.right*.4f);
            var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CompleteTrash/CompleteTrash_106.prefab");
            var item=UnityEngine.Object.Instantiate(prefab,new Vector3(0,1.35f,4.5f),Quaternion.identity).GetComponent<PhysicalRummageItem>();item.Body.useGravity=false;session.RegisterFind(item);await Task.Delay(140);
            var wallet=item.GetComponent<PhysicalWallet>();var data=wallet.Data;int before=session.Rules.State.Cash;
            await At(true,item.Body.worldCenterOfMass);input.LeftGrip=true;await Task.Delay(200);
            Check(item.Grab.interactorsSelecting.Contains(left),"Left grip did not select wallet");
            var cashGrab=wallet.Cash.GetComponent<XRGrabInteractable>();
            await At(false,wallet.Cash.GetComponent<Collider>().bounds.center+wallet.transform.up*.008f);input.RightGrip=true;await Task.Delay(160);
            Check(cashGrab.interactorsSelecting.Contains(right),"Second grip did not select notes");
            Check(!data.WalletCashTaken&&session.Rules.State.Cash==before,"Merely gripping notes paid money");
            input.RightPosition+=tracking.InverseTransformVector(wallet.transform.up*.02f);await Task.Delay(100);input.RightGrip=false;await Task.Delay(100);
            Check(!data.WalletCashTaken,"Partial pull paid money");
            await At(false,wallet.Cash.GetComponent<Collider>().bounds.center+wallet.transform.up*.008f);input.RightGrip=true;await Task.Delay(140);
            Check(cashGrab.isSelected,"Could not regrip notes");input.RightPosition+=tracking.InverseTransformVector(wallet.transform.up*.1f);await Task.Delay(350);
            Check(data.WalletCashTaken&&session.Rules.State.Cash==before+data.WalletCash,"Full two-hand pull failed");Check(!wallet.Cash.gameObject.activeSelf,"Notes did not disappear");
            input.RightGrip=false;input.LeftTrigger=true;await Task.Delay(180);input.LeftTrigger=false;input.LeftGrip=false;await Task.Delay(120);
            Check(item.Stored&&session.Rules.State.Inventory.Any(i=>i.Id==data.Id),"Trigger did not pocket wallet");
            var report=new{passed=true,controllerFrames=input.AppliedFrames,headsetTested=false,leftHoldsWallet=true,rightGrabsNotes=true,partialPullNoPayment=true,fullPullCreditsOnce=true,triggerPocketsEmpty=true};
            System.IO.File.WriteAllText("Verification/WalletReturn/xr.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));return report;
        }
        finally{input.LeftGrip=input.RightGrip=input.LeftTrigger=input.RightTrigger=false;UnityEngine.Object.Destroy(input);}
    }
}
