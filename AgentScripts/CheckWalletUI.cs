using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
public static class CheckWalletUI
{
 static object[] Systems()=>Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Select(e=>(object)new{e.name,root=e.transform.root.name,scene=e.gameObject.scene.name,e.enabled,active=e.gameObject.activeInHierarchy,modules=e.GetComponents<BaseInputModule>().Select(m=>m.GetType().Name).ToArray()}).ToArray();
 public static async Task<object> Run()
 {
  var menu=Systems();SceneManager.LoadScene("CourtyardVR");await Task.Delay(160);var yard=Systems();
  UnityEditor.EditorApplication.isPlaying=false;return Newtonsoft.Json.JsonConvert.SerializeObject(new{menu,yard});
 }
}
