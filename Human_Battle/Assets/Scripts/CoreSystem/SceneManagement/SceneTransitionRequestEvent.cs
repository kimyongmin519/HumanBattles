using KimLib.EventSystem;

namespace CoreSystem.SceneManagement
{
    public class SceneTransitionRequestEvent : GameEvent
    {
        public bool IsClosing { get; }

        public SceneTransitionRequestEvent(bool isClosing) => IsClosing = isClosing;
    }
}
