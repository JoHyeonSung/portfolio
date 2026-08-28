using System;
using System.Threading;
using UnityEngine;
using UnityEngine.Networking;

namespace Shorts
{
    /// <summary>
    /// 5초마다 인터넷 연결 상태를 체크하는 Singleton.
    /// 상태가 변경될 때만 OnConnectivityChanged를 발행합니다.
    /// </summary>
    public class NetworkChecker : MonoSingleton<NetworkChecker>
    {
        // ───────────────────────────── Events ────────────────────────────────
        /// <summary>
        /// 연결 상태가 바뀔 때만 호출됩니다. (true = 연결됨, false = 끊김)
        /// </summary>
        public static event Action<bool> OnConnectivityChanged;

        // ───────────────────────────── Public State ───────────────────────────
        /// <summary>현재 연결 상태 (최신 체크 결과)</summary>
        public bool IsConnected { get; private set; }

        /// <summary>첫 번째 체크가 완료되었는지 여부</summary>
        public bool IsInitialized { get; private set; }

        // ───────────────────────────── Settings ──────────────────────────────
        [Header("Settings")]
        [SerializeField] private string pingUrl = "https://clients3.google.com/generate_204";
        [SerializeField] private int intervalSec = 5;
        [SerializeField] private int timeoutSec = 3;
        [Tooltip("연속으로 몇 번 실패해야 오프라인으로 판단할지")]
        [SerializeField] private int disconnectThreshold = 3;

        // ───────────────────────────── Internals ──────────────────────────────
        private bool _initialized;    // 첫 체크 전 — 아직 상태 없음
        private int _failCount;       // 연속 실패 횟수

        // ─────────────────────────────────────────────────────────────────────
        #region Unity Lifecycle

        protected override bool IsDontdestroy() => true;

        protected override void Awake()
        {
            base.Awake();
            if (_instance != this) return;

            StartChecking();
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────
        #region Core Logic

        private async void StartChecking()
        {
            // destroyCancellationToken: 오브젝트가 파괴되면 자동 취소 (Unity 6)
            var ct = destroyCancellationToken;

            while (!ct.IsCancellationRequested)
            {
                bool result = await CheckInternetAsync(ct);
                HandleResult(result);

                // intervalSec 대기
                await WaitAsync(intervalSec, ct);
            }
        }

        private async Awaitable<bool> CheckInternetAsync(CancellationToken ct)
        {
            // OS 레벨에서 네트워크 인터페이스 자체가 없으면 즉시 false
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return false;

            using var request = new UnityWebRequest(pingUrl)
            {
                timeout = timeoutSec
            };

            var op = request.SendWebRequest();
            while (!op.isDone)
            {
                if (ct.IsCancellationRequested) return false;
                await Awaitable.NextFrameAsync(ct);
            }

            // ProtocolError(HTTP 응답 있음) = 통신 자체는 성공
            return request.result is UnityWebRequest.Result.Success
                                   or UnityWebRequest.Result.ProtocolError;
        }

        private void HandleResult(bool connected)
        {
            if (connected)
            {
                _failCount = 0;
                // 첫 체크이거나 오프라인 → 온라인 전환 시 이벤트 발행
                if (!_initialized || !IsConnected)
                {
                    IsConnected = true;
                    _initialized = true;
                    IsInitialized = true;

                    Debug.Log("[NetworkChecker] Online");
                    OnConnectivityChanged?.Invoke(true);
                }
            }
            else
            {
                _failCount++;
                // disconnectThreshold 횟수 연속 실패해야 오프라인으로 판단
                if (!_initialized || (_failCount >= disconnectThreshold && IsConnected))
                {
                    IsConnected = false;
                    _initialized = true;
                    IsInitialized = true;

                    Debug.Log($"[NetworkChecker] Offline (연속 실패 {_failCount}회)");
                    OnConnectivityChanged?.Invoke(false);
                }
            }
        }

        /// <summary>intervalSec 초 동안 NextFrameAsync로 대기 (frame-safe)</summary>
        private static async Awaitable WaitAsync(int seconds, CancellationToken ct)
        {
            float elapsed = 0f;
            while (elapsed < seconds)
            {
                if (ct.IsCancellationRequested) return;
                elapsed += Time.unscaledDeltaTime;
                await Awaitable.NextFrameAsync(ct);
            }
        }

        #endregion

        // ─────────────────────────────────────────────────────────────────────
        #region Public API

        /// <summary>
        /// 즉시 1회 체크 후 결과를 반환합니다. (폴링 루프와 별개)
        /// </summary>
        public async Awaitable<bool> CheckNowAsync()
        {
            bool result = await CheckInternetAsync(destroyCancellationToken);
            HandleResult(result);
            return result;
        }

        #endregion
    }
}