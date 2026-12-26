using CoreSystem.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

public class ClickToLoadScene : MonoBehaviour
{
    [SerializeField] private string sceneName;

    private void Update()
    {
        bool clicked = Mouse.current?.leftButton.wasPressedThisFrame == true || Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true;
        if (!clicked) return;

        SceneLoadManager.Instance.LoadScene(sceneName);
    }
}
