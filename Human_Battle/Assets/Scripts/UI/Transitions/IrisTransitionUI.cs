using System.Collections;
using CoreSystem.SceneManagement;
using KimLib.EventSystem;
using UnityEngine;

namespace UI.Transitions
{
    public class IrisTransitionUI : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO transitionChannel;
        [SerializeField] private IrisTransitionGraphic irisGraphic;
        [SerializeField, Min(0f)] private float closeDuration = 0.4f;
        [SerializeField, Min(0f)] private float openDuration = 0.4f;
        private Coroutine _transition;

        private void OnEnable()
        {
            irisGraphic.Openness = 1f;
            irisGraphic.gameObject.SetActive(false);
            transitionChannel.AddListener<SceneTransitionRequestEvent>(HandleTransitionRequest);
        }

        private void OnDisable()
        {
            transitionChannel.RemoveListener<SceneTransitionRequestEvent>(HandleTransitionRequest);
            if (_transition != null) StopCoroutine(_transition);
            _transition = null;
        }

        private void HandleTransitionRequest(SceneTransitionRequestEvent evt)
        {
            if (_transition != null) StopCoroutine(_transition);
            _transition = StartCoroutine(PlayTransition(evt.IsClosing));
        }

        private IEnumerator PlayTransition(bool isClosing)
        {
            irisGraphic.gameObject.SetActive(true);
            float start = irisGraphic.Openness;
            float end = isClosing ? 0f : 1f;
            float duration = isClosing ? closeDuration : openDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                irisGraphic.Openness = Mathf.Lerp(start, end, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }

            irisGraphic.Openness = end;
            if (!isClosing) irisGraphic.gameObject.SetActive(false);
            _transition = null;
            transitionChannel.RaiseEvent(new SceneTransitionCompletedEvent(isClosing));
        }
    }
}
