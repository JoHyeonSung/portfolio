using DrawArrow;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum DeviceTier { Low, Medium }

public class QualityAutoManager : MonoBehaviour
{
    public UniversalRenderPipelineAsset lowAsset;
    public UniversalRenderPipelineAsset mediumAsset;

    public UniversalRenderPipelineAsset runtimeURPAsset;

#if UNITY_EDITOR
    public DeviceTier testDeviceTier = DeviceTier.Medium;
#endif
    
    // void Awake()
    // {
    // }

    public void SetQuality() {
    // #if UNITY_ANDROID
        ApplyAutoQuality();
    // #elif UNITY_IOS
    //     Debug.Log($"GetQualityLevel = {QualitySettings.GetQualityLevel()}");
    // #endif   
    }

    // void AutoDetectAndSetQuality()
    // {
    //     int ram = SystemInfo.systemMemorySize; 
    //     int cores = SystemInfo.processorCount;
        
    //     // RAM 4GB(약 4000MB) 미만이거나 코어가 적은 경우 Low로 판정
    //     if (ram < 4000 || cores <= 4)
    //     {
    //         ApplyQualitySettings(DeviceTier.Low);
    //     }
    //     else
    //     {
    //         ApplyQualitySettings(DeviceTier.Medium); // High 대신 Medium으로 통합 사용
    //     }
    // }

    void ApplyAutoQuality()
    {
        DeviceTier tier = DeviceTier.Medium;

#if UNITY_EDITOR
        tier = testDeviceTier;
#else
    #if UNITY_IOS
        tier = GetiOSTier();
    #elif UNITY_ANDROID
        tier = GetAndroidTier();
    #endif
#endif
        
        SetUniversalSettings(tier);
    }

    DeviceTier GetiOSTier()
    {
        // 아이폰 8, 8+, X는 내부 식별자가 iPhone10,x 입니다.
        // iPhone11,x(XR)부터는 성능이 크게 향상되었으므로 11 이상을 Medium으로 잡습니다.
        string model = SystemInfo.deviceModel;

        // 아이폰 8 시리즈 이하 (iPhone10,6 이하 모델들 식별)
        // 실제 기기 식별자 규칙에 따라 iPhone 8/X 이하를 구분합니다.
        if (model.Contains("iPhone"))
        {
            // 정규표현식이나 문자열 파싱으로 iPhone10 이하 모델을 찾습니다.
            string modelNumStr = model.Replace("iPhone", "").Split(',')[0];
            if (int.TryParse(modelNumStr, out int modelVersion))
            {
                if (modelVersion <= 10) return DeviceTier.Low; // iPhone X(10,x) 이하
            }
        }
        
        // 구형 아이패드나 RAM이 매우 적은 기기 대응
        if (SystemInfo.systemMemorySize <= 3000) return DeviceTier.Low;

        return DeviceTier.Medium;
    }

    DeviceTier GetAndroidTier()
    {
        // 갤럭시 A30(RAM 3GB) 포함 보급형 기준
        if (SystemInfo.systemMemorySize < 4000 || SystemInfo.processorCount <= 4)
        {
            return DeviceTier.Low;
        }
        return DeviceTier.Medium;
    }

    void SetUniversalSettings(DeviceTier tier)
    {
        if (tier == DeviceTier.Low)
        {
            QualitySettings.SetQualityLevel(0); // Low 셋업
            runtimeURPAsset = Instantiate(lowAsset);
            // GraphicsSettings.renderPipelineAsset = Instantiate(lowAsset);
            Application.targetFrameRate = 30; // 저사양은 30프레임 권장
        }
        else
        {
            QualitySettings.SetQualityLevel(1); // Medium 셋업
            runtimeURPAsset = Instantiate(mediumAsset);
            // GraphicsSettings.renderPipelineAsset = Instantiate(mediumAsset);
            Application.targetFrameRate = 60;
        }

        // var original = (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
        // runtimeURPAsset = Instantiate(original);
        // GraphicsSettings.defaultRenderPipeline = runtimeURPAsset;
        QualitySettings.renderPipeline = runtimeURPAsset;

        if(Shorts.GameInfo.Instance != null)
            Shorts.GameInfo.Instance.deviceTier = tier;

        Debug.Log($"[QualityManager] Device Tier Detected: {tier}. RAM: {SystemInfo.systemMemorySize}MB");
    }
}