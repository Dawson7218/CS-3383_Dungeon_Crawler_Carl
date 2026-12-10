
using UnityEngine;
using System.Runtime.InteropServices;

public class MobileUIManager : MonoBehaviour
{
    [SerializeField] private GameObject mobileControls;

    #if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern bool IsMobileBrowser();
    #endif

    private void Start()
    {
        bool showControls = Application.isMobilePlatform;

        #if UNITY_WEBGL && !UNITY_EDITOR
            showControls = IsMobileBrowser();
        #endif

        mobileControls.SetActive(showControls);
    }
}