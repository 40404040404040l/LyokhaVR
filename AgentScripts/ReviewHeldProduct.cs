using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LyokhaVR;
var s=Object.FindAnyObjectByType<CourtyardSession>();var motor=s.PlayerRoot.GetComponent<DesktopMotor>();
motor.Teleport(new Vector3(8.7f,.20f,23.7f),Quaternion.Euler(0,90,0));
var product=Object.FindObjectsByType<ShopShelfProduct>().First(p=>p.ProductName.Contains("Шоколад"));var rb=product.GetComponent<Rigidbody>();rb.position=s.View.transform.position+s.View.transform.forward*.65f-Vector3.up*.2f;
var delta=rb.position-s.View.transform.position;float pitch=-Mathf.Asin(delta.normalized.y)*Mathf.Rad2Deg;
typeof(DesktopMotor).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(motor,pitch);s.View.transform.localRotation=Quaternion.Euler(pitch,0,0);
var oldBg=InputSystem.settings.backgroundBehavior;var oldEditor=InputSystem.settings.editorInputBehaviorInPlayMode;
InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
try {
 Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;await Task.Delay(130);
 InputSystem.QueueStateEvent(Mouse.current,new MouseState().WithButton(MouseButton.Left,true));await Task.Delay(130);InputSystem.QueueStateEvent(Mouse.current,new MouseState());await Task.Delay(200);
 return new{held=motor.CarriedBody==rb,label=product.InspectionLabel.text,size=product.InspectionLabel.rectTransform.rect.size.ToString()};
} finally {InputSystem.settings.backgroundBehavior=oldBg;InputSystem.settings.editorInputBehaviorInPlayMode=oldEditor;}
