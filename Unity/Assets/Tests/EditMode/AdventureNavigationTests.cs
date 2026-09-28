using NUnit.Framework;
using YuanQi3D.Sessions;

namespace YuanQi3D.Tests
{
    public sealed class AdventureNavigationTests
    {
        private sealed class Scenes : ISceneTransition
        {
            public bool available; public string loaded;
            public bool CanLoad(string scene)=>available;
            public bool TryLoad(string scene){loaded=scene;return available;}
        }
        [Test] public void MissingSceneDoesNotLoadOrMutateSession()
        {
            var scenes=new Scenes();var navigation=new AdventureNavigation(scenes);var session=GameSession.Shared;
            Assert.That(navigation.Enter(),Is.False);Assert.That(navigation.Error,Is.Not.Null);
            Assert.That(scenes.loaded,Is.Null);Assert.That(GameSession.Shared,Is.SameAs(session));
            scenes.available=true;Assert.That(navigation.SelectSave(),Is.True);
            Assert.That(scenes.loaded,Is.EqualTo(AdventureNavigation.SaveRoomScene));Assert.That(navigation.Error,Is.Null);
            Assert.That(navigation.EnterBeach(),Is.True);Assert.That(scenes.loaded,Is.EqualTo(AdventureNavigation.BeachScene));
            Assert.That(navigation.ReturnToRoom(),Is.True);Assert.That(scenes.loaded,Is.EqualTo("MainRoom"));
        }
    }
}
