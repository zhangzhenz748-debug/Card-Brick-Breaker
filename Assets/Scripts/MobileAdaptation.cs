using UnityEngine;
using DeviceScreen = UnityEngine.Device.Screen;
public class SafeAreaAdapter : MonoBehaviour
{
    private RectTransform _rectTransform;
    private Rect _lastSafeArea;
    private void OnEnable()
    {
        _rectTransform = GetComponent<RectTransform>();
        ApplySafeArea(DeviceScreen.safeArea);
    }
    void Update()
    {
        Rect currentSafeArea = DeviceScreen.safeArea;
        if (currentSafeArea == _lastSafeArea)
        {
            return;
        }
        ApplySafeArea(currentSafeArea);
    }
    private void ApplySafeArea(Rect safeeArea)
    {
        if (DeviceScreen.width <= 0 || DeviceScreen.height <= 0)
        {
            return;
        }
        _lastSafeArea = safeeArea;
        Vector2 anchotMin = safeeArea.position;
        Vector2 anchotMax = safeeArea.position + safeeArea.size;//安全矩形的宽高
        anchotMin.x /= DeviceScreen.width;
        anchotMin.y /= DeviceScreen.height;
        anchotMax.x /= DeviceScreen.width;
        anchotMax.y /= DeviceScreen.height;

        _rectTransform.anchorMin = anchotMin;
        _rectTransform.anchorMax = anchotMax;
        //anchorMin和anchorMax取值范围0-1，代表相对于父物体矩形的比例
    }
}
