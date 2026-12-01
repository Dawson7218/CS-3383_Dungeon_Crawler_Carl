using UnityEngine;

public class MobileUIManager : MonoBehaviour
{
    [SerializeField] private GameObject mobileControls;

    private void Start()
    {
        #if UNITY_ANDROID || UNITY_IOS
            mobileControls.SetActive(true);
        #else
            mobileControls.SetActive(false);
        #endif
    }
}
