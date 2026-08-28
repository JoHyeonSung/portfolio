using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RealtimeParticle : MonoBehaviour
{
    private new ParticleSystem particleSystem;

    void Start()
    {
        particleSystem = GetComponent<ParticleSystem>();

        // 타임 스케일에 영향을 받지 않도록 시뮬레이션 시간 조작
        var main = particleSystem.main;
        main.useUnscaledTime = true; // Unscaled Time을 사용하도록 설정
    }

    void Update()
    {
        // TimeScale이 0일 때도 ParticleSystem이 작동됨
        if (Time.timeScale == 0)
        {
            particleSystem.Simulate(Time.unscaledDeltaTime, true, false);
        }
    }
}
