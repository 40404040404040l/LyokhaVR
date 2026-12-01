using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using LyokhaVR;
public static class CheckWalletDesktop
{
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static LyokhaVR.Testing.DesktopSimulationProbe input;
    static async Task Frames(int count=2){int until=Time.frameCount+count;await Unity.Pipeline.Scripting.Wait.Until(()=>Time.frameCount>=until,timeoutMs:5000);}
    static async Task Key(Key k){input.Keys=new[]{k};await Frames();input.Keys=Array.Empty<Key>();await Frames();}
    static async Task Click(){input.LeftButton=true;await Frames();input.LeftButton=false;await Frames();}
    static void Aim(DesktopMotor motor,Vector3 p)
    {
        var delta=p-motor.View.transform.position;motor.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(delta,Vector3.up));float pitch=-Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg;
        typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,pitch);motor.View.transform.localRotation=Quaternion.Euler(pitch,0,0);
    }
    public static async Task<object> Run()
    {
        SceneManager.LoadScene("CourtyardDesktop");await Task.Delay(700);
        var session=UnityEngine.Object.FindAnyObjectByType<CourtyardSession>();var motor=session.PlayerRoot.GetComponent<DesktopMotor>();int frame=Time.frameCount;
        var background=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input=motor.gameObject.AddComponent<LyokhaVR.Testing.DesktopSimulationProbe>();input.QueuedEvents=true;
        var source=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CompleteTrash/CompleteTrash_106.prefab");
        async Task<PhysicalWallet> SpawnHeld()
        {
            motor.Teleport(new Vector3(-5.45f,.04f,2.25f),Quaternion.identity);Cursor.lockState=CursorLockMode.Locked;
            var position=session.View.transform.position+Vector3.forward*.72f;
            var item=UnityEngine.Object.Instantiate(source,position,Quaternion.identity).GetComponent<PhysicalRummageItem>();item.Body.useGravity=false;session.RegisterFind(item);
            Aim(motor,position);await Task.Delay(150);await Click();if(!motor.CarriedBody)await Click();Check(motor.CarriedBody==item.Body,"Mouse did not hold wallet");return item.GetComponent<PhysicalWallet>();
        }
        void Present(PhysicalWallet wallet, Vector3 target)
        {
            var cc=motor.GetComponent<CharacterController>();cc.enabled=false;motor.transform.SetPositionAndRotation(new Vector3(target.x,.04f,target.z-.72f),Quaternion.identity);cc.enabled=true;Cursor.lockState=CursorLockMode.Locked;
            Aim(motor,target);typeof(DesktopMotor).GetField("carryDistance",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,Vector3.Distance(session.View.transform.position,target));
            wallet.Item.Body.position=target;wallet.Item.Body.linearVelocity=Vector3.zero;
        }
        try
        {
            var boxes=UnityEngine.Object.FindObjectsByType<MailboxReturn>();Check(boxes.Length==7,"Mailbox count");
            var wallet=await SpawnHeld();int apartment=wallet.Data.OwnerApartment;
            var heldLabel=UnityEngine.Object.FindObjectsByType<TMPro.TMP_Text>().FirstOrDefault(t=>t.name=="HeldWalletDetails"&&t.gameObject.activeInHierarchy);
            Check(heldLabel&&heldLabel.text.Contains(apartment.ToString()),"Apartment label missing");
            await Key(UnityEngine.InputSystem.Key.R);Check(wallet.Item.Stored&&!wallet.Data.WalletCashTaken,"R did not pocket intact wallet");
            session.Drop(wallet.Item.ItemId);await Task.Delay(80);Aim(motor,wallet.Item.Body.position);await Click();Check(wallet.Held,"Cannot regrab dropped wallet");
            int cash=session.Rules.State.Cash,amount=wallet.Data.WalletCash;await Key(UnityEngine.InputSystem.Key.E);await Task.Delay(250);
            Check(wallet.Data.WalletCashTaken&&session.Rules.State.Cash==cash+amount&&!wallet.Cash.gameObject.activeSelf,"E did not pull and credit notes");
            await Key(UnityEngine.InputSystem.Key.E);Check(session.Rules.State.Cash==cash+amount,"Cash paid twice");
            var correct=boxes.Single(b=>b.Apartment==apartment);var wrong=boxes.First(b=>b.Apartment!=apartment);
            Present(wallet,wrong.transform.position);await Task.Delay(120);Check(!wallet.Returning,"Wrong mailbox accepted wallet");
            Present(wallet,correct.transform.position-Vector3.forward*.35f);await Task.Delay(100);Check(correct.Highlight.activeSelf,"Correct slot did not highlight");
            var data=wallet.Data;Present(wallet,correct.transform.position);await Task.Delay(500);Check(data.WalletReturned&&session.Rules.State.Cash==cash+amount,"Empty wallet return reward");
            Check(!wallet,"Wallet did not disappear");motor.enabled=true;
            var full=await SpawnHeld();var fullData=full.Data;int before=session.Rules.State.Cash;
            Present(full,boxes.Single(b=>b.Apartment==fullData.OwnerApartment).transform.position);await Task.Delay(500);
            Check(fullData.WalletReturned&&session.Rules.State.Cash==before+50&&!session.Rules.State.IsFinished,"Full return failed");motor.enabled=true;
            var report=new{passed=true,frames=Time.frameCount-frame,mailboxes=boxes.Select(b=>b.Apartment).OrderBy(n=>n).ToArray(),mouseGrab=true,keyboardCash=true,pocketPreserves=true,wrongBoxRejected=true,highlight=true,fullReward=50,emptyReward=0};
            System.IO.File.WriteAllText("Verification/WalletReturn/desktop.json",Newtonsoft.Json.JsonConvert.SerializeObject(report,Newtonsoft.Json.Formatting.Indented));
            // A front view for reviewing the material and authored apartment numbers.
            motor.Teleport(new Vector3(-5.45f,.04f,2.15f),Quaternion.identity);Cursor.lockState=CursorLockMode.None;Aim(motor,new Vector3(-5.45f,1.55f,3.37f));return report;
        }
        finally
        {
            if(input){input.enabled=false;UnityEngine.Object.Destroy(input);input=null;}
            motor.enabled=true;motor.ReleaseCarry();InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.QueueStateEvent(Mouse.current,new MouseState());
            InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=editor;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        }
    }
}
