using UnityEngine;

namespace KimLib.CoreLibrary
{
    public abstract class AbstractFeedback : MonoBehaviour
    {
        public abstract void CreateFeedback();
        public virtual void StopFeedback() { }
    }
}