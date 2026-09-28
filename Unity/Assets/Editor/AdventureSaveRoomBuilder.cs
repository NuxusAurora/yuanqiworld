using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.Bootstrap;
using YuanQi3D.Flow;

namespace YuanQi3D.Editor
{
    public static class AdventureSaveRoomBuilder
    {
        public const string ScenePath = "Assets/Scenes/AdventureSaveRoom.unity";
        [MenuItem("YuanQi3D/Create Adventure Save Room")]
        public static void Create()
        {
            for (int i=0;i<SceneManager.sceneCount;i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
            if (System.IO.File.Exists(ScenePath)) { Register(); return; }
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainRoom.unity",OpenSceneMode.Single);
            // Save a distinct copy before changing any production input.
            EditorSceneManager.SaveScene(scene,ScenePath);
            MainRoomBindingMigration.Configure(scene);
            var roots = scene.GetRootGameObjects();
            var entrances = roots.Where(r=>r.name.StartsWith("MainRoomDoor_")).OrderBy(r=>r.transform.position.x).ToArray();
            if (entrances.Length != 3) throw new InvalidOperationException("Exactly three room doors required.");
            var doors = new RoomDoor[3];
            for (int i=0;i<3;i++)
            {
                var root = entrances[i].transform;
                var sign = root.Find("Mode sign"); if (sign != null) UnityEngine.Object.DestroyImmediate(sign.gameObject);
                doors[i] = root.GetComponent<RoomDoor>() ?? root.gameObject.AddComponent<RoomDoor>();
                doors[i].Configure(root.Find("Closed door leaf"),root.Find("Center seam"),root.Find("Dark opening").GetComponent<Renderer>(),
                    root.Cast<Transform>().Where(t=>t.name.Contains(" left ")).ToArray(),
                    root.Cast<Transform>().Where(t=>t.name.Contains(" right ")).ToArray());
            }
            var movement = roots.SelectMany(r=>r.GetComponentsInChildren<MainRoomModeController>()).Single();
            var controller = movement.gameObject.AddComponent<AdventureSaveRoom>();
            controller.movement=movement; controller.doors=doors;
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            Register(); AssetDatabase.SaveAssets(); Debug.Log("ADVENTURE_SAVE_ROOM_READY");
        }
        private static void Register()
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            var existing = scenes.FirstOrDefault(s=>s.path==ScenePath);
            if (existing==null) scenes.Add(new EditorBuildSettingsScene(ScenePath,true)); else existing.enabled=true;
            EditorBuildSettings.scenes=scenes.ToArray();
        }
    }
}
