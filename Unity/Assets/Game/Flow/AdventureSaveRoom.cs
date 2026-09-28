using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using YuanQi3D.Adventure;
using YuanQi3D.Bootstrap;
using YuanQi3D.Sessions;
using YuanQi3D.UI;

namespace YuanQi3D.Flow
{
    /// <summary>Composes reusable room movement, save storage and navigation.</summary>
    public sealed class AdventureSaveRoom : MonoBehaviour
    {
        public MainRoomModeController movement;
        public RoomDoor[] doors;
        private AdventureSaveStore store;
        private Text notice;
        private GameObject overlay;
        private bool loading;
        private readonly string[] errors = new string[3];
        private Font font;
        private void Awake()
        {
            store = new AdventureSaveStore(AdventureSaveStore.DefaultDirectory);
            movement.ConfigureSelection(doors);
            movement.SelectionEntered += EnterSlot;
        }
        private void Start()
        {
            font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Arial" }, 32);
            for (int i=0; i<doors.Length; i++)
            {
                string summary;
                try
                {
                    var data = store.Read(i+1);
                    summary = data == null ? "空存档\n开始新的冒险" : "继续冒险 · 偷渡海滩\n" +
                        DateTimeOffset.Parse(data.savedUtc).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
                }
                catch (Exception e) { errors[i] = e.Message; summary = "存档无法读取\n原文件已保留"; }
                CreateSign(doors[i].transform, i+1, summary, errors[i] != null);
            }
            var canvas = SliceUi.Canvas("Adventure save instructions"); overlay = canvas.gameObject;
            var panel = SliceUi.Panel(canvas,"Instructions",new Vector2(.1f,.02f),new Vector2(.9f,.13f),new Color(.02f,.04f,.05f,.9f));
            notice = SliceUi.Label(panel,"选择冒险存档 · 三扇门，三段独立旅程\n靠近按 E 开门，走入继续或新建 · B 返回主房间",22,new Vector2(24,-10),new Vector2(1230,90));
            notice.font = font;
        }
        private void CreateSign(Transform door, int slot, string summary, bool error)
        {
            var root = new GameObject("Save slot " + slot,typeof(RectTransform),typeof(Canvas));
            root.transform.SetParent(door,false); root.transform.localPosition = new Vector3(0,5.07f,-.6f);
            root.transform.localScale = Vector3.one*.006f;
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rect = root.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(620,180);
            var textObject = new GameObject("Slot summary",typeof(RectTransform),typeof(Text)); textObject.transform.SetParent(root.transform,false);
            var text = textObject.GetComponent<Text>(); text.font = font; text.fontSize=36; text.alignment=TextAnchor.MiddleCenter;
            text.color = error ? new Color(1,.5f,.4f) : new Color(1,.9f,.7f);
            text.text = $"<size=58>存档 {slot:00}</size>\n{summary}"; text.raycastTarget=false;
            text.rectTransform.anchorMin=Vector2.zero; text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=Vector2.zero; text.rectTransform.offsetMax=Vector2.zero;
        }
        public bool EnterSlot(int slot)
        {
            if (loading) return false;
            var previous = AdventureSession.Current;
            try
            {
                if (slot < 1 || slot > 3) throw new ArgumentOutOfRangeException(nameof(slot));
                var session = store.Open(slot);
                var navigation = new AdventureNavigation(new UnitySceneTransition());
                if (!Application.CanStreamedLevelBeLoaded(AdventureNavigation.BeachScene))
                    throw new InvalidOperationException("海滩场景不可用");
                // Establish an empty slot before leaving; a failed write keeps the player here.
                if (store.Read(slot) == null) store.Save(session);
                AdventureSession.Activate(session);
                if (!navigation.EnterBeach()) throw new InvalidOperationException(navigation.Error);
                loading = true; return true;
            }
            catch (Exception e)
            {
                AdventureSession.Activate(previous);
                if (notice != null) notice.text = "无法进入存档：" + e.Message + "\n原存档保留 · 可选择其他门 · B 返回";
                return false;
            }
        }
        private void Update()
        {
            if (!loading && Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                var navigation = new AdventureNavigation(new UnitySceneTransition());
                if (navigation.ReturnToRoom()) loading = true;
                else notice.text = navigation.Error;
            }
        }
        private void OnDestroy()
        {
            if (movement != null) movement.SelectionEntered -= EnterSlot;
            if (overlay != null) Destroy(overlay);
            if (font != null) Destroy(font);
        }
    }
}
