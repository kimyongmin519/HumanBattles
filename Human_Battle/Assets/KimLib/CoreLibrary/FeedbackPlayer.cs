using UnityEngine;

namespace KimLib.CoreLibrary
{
    public class FeedbackPlayer : MonoBehaviour
    {
        private AbstractFeedback[] _feedbacks;
        
        private void Awake()
        {
            _feedbacks = GetComponents<AbstractFeedback>();
        }

        public void PlayAllFeedbacks()
        {
            foreach (AbstractFeedback feedback in _feedbacks)
            {
                feedback.CreateFeedback();
            }
        }

        public void StopAllFeedbacks()
        {
            foreach (AbstractFeedback feedback in _feedbacks)
            {
                feedback.StopFeedback();
            }
        }
    }
}