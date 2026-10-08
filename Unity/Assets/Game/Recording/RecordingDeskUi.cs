using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YuanQi3D.UI;

namespace YuanQi3D.Recording
{
    internal sealed class RecordingDeskUi
    {
        private static readonly Color Paper=new Color(.94f,.94f,.89f), Ink=new Color(.18f,.25f,.26f), Accent=new Color(.35f,.45f,.42f);
        private readonly RecordingDeskController desk;
        private readonly RectTransform root,list,jsonPane,clipPane;
        private readonly Text status,time,selection,clipSelection;
        private readonly InputField duration,leftSkill,leftTarget,leftAt,rightSkill,rightTarget,rightAt,previewTime,json,path,output,ffmpeg,clipName;
        private readonly Button play,record,pause,stop,insert,apply,bake,keyframe,save,cards,free,stepCards;
        private readonly Button tools,insertRound,insertHold,duplicate,delete,moveUp,moveDown,undo,rename,deleteKey,openOutput,openTake;
        private readonly List<Button> rows=new List<Button>();
        public bool IsEditing
        {
            get
            {
                var events=EventSystem.current;
                if(events==null) return false;
                var selected=events.currentSelectedGameObject;
                if(selected==null) return false;
                var input=selected.GetComponent<InputField>();
                return input!=null && input.isFocused;
            }
        }
        public RecordingDeskUi(Transform owner,RecordingDeskController controller)
        {
            desk=controller; root=SliceUi.Canvas("录制台界面"); root.SetParent(owner,false); root.GetComponent<Canvas>().sortingOrder=200;
            var rail=SliceUi.Panel(root,"剧本工具",Vector2.zero,new Vector2(.23f,1),Paper);
            Label(rail,"录制台",32,24,22,310,52);
            Label(rail,"剧本片段",21,24,90,166,35);
            tools=Button(rail,"片段编排",210,90,134,35,()=> { jsonPane.gameObject.SetActive(false); clipPane.gameObject.SetActive(!clipPane.gameObject.activeSelf); RefreshEditor(); });
            list=ScrollList(rail,24,133,320,220);
            insert=Button(rail,"插入自由段",24,365,154,42,desk.InsertFree);
            bake=Button(rail,"固化自由段",190,365,154,42,desk.BakeFreeSegments);
            selection=Label(rail,"",19,24,424,166,34);
            stepCards=Button(rail,"本段卡片：开",190,420,154,36,desk.ToggleSelectedCards);
            Label(rail,"时长（秒）",18,24,464,120,36); duration=Field(rail,"4",160,464,184,36);
            Label(rail,"左方 / 招式 · 目标 · 出招秒",17,24,516,320,30);
            leftSkill=Field(rail,"Energy",24,551,173,38); leftTarget=Field(rail,"0",204,551,56,38); leftAt=Field(rail,"0",267,551,77,38);
            Label(rail,"右方 / 招式 · 目标 · 出招秒",17,24,603,320,30);
            rightSkill=Field(rail,"Energy",24,638,173,38); rightTarget=Field(rail,"0",204,638,56,38); rightAt=Field(rail,"0",267,638,77,38);
            apply=Button(rail,"应用片段",24,697,320,44,Apply);
            Button(rail,"JSON 导入 / 导出设置",24,763,320,42,()=> { clipPane.gameObject.SetActive(false); jsonPane.gameObject.SetActive(!jsonPane.gameObject.activeSelf); });
            Button(rail,"复制 AI 剧本提示",24,815,320,42,desk.CopyAiPrompt);
            Button(rail,"返回首页",24,865,320,30,desk.Exit);

            var header=SliceUi.HudGroup(root,"录制状态",new Vector2(.23f,1),new Vector2(0,1),new Vector2(28,-20),new Vector2(1180,170));
            time=SliceUi.HudLabel(header,"",27,Vector2.zero,new Vector2(1140,44));
            status=SliceUi.HudLabel(header,"",19,new Vector2(0,-51),new Vector2(1140,64)); status.horizontalOverflow=HorizontalWrapMode.Wrap;
            string[] views={"双方全景","双方侧面","左方近景","右方近景"};
            for(int i=0;i<4;i++) { int mode=i; Button(header,views[i],i*142,121,132,40,()=>desk.SetView(mode)); }
            cards=Button(header,"全息卡片：开",580,121,200,40,()=>desk.SetCards(!desk.CardsVisible));
            free=Button(header,"自由视角",792,121,150,40,desk.ToggleFree);

            var bar=SliceUi.Panel(root,"时间与播放",new Vector2(.23f,0),new Vector2(1,.14f),Paper);
            play=Button(bar,"播放剧本",24,16,150,44,()=>desk.Play());
            record=Button(bar,"录制 MP4",186,16,160,44,()=>desk.Play(true));
            pause=Button(bar,"暂停",358,16,104,44,()=>desk.SetPaused(!desk.Paused));
            stop=Button(bar,"停止",474,16,104,44,desk.Stop);
            save=Button(bar,"保存 JSON",590,16,150,44,desk.SaveJson);
            Label(bar,"镜头秒",18,762,16,83,44); previewTime=Field(bar,"0",846,19,80,38);
            Button(bar,"定位",936,16,75,44,()=> { if(TryFloat(previewTime.text,out float v)) desk.SetPreviewTime(v); });
            keyframe=Button(bar,"保存镜头",1022,16,174,44,desk.AddKeyframe);
            Label(bar,"右键转向 + WASD / QE · Shift 加速 · 滚轮变焦 · Space 暂停 · H 卡片 · Enter 结束自由段 · Esc 停止",17,24,74,1170,36);

            jsonPane=SliceUi.Panel(root,"JSON 与导出设置",new Vector2(.25f,.17f),new Vector2(.97f,.78f),Paper);
            Label(jsonPane,"剧本 JSON",26,24,14,600,45);
            Button(jsonPane,"关闭",986,18,110,38,()=>jsonPane.gameObject.SetActive(false));
            json=Field(jsonPane,desk.Script.ToJson(),24,70,1072,168,true);
            Button(jsonPane,"导入文本",24,252,160,42,()=>desk.ImportJson(json.text));
            Button(jsonPane,"粘贴",196,252,110,42,()=>json.text=GUIUtility.systemCopyBuffer);
            Button(jsonPane,"读取当前剧本",318,252,190,42,()=>json.text=desk.Script.ToJson());
            Label(jsonPane,"文件路径",18,24,307,100,36); path=Field(jsonPane,"",132,307,802,36);
            Button(jsonPane,"导入文件",946,304,150,42,()=>desk.ImportFile(path.text));
            Label(jsonPane,"输出目录",18,24,357,100,36); output=Field(jsonPane,desk.OutputRoot,132,357,964,36);
            output.onEndEdit.AddListener(v=>desk.SetExportPreferences(v,ffmpeg.text));
            Label(jsonPane,"FFmpeg",18,24,407,100,36); ffmpeg=Field(jsonPane,desk.FfmpegPath,132,407,964,36);
            ffmpeg.onEndEdit.AddListener(v=>desk.SetExportPreferences(output.text,v));
            openOutput=Button(jsonPane,"打开输出目录",24,457,220,42,()=>desk.OpenOutput(false));
            openTake=Button(jsonPane,"打开本次成片目录",256,457,260,42,()=>desk.OpenOutput(true));
            Label(jsonPane,"设置会记住。FFmpeg 留空自动查找；每条录制保存到新目录，拍摄时隐藏界面。",17,24,509,1072,36);

            clipPane=SliceUi.Panel(root,"片段编排工具",new Vector2(.25f,.20f),new Vector2(.90f,.72f),Paper);
            Label(clipPane,"片段编排",26,24,18,720,44);
            Button(clipPane,"关闭",880,18,120,38,()=>clipPane.gameObject.SetActive(false));
            clipSelection=Label(clipPane,"",19,24,69,970,36);
            Label(clipPane,"片段名称",18,24,115,110,36); clipName=Field(clipPane,"",136,115,640,36);
            rename=Button(clipPane,"修改名称",792,112,210,42,()=>desk.RenameSelected(clipName.text));
            insertRound=Button(clipPane,"插入蓄气回合",24,176,230,44,desk.InsertRound);
            insertHold=Button(clipPane,"插入停留段",266,176,230,44,desk.InsertHold);
            duplicate=Button(clipPane,"复制片段",508,176,230,44,desk.DuplicateSelected);
            delete=Button(clipPane,"删除片段",750,176,252,44,desk.DeleteSelected);
            moveUp=Button(clipPane,"上移片段",24,238,230,44,()=>desk.MoveSelected(-1));
            moveDown=Button(clipPane,"下移片段",266,238,230,44,()=>desk.MoveSelected(1));
            undo=Button(clipPane,"撤销修改",508,238,230,44,desk.Undo);
            deleteKey=Button(clipPane,"删除当前镜头",750,238,252,44,desk.DeleteKeyframe);
            Label(clipPane,"操作前会检查整份剧本的回合与元气；失败会保留当前剧本。",18,24,310,978,36);
            Label(clipPane,"镜头是全程轨道：上移/下移只调整行动顺序。复制片段只复制行动与卡片设置，新段先保持插入处机位。",17,24,354,978,60);
            jsonPane.gameObject.SetActive(false); clipPane.gameObject.SetActive(false); Rebuild();
        }
        private void Apply()
        {
            try
            {
                var current=desk.Script.steps[desk.SelectedStep];
                var replacement=new RecordingStep {kind=current.kind,label=current.label,cards=current.cards,duration=Number(duration.text)};
                if(current.kind=="round")
                {
                    replacement.left=new RecordingAction {skill=ResolveSkill(leftSkill.text),target=int.Parse(leftTarget.text,CultureInfo.InvariantCulture),at=Number(leftAt.text)};
                    replacement.right=new RecordingAction {skill=ResolveSkill(rightSkill.text),target=int.Parse(rightTarget.text,CultureInfo.InvariantCulture),at=Number(rightAt.text)};
                }
                desk.ReplaceSelected(replacement);
            }
            catch(Exception ex) { desk.Report("片段未更新："+ex.Message); }
        }
        public void SetVisible(bool value) => root.gameObject.SetActive(value);
        public void Rebuild()
        {
            foreach(var row in rows) { row.gameObject.SetActive(false); UnityEngine.Object.Destroy(row.gameObject); } rows.Clear();
            list.sizeDelta=new Vector2(320,Mathf.Max(220,desk.Script.steps.Length*47));
            for(int i=0;i<desk.Script.steps.Length;i++)
            {
                int index=i; var step=desk.Script.steps[i];
                rows.Add(Button(list,$"{i+1:00}  {step.label ?? step.kind}",0,i*47,320,42,()=>desk.SelectStep(index)));
            }
            RefreshEditor(); Refresh();
        }
        public void RefreshEditor()
        {
            var step=desk.Script.steps[desk.SelectedStep];
            selection.text=$"{desk.SelectedStep+1:00} · "+(step.kind=="round"?"回合":step.kind=="free"?"自由拍摄":"停留"); duration.text=step.duration.ToString("0.###",CultureInfo.InvariantCulture);
            SetText(stepCards,step.cards?"本段卡片：开":"本段卡片：关");
            bool round=step.kind=="round";
            Fill(leftSkill,SkillTitle(step.left?.skill),round); Fill(leftTarget,step.left?.target.ToString() ?? "",round); Fill(leftAt,step.left?.at.ToString("0.###",CultureInfo.InvariantCulture) ?? "",round);
            Fill(rightSkill,SkillTitle(step.right?.skill),round); Fill(rightTarget,step.right?.target.ToString() ?? "",round); Fill(rightAt,step.right?.at.ToString("0.###",CultureInfo.InvariantCulture) ?? "",round);
            previewTime.text=desk.Elapsed.ToString("0.###",CultureInfo.InvariantCulture);
            string kind=step.kind=="round"?"回合":step.kind=="free"?"自由拍摄":"停留";
            clipName.text=step.label ?? ""; clipSelection.text=$"第 {desk.SelectedStep+1}/{desk.Script.steps.Length} 段 · {kind} · {step.duration:0.###} 秒";
        }
        public void Tick() { time.text=$"{desk.Script.title}    {desk.Elapsed:00.0} / {desk.Script.Duration:00.0} 秒"; }
        public void Refresh()
        {
            if(status==null) return;
            status.text=desk.Status; Tick();
            play.interactable=record.interactable=desk.Ready && !desk.Busy;
            pause.interactable=desk.Playing; SetText(pause,desk.Paused?"继续":"暂停");
            stop.interactable=desk.Playing || desk.Exporter.Capturing;
            bool edit=!desk.Playing && !desk.Busy;
            insert.interactable=bake.interactable=apply.interactable=keyframe.interactable=save.interactable=stepCards.interactable=edit && desk.Ready;
            tools.interactable=insertRound.interactable=insertHold.interactable=duplicate.interactable=rename.interactable=edit && desk.Ready;
            delete.interactable=edit && desk.Ready && desk.Script.steps.Length>1;
            moveUp.interactable=edit && desk.Ready && desk.SelectedStep>0;
            moveDown.interactable=edit && desk.Ready && desk.SelectedStep<desk.Script.steps.Length-1;
            undo.interactable=edit && desk.Ready && desk.CanUndo;
            deleteKey.interactable=edit && desk.Ready && desk.Elapsed>=.001f;
            openOutput.interactable=System.IO.Directory.Exists(desk.OutputRoot);
            openTake.interactable=!string.IsNullOrEmpty(desk.Exporter.Folder) && System.IO.Directory.Exists(desk.Exporter.Folder);
            SetText(cards,desk.CardsVisible?"全息卡片：开":"全息卡片：关"); SetText(free,desk.FreeView?"自由视角：开":"自由视角：关");
            for(int i=0;i<rows.Count;i++)
            {
                rows[i].interactable=edit; rows[i].GetComponent<Image>().color=i==desk.SelectedStep?Accent:new Color(.98f,.98f,.95f);
                rows[i].GetComponentInChildren<Text>().color=i==desk.SelectedStep?Paper:Ink;
            }
        }
        private static void Fill(InputField field,string text,bool active) { field.text=text; field.interactable=active; }
        private static void SetText(Button button,string text) => button.GetComponentInChildren<Text>().text=text;
        private static float Number(string text) => float.Parse(text,CultureInfo.InvariantCulture);
        private static string ResolveSkill(string text)
        {
            text=text.Trim();
            foreach(var card in BattleSkillCatalog.All) if(card.id==text || card.title==text) return card.id;
            throw new ArgumentException("未找到招式："+text);
        }
        private static string SkillTitle(string id)
        { foreach(var card in BattleSkillCatalog.All) if(card.id==id) return card.title; return id ?? ""; }
        private static bool TryFloat(string text,out float value) => float.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out value);
        private static Text Label(Transform parent,string text,int size,float x,float y,float w,float h)
        { var label=SliceUi.Label(parent,text,size,new Vector2(x,-y),new Vector2(w,h)); label.color=Ink; label.raycastTarget=false; return label; }
        private static Button Button(Transform parent,string text,float x,float y,float w,float h,Action action)
        {
            var button=SliceUi.Action(parent,text,new Vector2(x,-y),new Vector2(w,h),action);
            button.GetComponent<Image>().color=new Color(.98f,.98f,.95f);
            var label=button.GetComponentInChildren<Text>(); label.color=Ink; label.fontSize=19; label.raycastTarget=false;
            label.resizeTextForBestFit=true; label.resizeTextMinSize=15; label.resizeTextMaxSize=19;
            var colors=button.colors; colors.highlightedColor=new Color(.79f,.86f,.81f); colors.selectedColor=colors.highlightedColor;
            colors.pressedColor=new Color(.65f,.76f,.69f); colors.disabledColor=new Color(.8f,.8f,.76f); button.colors=colors;
            return button;
        }
        private static InputField Field(Transform parent,string text,float x,float y,float w,float h,bool multiline=false)
        {
            var rect=SliceUi.HudGroup(parent,"输入",new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y),new Vector2(w,h));
            var image=rect.gameObject.AddComponent<Image>(); image.color=new Color(.99f,.99f,.97f);
            var field=rect.gameObject.AddComponent<InputField>(); field.targetGraphic=image;
            var label=Label(rect,"",18,8,3,w-16,h-6); label.alignment=multiline?TextAnchor.UpperLeft:TextAnchor.MiddleLeft;
            field.textComponent=label; field.lineType=multiline?InputField.LineType.MultiLineNewline:InputField.LineType.SingleLine;
            field.text=text; return field;
        }
        private static RectTransform ScrollList(Transform parent,float x,float y,float w,float h)
        {
            var viewport=SliceUi.HudGroup(parent,"片段列表",new Vector2(0,1),new Vector2(0,1),new Vector2(x,-y),new Vector2(w,h));
            viewport.gameObject.AddComponent<RectMask2D>(); var scroll=viewport.gameObject.AddComponent<ScrollRect>();
            var content=SliceUi.HudGroup(viewport,"片段内容",new Vector2(0,1),new Vector2(0,1),Vector2.zero,new Vector2(w,h));
            scroll.viewport=viewport; scroll.content=content; scroll.horizontal=false; scroll.movementType=ScrollRect.MovementType.Clamped; scroll.scrollSensitivity=22;
            // Raycast surface lets the wheel work between rows too.
            viewport.gameObject.AddComponent<Image>().color=Color.clear;
            return content;
        }
    }
}
