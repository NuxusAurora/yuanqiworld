using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using YuanQi3D.World;
namespace YuanQi3D.Sessions
{
    public interface ISceneTransition
    {
        bool CanLoad(string scene);
        bool TryLoad(string scene);
    }
    public sealed class UnitySceneTransition : ISceneTransition
    {
        public bool CanLoad(string scene) => Application.CanStreamedLevelBeLoaded(scene);
        public bool TryLoad(string scene) => SceneManager.LoadSceneAsync(scene) != null;
    }
    public sealed class BattleNavigation
    {
        private readonly GameSession session;
        private readonly ISceneTransition scenes;
        public string Error { get; private set; }
        public BattleNavigation(GameSession session, ISceneTransition scenes)
        { this.session = session ?? throw new ArgumentNullException(nameof(session)); this.scenes = scenes ?? throw new ArgumentNullException(nameof(scenes)); }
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
        public bool EnterDuel()
        {
            var previous = session.Request;
            session.BeginDuel();
            if (Load("BattlePrototype")) return true;
            session.Request = previous;
            return false;
        }
        public bool EnterWorldBattle(string eventId, string fromScene, Vector3 position,
            Vector2 cameraAngles, float cameraDistance, string battleScene)
        {
            if (session.Request != null || !session.World.Begin(eventId, fromScene, position)) return false;
            session.World.RememberView(cameraAngles, cameraDistance);
            session.Request = session.CreateRequest(false, 1911, fromScene, eventId);
            if (Load(battleScene)) return true;
            session.World.Abort(eventId);
            session.World.TryTakeReturn(out _);
            session.Request = null;
            return false;
        }
        public bool Return(BattleRequest request, BattleReturnResult result)
        {
            if (request == null || !ReferenceEquals(session.Request, request)) return false;
            if (!Load(request.ReturnScene)) return false;
            if (!request.IsDuelMode)
            {
                if (result == BattleReturnResult.Victory || result == BattleReturnResult.Defeat)
                    session.World.Complete(request.EventId, result);
                else session.World.Abort(request.EventId);
            }
            session.Request = null;
            return true;
        }
        public bool Rematch(BattleRequest request) => request != null && request.IsDuelMode &&
            ReferenceEquals(session.Request, request) && EnterDuel();
    }
}
