using KimLib.EventSystem;

namespace CoreSystem.SceneManagement
{
    public class SceneTransitionCompletedEvent : GameEvent
    {
        public bool IsClosing { get; }

        public SceneTransitionCompletedEvent(bool isClosing) => IsClosing = isClosing;
    }
}
