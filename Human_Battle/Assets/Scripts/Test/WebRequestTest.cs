using System.Threading.Tasks;
using Networking;
using Networking.Dtos;
using UnityEngine;

namespace Test
{
    public class WebRequestTest : MonoBehaviour
    {
        [SerializeField] private string username;
        [SerializeField] private string nickname;
        [SerializeField]  private string password;

        [ContextMenu("test WepRequest")]
        private async Task TestRegister()
        {
            Debug.Log("Test Request");
            ApiResult<UserResponse> result = await AuthApi.RegisterAsync(
                username, nickname, password);
            
            Debug.Log($"{result.Data.Nickname} 가입 완료");
        }
    }
}