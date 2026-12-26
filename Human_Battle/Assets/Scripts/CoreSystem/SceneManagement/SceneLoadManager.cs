using System.Collections;
using KimLib.EventSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CoreSystem.SceneManagement
{
    public class SceneLoadManager : MonoBehaviour
    {
        public static SceneLoadManager Instance { get; private set; }

        [SerializeField] private GameEventChannelSO transitionChannel;
        [SerializeField] private GameObject transitionUIPrefab;
        private bool _transitionCompleted;
        private bool _waitingForClose;

        public bool IsLoading { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance == null) Instantiate(Resources.Load<GameObject>("SceneLoadManager"));
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Instantiate(transitionUIPrefab, transform);
        }

        private void OnEnable() => transitionChannel.AddListener<SceneTransitionCompletedEvent>(HandleTransitionCompleted);
        private void OnDisable() => transitionChannel.RemoveListener<SceneTransitionCompletedEvent>(HandleTransitionCompleted);

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void LoadScene(string sceneName)
        {
            if (IsLoading) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError($"빌드 씬 목록에서 씬을 찾을 수 없습니다: {sceneName}", this);
                return;
            }

            IsLoading = true;
            StartCoroutine(LoadSceneRoutine(sceneName));
        }

        private IEnumerator LoadSceneRoutine(string sceneName)
        {
            yield return PlayTransition(true);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            operation.allowSceneActivation = false;
            while (operation.progress < 0.9f) yield return null;
            operation.allowSceneActivation = true;
            yield return operation;
            yield return null;

            yield return PlayTransition(false);
            IsLoading = false;
        }

        private IEnumerator PlayTransition(bool isClosing)
        {
            _waitingForClose = isClosing;
            _transitionCompleted = false;
            transitionChannel.RaiseEvent(new SceneTransitionRequestEvent(isClosing));
            while (!_transitionCompleted) yield return null;
        }

        private void HandleTransitionCompleted(SceneTransitionCompletedEvent evt)
        {
            if (evt.IsClosing == _waitingForClose) _transitionCompleted = true;
        }
    }
}
