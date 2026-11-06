using UnityEngine;

[CreateAssetMenu(fileName = "BallAnimation", menuName = "ScriptableObjects/BallAnimation", order = 1)]

public class BallAnimations : ScriptableObject
{
    public static string loadPath;

    private static BallAnimations _instance;
    public static BallAnimations Instance
    {
        get
        {
            if (!_instance)
                _instance = FindObjectOfType<BallAnimations>();
            if (!_instance)
                _instance = Resources.Load<BallAnimations>(loadPath);
            if (!_instance)
                Debug.LogError("BallAnimations has not been created yet. Go to Assets > Create > AllConditions.");
            return _instance;
        }
        set
        {
            _instance = value;
        }
    }

    public AnimationCurve headerCross;
    public AnimationCurve earlyCross;
}
