using System;

namespace YuanQi3D.Sessions
{
    /// <summary>Adventure scene routes; entering or leaving does not reset the game session.</summary>
    public sealed class AdventureNavigation
    {
        public const string BeachScene = "StowawayBeachAdventure";
        public const string SaveRoomScene = "AdventureSaveRoom";
        private readonly ISceneTransition scenes;
        public string Error { get; private set; }
        public AdventureNavigation(ISceneTransition scenes) =>
            this.scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
        public bool Enter() => Load(BeachScene);
        public bool SelectSave() => Load(SaveRoomScene);
        public bool EnterBeach() => Load(BeachScene);
        public bool ReturnToRoom() => Load("MainRoom");
        private bool Load(string scene)
        {
            try
            {
                if (scenes.CanLoad(scene) && scenes.TryLoad(scene)) { Error = null; return true; }
                Error = "无法加载场景：" + scene;
            }
            catch (Exception error) { Error = error.Message; }
            return false;
        }
    }
}
