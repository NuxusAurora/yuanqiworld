using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuanQi3D.Sessions;
using YuanQi3D.UI;

namespace YuanQi3D.World
{
    /// <summary>Beach story and scene exit only; locomotion belongs to the existing world controller.</summary>
    public sealed class BeachAdventure : MonoBehaviour
    {
        public WorldPrototypeController player;
        public Vector3 landing;
        public BeachArrivalSequence arrival;
        private Text story;
        private GameObject ui;
        private int page;
        private bool leaving;
        public bool ActivityLocked { get; set; }
        public bool NearbyInteraction { get; set; }
        public event System.Func<bool> Returning;
        private static readonly string[] Lines = {
            "海雾贴着漆黑的礁石缓慢移动，潮水一次次淹没小艇留下的痕迹。",
            "远处本该沉睡的岛屿却灯火通明，巨大的吊机与输送管在夜色中持续运转，低沉的机械声甚至压过了潮声。",
            "沿海岸前往港口 · E 重读故事 · B 返回主房间" };
        private void Start()
        {
            var canvas = SliceUi.Canvas("Beach story"); ui = canvas.gameObject;
            var panel = SliceUi.Panel(canvas, "Story", new Vector2(.12f,.035f), new Vector2(.88f,.17f), new Color(.025f,.055f,.065f,.85f));
            story = SliceUi.Label(panel, Lines[0] + "\nE 继续 · B 返回主房间", 22, new Vector2(24,-12), new Vector2(1150,100));
        }
        private void Update()
        {
            bool active = (arrival == null || arrival.Completed) && !ActivityLocked;
            if (ui != null) ui.SetActive(active && !leaving);
            if (!active || leaving || Keyboard.current == null) return;
            if (!NearbyInteraction && Keyboard.current.eKey.wasPressedThisFrame)
            { page = (page + 1) % Lines.Length; story.text = Lines[page] + (page < 2 ? "\nE 继续 · B 返回主房间" : ""); }
            if (Keyboard.current.bKey.wasPressedThisFrame) ReturnToRoom();
            Vector3 p = player.transform.position;
            if (p.y < 5.6f || Mathf.Abs(p.x) > 120 || Mathf.Abs(p.z) > 120)
            {
                var body = player.GetComponent<CharacterController>(); body.enabled = false;
                player.transform.position = landing; body.enabled = true;
            }
        }
        public bool ReturnToRoom()
        {
            if (leaving || ActivityLocked || (arrival != null && !arrival.Completed)) return false;
            if (Returning != null)
                foreach (System.Func<bool> save in Returning.GetInvocationList())
                    if (!save())
                    { if (story != null) story.text = "保存失败，已留在当前冒险。请检查存储空间后按 B 重试。"; return false; }
            var navigation = new AdventureNavigation(new UnitySceneTransition());
            if (!navigation.ReturnToRoom()) { if (story != null) story.text = navigation.Error; return false; }
            leaving = true; player.SuspendControl(true); return true;
        }
        private void OnDestroy() { if (ui != null) Destroy(ui); }
    }
}
