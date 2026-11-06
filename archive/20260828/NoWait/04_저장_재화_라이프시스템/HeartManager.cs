using System;
using System.Collections.Generic;
using System.Linq;
using FinalFlow;
using UnityEngine;

namespace Shorts
{
    /// <summary>그룹별 재화 수량 저장 단위</summary>
    [Serializable]
    public class GroupResourceData
    {
        public int groupId;
        public int count;
    }

    /// <summary>하트·티켓 클라우드 저장 데이터</summary>
    [Serializable]
    public class HeartSaveData
    {
        public List<GroupResourceData> heartGroups  = new();
        public List<GroupResourceData> ticketGroups = new();
        /// <summary>ISO 8601 UTC 문자열. 없으면 빈 문자열.</summary>
        public string infiniteHeartEndTime  = string.Empty;
        /// <summary>ISO 8601 UTC 문자열. 없으면 빈 문자열.</summary>
        public string infiniteTicketEndTime = string.Empty;
    }

    /// <summary>게임 플레이 소모 재화 종류</summary>
    public enum TicketType
    {
        None   = 0,
        Heart  = 1,
        Ticket = 2,
    }

    /// <summary>게임별 재화 설정 정보</summary>
    [Serializable]
    public struct GameTicketConfig
    {
        /// <summary>게임 이름 (표시용)</summary>
        public string gameName;
        /// <summary>게임 ID (GameType enum 값)</summary>
        public int gameId;
        /// <summary>
        /// 재화 공유 그룹 ID.
        /// 같은 groupId + type을 가진 게임들은 동일한 재화 풀을 사용한다.
        /// </summary>
        public int groupId;
        public TicketType type;
        /// <summary>최대 보유량</summary>
        public int maxCount;
        /// <summary>재생 시간(분). 하트: 1개당 시간 / 티켓: 전량 충전까지 시간</summary>
        public int regenTimeMinutes;

        public bool HasResource => type != TicketType.None && maxCount > 0;
    }

    /// <summary>
    /// 하트 · 티켓 재화를 통합 관리한다.
    ///
    /// [그룹 공유]
    /// 같은 groupId를 가진 게임들은 동일한 재화 풀을 사용한다.
    /// 1번 게임과 2번 게임이 같은 그룹이면, 1번에서 소모한 수량이 2번에도 반영된다.
    ///
    /// [하트] 그룹별 공유 풀. maxCount개, regenTimeMinutes분마다 1개씩 재생.
    /// [티켓] 그룹별 공유 풀. 모두 소모 후 regenTimeMinutes가 지나면 한 번에 전량 충전.
    ///
    /// [재화 부족 팝업]
    /// Consume() 호출 시 재화가 부족하면 OnResourceInsufficient 이벤트를 발생시킨다.
    /// 팝업에서 Gold로 즉시 전량 충전하거나, 광고를 시청해 부분 충전할 수 있다.
    /// 광고 충전: 하트 +1개 / 티켓 +3개, 하루 그룹별 2회 제한.
    ///
    /// 설정은 Inspector의 CustomEditor를 통해 TSV로 로드한다.
    ///
    /// [성능 최적화]
    /// 1. 무한 아이템 EndTime을 DateTime? 필드로 캐싱 → 매 호출마다 PlayerPrefs 읽기 + 문자열 파싱 제거
    /// 2. 다음 리젠 예정 시각(_nextHeartRegenAt, _nextTicketRegenAt) 캐싱 (groupId 키)
    ///    → 리젠 시각 이전의 UpdateXxxRegen 호출은 딕셔너리 조회 1회로 즉시 스킵
    /// 3. 리젠 자동 갱신의 PlayerPrefs.Save()를 배치 처리(_prefsNeedsSave)
    ///    → 디스크 쓰기를 10초 체크 사이클에 묶어 최소화
    /// 4. 고유 그룹 목록(_uniqueHeartGroupConfigs 등) 사전 계산
    ///    → Update/Awake 루프에서 동일 그룹 중복 처리 제거
    /// </summary>
    public class HeartManager : MonoSingleton<HeartManager>
    {
        // ─────────────────────────────────────────────────────────────
        // 이벤트
        // ─────────────────────────────────────────────────────────────

        /// <summary>특정 게임의 하트 수량이 변경될 때 발생 (그룹 내 모든 게임에 발생)</summary>
        public event Action<GameType, int> OnHeartChanged;
        /// <summary>특정 게임의 티켓 수량이 변경될 때 발생 (그룹 내 모든 게임에 발생)</summary>
        public event Action<GameType, int> OnTicketChanged;
        /// <summary>무한 하트가 만료되어 자동 충전될 때 발생</summary>
        public event Action OnInfiniteHeartExpired;
        /// <summary>무한 하트가 활성화(또는 재설정)될 때 발생 — 남은 시간 전달</summary>
        public event Action<TimeSpan> OnInfiniteHeartActivated;
        /// <summary>무한 티켓이 만료되어 자동 충전될 때 발생</summary>
        public event Action OnInfiniteTicketExpired;
        /// <summary>무한 티켓이 활성화(또는 재설정)될 때 발생 — 남은 시간 전달</summary>
        public event Action<TimeSpan> OnInfiniteTicketActivated;
        /// <summary>
        /// Consume() 호출 시 재화가 부족해 실패했을 때 발생.
        /// 구독자는 이 이벤트를 받아 Gold 구매 / 광고 시청 팝업을 표시한다.
        /// </summary>
        public event Action<GameType> OnResourceInsufficient;

        // ─────────────────────────────────────────────────────────────
        // 설정 목록 (CustomEditor에서 TSV로 로드)
        // ─────────────────────────────────────────────────────────────

        [SerializeField] private List<GameTicketConfig> _gameConfigs = new();
        private Dictionary<int, GameTicketConfig> _configMap;

        // 고유 그룹 대표 설정 — Update/Awake 루프용 (그룹당 1개)
        private List<GameTicketConfig> _uniqueHeartGroupConfigs;
        private List<GameTicketConfig> _uniqueTicketGroupConfigs;

        public List<GameTicketConfig> GameConfigs => _gameConfigs;

        // ─────────────────────────────────────────────────────────────
        // Offline Mode
        // ─────────────────────────────────────────────────────────────

        [SerializeField] private bool _isOfflineMode = false;

        public bool IsOfflineMode
        {
            get => _isOfflineMode;
            set => _isOfflineMode = value;
        }

        // ─────────────────────────────────────────────────────────────
        // PlayerPrefs 키 (그룹 기반 — "G" 접두사로 기존 게임별 키와 구분)
        // ─────────────────────────────────────────────────────────────

        private static string HeartCountKey(int groupId)       => $"Heart_Count_G{groupId}";
        private static string HeartRegenStartKey(int groupId)  => $"Heart_RegenStart_G{groupId}";
        private static string TicketCountKey(int groupId)      => $"Ticket_Count_G{groupId}";
        private static string TicketRegenStartKey(int groupId) => $"Ticket_RegenStart_G{groupId}";
        private const  string KEY_INFINITE_HEART_END           =  "InfiniteHeart_EndTime";
        private const  string KEY_INFINITE_TICKET_END          =  "InfiniteTicket_EndTime";
        private static string AdWatchCountKey(int groupId)     => $"AdWatch_Count_G{groupId}";
        private static string AdWatchDateKey(int groupId)      => $"AdWatch_Date_G{groupId}";

        // ─────────────────────────────────────────────────────────────
        // 광고 충전 상수
        // ─────────────────────────────────────────────────────────────

        /// <summary>하루 그룹별 광고 시청 최대 횟수</summary>
        public const int AD_WATCH_MAX_PER_DAY    = 2;
        /// <summary>광고 시청 1회당 하트 충전량</summary>
        public const int AD_HEART_REFILL_AMOUNT  = 1;
        /// <summary>광고 시청 1회당 티켓 충전량</summary>
        public const int AD_TICKET_REFILL_AMOUNT = 3;

        // ─────────────────────────────────────────────────────────────
        // 설정 조회
        // ─────────────────────────────────────────────────────────────

        /// <summary>게임 타입에 맞는 재화 설정을 반환한다.</summary>
        public GameTicketConfig GetGameConfig(GameType gameType)
        {
            if (_configMap != null && _configMap.TryGetValue((int)gameType, out var config))
                return config;
            return new GameTicketConfig { type = TicketType.None, maxCount = 0, regenTimeMinutes = 0 };
        }

        public TicketType GetTicketType(GameType gameType)
        {
            return GetGameConfig(gameType).type;
        }

        // ─────────────────────────────────────────────────────────────
        // 이벤트 헬퍼 — 그룹 내 모든 게임에 동시 발생
        // ─────────────────────────────────────────────────────────────

        private void FireHeartChangedForGroup(int groupId, int newCount)
        {
            foreach (var cfg in _gameConfigs)
                if (cfg.groupId == groupId && cfg.type == TicketType.Heart)
                    if (Enum.IsDefined(typeof(GameType), cfg.gameId))
                        OnHeartChanged?.Invoke((GameType)cfg.gameId, newCount);
        }

        private void FireTicketChangedForGroup(int groupId, int newCount)
        {
            foreach (var cfg in _gameConfigs)
                if (cfg.groupId == groupId && cfg.type == TicketType.Ticket)
                    if (Enum.IsDefined(typeof(GameType), cfg.gameId))
                        OnTicketChanged?.Invoke((GameType)cfg.gameId, newCount);
        }

        // ─────────────────────────────────────────────────────────────
        // 시간 유틸리티
        // ─────────────────────────────────────────────────────────────

        private bool IsTimeAvailable()
            => !_isOfflineMode && ServerTimeManager.Instance.IsTimeValid();

        private static DateTime GetCurrentUtcTime()
            => ServerTimeManager.Instance.GetCurrentServerTime();

        private static DateTime? ParseUtcEndTime(string key)
        {
            string s = PlayerPrefs.GetString(key, string.Empty);
            if (string.IsNullOrEmpty(s)) return null;
            return DateTime.TryParse(s, null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                ? dt : (DateTime?)null;
        }

        private string GetTodayString()
            => IsTimeAvailable()
                ? GetCurrentUtcTime().ToString("yyyyMMdd")
                : DateTime.UtcNow.ToString("yyyyMMdd");

        // ─────────────────────────────────────────────────────────────
        // 성능 캐시
        // ─────────────────────────────────────────────────────────────

        // [캐시 1] 무한 아이템 종료 시각
        private DateTime? _infiniteHeartEndTime;
        private DateTime? _infiniteTicketEndTime;

        // [캐시 2] 다음 리젠 예정 시각 — groupId 키
        private readonly Dictionary<int, DateTime> _nextHeartRegenAt  = new();
        private readonly Dictionary<int, DateTime> _nextTicketRegenAt = new();

        // [캐시 3] PlayerPrefs 지연 저장 플래그
        private bool _prefsNeedsSave;

        // 하트 카운트 캐시
        private GameTicketConfig _heartTypeGameConfig;
        private GameTicketConfig _ticketTypeGameConfig;

        private void FlushPrefs()
        {
            PlayerPrefs.Save();
            _prefsNeedsSave = false;
            SaveToCloud();
        }

        private void SaveToCloud()
        {
            if (!_isOfflineMode && GameInfo.Instance != null)
                GameInfo.Instance.Save();
        }

        // ─────────────────────────────────────────────────────────────
        // 무한 아이템 상태 추적
        // ─────────────────────────────────────────────────────────────

        private bool _wasInfiniteHeartActive;
        private bool _wasInfiniteTicketActive;

        // ─────────────────────────────────────────────────────────────
        // 무한 하트
        // ─────────────────────────────────────────────────────────────

        public bool IsInfiniteHeartActive()
        {
            if (!_infiniteHeartEndTime.HasValue) return false;
            if (!IsTimeAvailable()) return true;
            return GetCurrentUtcTime() < _infiniteHeartEndTime.Value;
        }

        public void DisableInfiniteHeart()
        {
            _infiniteHeartEndTime = null;
            PlayerPrefs.DeleteKey(KEY_INFINITE_HEART_END);
            PlayerPrefs.Save();
            CheckInfiniteHeartExpiry();
        }

        public void ActivateInfiniteHeart(double durationHours)
        {
            // 이미 활성 중이면 기존 만료 시간에서 연장, 비활성 상태이면 현재 시간 기준으로 설정
            DateTime baseTime = IsInfiniteHeartActive() ? _infiniteHeartEndTime.Value : GetCurrentUtcTime();
            DateTime endTime = baseTime.AddHours(durationHours);
            _infiniteHeartEndTime = endTime;
            PlayerPrefs.SetString(KEY_INFINITE_HEART_END, endTime.ToString("O"));
            PlayerPrefs.Save();

            _wasInfiniteHeartActive = true;
            TimeSpan totalRemaining = endTime - GetCurrentUtcTime();
            OnInfiniteHeartActivated?.Invoke(totalRemaining > TimeSpan.Zero ? totalRemaining : TimeSpan.Zero);
            SaveToCloud();
        }

        public TimeSpan GetInfiniteHeartRemaining()
        {
            if (!IsTimeAvailable() || !_infiniteHeartEndTime.HasValue) return TimeSpan.Zero;
            TimeSpan remaining = _infiniteHeartEndTime.Value - GetCurrentUtcTime();
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        private void CheckInfiniteHeartExpiry()
        {
            bool isActive = IsInfiniteHeartActive();

            if (_wasInfiniteHeartActive && !isActive)
            {
                // 고유 그룹 목록을 순회해 그룹당 1회만 충전
                foreach (var config in _uniqueHeartGroupConfigs)
                {
                    PlayerPrefs.SetInt(HeartCountKey(config.groupId), config.maxCount);
                    PlayerPrefs.SetString(HeartRegenStartKey(config.groupId), string.Empty);
                    _nextHeartRegenAt.Remove(config.groupId);
                    FireHeartChangedForGroup(config.groupId, config.maxCount);
                }

                _infiniteHeartEndTime = null;
                PlayerPrefs.DeleteKey(KEY_INFINITE_HEART_END);
                PlayerPrefs.Save();
                OnInfiniteHeartExpired?.Invoke();
                SaveToCloud();
            }

            _wasInfiniteHeartActive = isActive;
        }

        // ─────────────────────────────────────────────────────────────
        // 무한 티켓
        // ─────────────────────────────────────────────────────────────

        public bool IsInfiniteTicketActive()
        {
            if (!_infiniteTicketEndTime.HasValue) return false;
            if (!IsTimeAvailable()) return true;
            return GetCurrentUtcTime() < _infiniteTicketEndTime.Value;
        }

        public void DisableInfiniteTicket()
        {
            _infiniteTicketEndTime = null;
            PlayerPrefs.DeleteKey(KEY_INFINITE_TICKET_END);
            PlayerPrefs.Save();
            CheckInfiniteTicketExpiry();
        }

        public void ActivateInfiniteTicket(double durationHours)
        {
            // 이미 활성 중이면 기존 만료 시간에서 연장, 비활성 상태이면 현재 시간 기준으로 설정
            DateTime baseTime = IsInfiniteTicketActive() ? _infiniteTicketEndTime.Value : GetCurrentUtcTime();
            DateTime endTime = baseTime.AddHours(durationHours);
            _infiniteTicketEndTime = endTime;
            PlayerPrefs.SetString(KEY_INFINITE_TICKET_END, endTime.ToString("O"));
            PlayerPrefs.Save();

            _wasInfiniteTicketActive = true;
            TimeSpan totalRemaining = endTime - GetCurrentUtcTime();
            OnInfiniteTicketActivated?.Invoke(totalRemaining > TimeSpan.Zero ? totalRemaining : TimeSpan.Zero);
            SaveToCloud();
        }

        public TimeSpan GetInfiniteTicketRemaining()
        {
            if (!IsTimeAvailable() || !_infiniteTicketEndTime.HasValue) return TimeSpan.Zero;
            TimeSpan remaining = _infiniteTicketEndTime.Value - GetCurrentUtcTime();
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        private void CheckInfiniteTicketExpiry()
        {
            bool isActive = IsInfiniteTicketActive();

            if (_wasInfiniteTicketActive && !isActive)
            {
                foreach (var config in _uniqueTicketGroupConfigs)
                {
                    PlayerPrefs.SetInt(TicketCountKey(config.groupId), config.maxCount);
                    PlayerPrefs.SetString(TicketRegenStartKey(config.groupId), string.Empty);
                    _nextTicketRegenAt.Remove(config.groupId);
                    FireTicketChangedForGroup(config.groupId, config.maxCount);
                }

                _infiniteTicketEndTime = null;
                PlayerPrefs.DeleteKey(KEY_INFINITE_TICKET_END);
                PlayerPrefs.Save();
                OnInfiniteTicketExpired?.Invoke();
                SaveToCloud();
            }

            _wasInfiniteTicketActive = isActive;
        }

        // ─────────────────────────────────────────────────────────────
        // 하트 재생 갱신 (그룹별)
        // ─────────────────────────────────────────────────────────────

        private void UpdateHeartRegen(int groupId, int maxCount, int regenTimeMinutes)
        {
            if (!IsTimeAvailable()) return;

            if (_nextHeartRegenAt.TryGetValue(groupId, out DateTime nextAt) && GetCurrentUtcTime() < nextAt)
                return;

            int count = PlayerPrefs.GetInt(HeartCountKey(groupId), maxCount);
            if (count >= maxCount)
            {
                _nextHeartRegenAt.Remove(groupId);
                return;
            }

            string startTimeStr = PlayerPrefs.GetString(HeartRegenStartKey(groupId), string.Empty);

            if (string.IsNullOrEmpty(startTimeStr))
            {
                var now = GetCurrentUtcTime();
                PlayerPrefs.SetString(HeartRegenStartKey(groupId), now.ToString("O"));
                _nextHeartRegenAt[groupId] = now.AddMinutes(regenTimeMinutes);
                _prefsNeedsSave = true;
                return;
            }

            if (!DateTime.TryParse(startTimeStr, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime startTime))
                return;

            double elapsedMinutes = (GetCurrentUtcTime() - startTime).TotalMinutes;
            int heartsToAdd = (int)(elapsedMinutes / regenTimeMinutes);
            if (heartsToAdd <= 0)
            {
                _nextHeartRegenAt[groupId] = startTime.AddMinutes(regenTimeMinutes);
                return;
            }

            int newCount = Mathf.Min(count + heartsToAdd, maxCount);
            PlayerPrefs.SetInt(HeartCountKey(groupId), newCount);

            if (newCount >= maxCount)
            {
                PlayerPrefs.SetString(HeartRegenStartKey(groupId), string.Empty);
                _nextHeartRegenAt.Remove(groupId);
                EventLog.HeartRefill(LogEventHeartRefillSource.Timer, newCount);    
            }
            else
            {
                DateTime newStart = startTime.AddMinutes(heartsToAdd * regenTimeMinutes);
                PlayerPrefs.SetString(HeartRegenStartKey(groupId), newStart.ToString("O"));
                _nextHeartRegenAt[groupId] = newStart.AddMinutes(regenTimeMinutes);
            }

            _prefsNeedsSave = true;
            FireHeartChangedForGroup(groupId, newCount);
        }

        // ─────────────────────────────────────────────────────────────
        // 하트 소모 / 추가 / 충전 / 조회
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 하트를 1개 소모한다. 무한 하트 활성 시 소모 없이 true 반환.
        /// </summary>
        public bool ConsumeHeart(GameType gameType)
        {
            if (IsInfiniteHeartActive()) {
                EventLog.HeartSpend(0, 0, true);
                return true;
            }

            var config = GetGameConfig(gameType);
            int groupId = config.groupId;
            UpdateHeartRegen(groupId, config.maxCount, config.regenTimeMinutes);

            int count = PlayerPrefs.GetInt(HeartCountKey(groupId), config.maxCount);
            if (count <= 0) return false;

            bool wasFull = count >= config.maxCount;
            int newCount = count - 1;
            PlayerPrefs.SetInt(HeartCountKey(groupId), newCount);

            if (wasFull && IsTimeAvailable())
            {
                var now = GetCurrentUtcTime();
                PlayerPrefs.SetString(HeartRegenStartKey(groupId), now.ToString("O"));
                _nextHeartRegenAt[groupId] = now.AddMinutes(config.regenTimeMinutes);
            }

            EventLog.HeartSpend(count, newCount, false);

            FlushPrefs();
            FireHeartChangedForGroup(groupId, newCount);
            return true;
        }

        /// <summary>
        /// 하트를 amount개 추가한다 (최대치 초과 불가).
        /// </summary>
        public void AddHearts(GameType gameType, int amount)
        {
            var config = GetGameConfig(gameType);
            int groupId = config.groupId;
            UpdateHeartRegen(groupId, config.maxCount, config.regenTimeMinutes);

            int current  = PlayerPrefs.GetInt(HeartCountKey(groupId), config.maxCount);
            int newCount = Mathf.Min(current + amount, config.maxCount);
            PlayerPrefs.SetInt(HeartCountKey(groupId), newCount);

            if (newCount >= config.maxCount)
            {
                PlayerPrefs.SetString(HeartRegenStartKey(groupId), string.Empty);
                _nextHeartRegenAt.Remove(groupId);
            }

            FlushPrefs();
            FireHeartChangedForGroup(groupId, newCount);
        }

        /// <summary>
        /// 하트를 최대치로 즉시 충전한다 (Gold 구매 등 사용).
        /// </summary>
        public void RefillHeartFull(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            int groupId = config.groupId;
            PlayerPrefs.SetInt(HeartCountKey(groupId), config.maxCount);
            PlayerPrefs.SetString(HeartRegenStartKey(groupId), string.Empty);
            _nextHeartRegenAt.Remove(groupId);
            FlushPrefs();
            FireHeartChangedForGroup(groupId, config.maxCount);
        }

        /// <summary>
        /// 현재 하트 수량을 반환한다 (재생 갱신 후).
        /// </summary>
        public int GetHeartCount(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            int groupId = config.groupId;
            UpdateHeartRegen(groupId, config.maxCount, config.regenTimeMinutes);
            return PlayerPrefs.GetInt(HeartCountKey(groupId), config.maxCount);
        }

        public int GetHeartCount()
        {
            if(_uniqueHeartGroupConfigs.Count() == 0) return 0;

            var config = _uniqueHeartGroupConfigs.First();
            int groupId = config.groupId;
            return PlayerPrefs.GetInt(HeartCountKey(groupId), config.maxCount);
        }

        /// <summary>
        /// 하트가 최대치인지 확인한다.
        /// </summary>
        public bool IsHeartFull(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            return PlayerPrefs.GetInt(HeartCountKey(config.groupId), config.maxCount) >= config.maxCount;
        }

        /// <summary>
        /// 다음 하트 1개 재생까지 남은 시간을 반환한다.
        /// 만충 · 무한 하트 활성 · 오프라인 상태이면 Zero를 반환한다.
        /// </summary>
        public TimeSpan GetHeartRegenRemaining(GameType gameType)
        {
            if (IsInfiniteHeartActive()) return TimeSpan.Zero;
            if (!IsTimeAvailable()) return TimeSpan.Zero;

            var config = GetGameConfig(gameType);
            int groupId = config.groupId;
            UpdateHeartRegen(groupId, config.maxCount, config.regenTimeMinutes);

            if (IsHeartFull(gameType)) return TimeSpan.Zero;

            if (!_nextHeartRegenAt.TryGetValue(groupId, out DateTime nextAt))
                return TimeSpan.Zero;

            TimeSpan remaining = nextAt - GetCurrentUtcTime();
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        // ─────────────────────────────────────────────────────────────
        // 티켓 재생 갱신 (그룹별)
        // ─────────────────────────────────────────────────────────────

        private void UpdateTicketRegen(int groupId, int maxCount, int regenTimeMinutes)
        {
            if (!IsTimeAvailable()) return;

            if (_nextTicketRegenAt.TryGetValue(groupId, out DateTime nextAt) && GetCurrentUtcTime() < nextAt)
                return;

            int count = PlayerPrefs.GetInt(TicketCountKey(groupId), maxCount);
            if (count >= maxCount)
            {
                _nextTicketRegenAt.Remove(groupId);
                return;
            }

            string startTimeStr = PlayerPrefs.GetString(TicketRegenStartKey(groupId), string.Empty);

            if (string.IsNullOrEmpty(startTimeStr))
            {
                var now = GetCurrentUtcTime();
                PlayerPrefs.SetString(TicketRegenStartKey(groupId), now.ToString("O"));
                _nextTicketRegenAt[groupId] = now.AddMinutes(regenTimeMinutes);
                _prefsNeedsSave = true;
                return;
            }

            if (!DateTime.TryParse(startTimeStr, null,
                    System.Globalization.DateTimeStyles.RoundtripKind, out DateTime startTime))
                return;

            double elapsedMinutes = (GetCurrentUtcTime() - startTime).TotalMinutes;
            int ticketsToAdd = (int)(elapsedMinutes / regenTimeMinutes);
            if (ticketsToAdd <= 0)
            {
                _nextTicketRegenAt[groupId] = startTime.AddMinutes(regenTimeMinutes);
                return;
            }

            int newCount = Mathf.Min(count + ticketsToAdd, maxCount);
            PlayerPrefs.SetInt(TicketCountKey(groupId), newCount);

            if (newCount >= maxCount)
            {
                PlayerPrefs.SetString(TicketRegenStartKey(groupId), string.Empty);
                _nextTicketRegenAt.Remove(groupId);
                EventLog.TicketRefill(LogEventHeartRefillSource.Timer, newCount);
            }
            else
            {
                DateTime newStart = startTime.AddMinutes(ticketsToAdd * regenTimeMinutes);
                PlayerPrefs.SetString(TicketRegenStartKey(groupId), newStart.ToString("O"));
                _nextTicketRegenAt[groupId] = newStart.AddMinutes(regenTimeMinutes);
            }

            _prefsNeedsSave = true;
            FireTicketChangedForGroup(groupId, newCount);
        }

        // ─────────────────────────────────────────────────────────────
        // 티켓 소모 / 추가 / 충전 / 조회
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 티켓을 1개 소모한다. 무한 티켓 활성 시 소모 없이 true 반환.
        /// </summary>
        public bool ConsumeTicket(GameType gameType, GameTicketConfig config)
        {
            if (IsInfiniteTicketActive()) {
                EventLog.TicketSpend(0, 0, true);
                return true;
            }

            int groupId = config.groupId;
            UpdateTicketRegen(groupId, config.maxCount, config.regenTimeMinutes);

            int count = PlayerPrefs.GetInt(TicketCountKey(groupId), config.maxCount);
            if (count <= 0) return false;

            bool wasFull = count >= config.maxCount;
            int newCount = count - 1;
            PlayerPrefs.SetInt(TicketCountKey(groupId), newCount);

            if (wasFull && IsTimeAvailable())
            {
                var now = GetCurrentUtcTime();
                PlayerPrefs.SetString(TicketRegenStartKey(groupId), now.ToString("O"));
                _nextTicketRegenAt[groupId] = now.AddMinutes(config.regenTimeMinutes);
            }

            EventLog.TicketSpend(count, newCount, false);

            FlushPrefs();
            FireTicketChangedForGroup(groupId, newCount);
            return true;
        }

        /// <summary>
        /// 티켓을 amount개 추가한다 (최대치 초과 불가).
        /// </summary>
        public void AddTickets(GameType gameType, GameTicketConfig config, int amount)
        {
            int groupId = config.groupId;
            UpdateTicketRegen(groupId, config.maxCount, config.regenTimeMinutes);

            int current  = PlayerPrefs.GetInt(TicketCountKey(groupId), config.maxCount);
            int newCount = Mathf.Min(current + amount, config.maxCount);
            PlayerPrefs.SetInt(TicketCountKey(groupId), newCount);

            if (newCount >= config.maxCount)
            {
                PlayerPrefs.SetString(TicketRegenStartKey(groupId), string.Empty);
                _nextTicketRegenAt.Remove(groupId);
            }

            FlushPrefs();
            FireTicketChangedForGroup(groupId, newCount);
        }

        /// <summary>
        /// 티켓을 즉시 전량 충전한다 (Gold 구매 등 사용).
        /// </summary>
        public void RefillTicketFull(GameType gameType)
        {
            var config = GetGameConfig(gameType);

            int groupId = config.groupId;
            PlayerPrefs.SetInt(TicketCountKey(groupId), config.maxCount);
            PlayerPrefs.SetString(TicketRegenStartKey(groupId), string.Empty);
            _nextTicketRegenAt.Remove(groupId);
            FlushPrefs();
            FireTicketChangedForGroup(groupId, config.maxCount);
        }

        /// <summary>
        /// 현재 티켓 수량을 반환한다 (재생 갱신 후).
        /// </summary>
        public int GetTicketCount(GameType gameType, GameTicketConfig config)
        {
            int groupId = config.groupId;
            UpdateTicketRegen(groupId, config.maxCount, config.regenTimeMinutes);
            return PlayerPrefs.GetInt(TicketCountKey(groupId), config.maxCount);
        }

        public int GetTicketCount()
        {
            if(_uniqueTicketGroupConfigs.Count() == 0) return 0;
            
            var config = _uniqueTicketGroupConfigs.First();
            int groupId = config.groupId;
            return PlayerPrefs.GetInt(TicketCountKey(groupId), config.maxCount);
        }

        public bool IsTicketFull(GameType gameType, GameTicketConfig config)
        {
            return PlayerPrefs.GetInt(TicketCountKey(config.groupId), config.maxCount) >= config.maxCount;
        }

        /// <summary>
        /// 전량 충전까지 남은 시간을 반환한다. 티켓이 남아 있거나 오프라인이면 Zero.
        /// </summary>
        public TimeSpan GetTicketRegenRemaining(GameType gameType, GameTicketConfig config)
        {
            if (!IsTimeAvailable()) return TimeSpan.Zero;

            int groupId = config.groupId;
            UpdateTicketRegen(groupId, config.maxCount, config.regenTimeMinutes);

            if (IsTicketFull(gameType, config))
                return TimeSpan.Zero;

            if (!_nextTicketRegenAt.TryGetValue(groupId, out DateTime nextAt))
                return TimeSpan.Zero;

            TimeSpan remaining = nextAt - GetCurrentUtcTime();
            return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
        }

        // ─────────────────────────────────────────────────────────────
        // 광고 충전
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 오늘 해당 게임 그룹에서 광고를 시청한 횟수를 반환한다.
        /// </summary>
        public int GetAdWatchCount(GameType gameType)
        {
            int groupId = GetGameConfig(gameType).groupId;
            string today = GetTodayString();
            string savedDate = PlayerPrefs.GetString(AdWatchDateKey(groupId), string.Empty);
            if (savedDate != today) return 0;
            return PlayerPrefs.GetInt(AdWatchCountKey(groupId), 0);
        }

        /// <summary>
        /// 오늘 해당 게임 그룹에서 광고를 더 시청할 수 있는지 확인한다.
        /// </summary>
        public bool CanWatchAd(GameType gameType)
            => GetAdWatchCount(gameType) < AD_WATCH_MAX_PER_DAY;

        /// <summary>
        /// 해당 게임 그룹의 일일 광고 시청 횟수를 초기화한다 (디버그·테스트용).
        /// </summary>
        public void ResetAdWatchCount(GameType gameType)
        {
            int groupId = GetGameConfig(gameType).groupId;
            PlayerPrefs.DeleteKey(AdWatchCountKey(groupId));
            PlayerPrefs.DeleteKey(AdWatchDateKey(groupId));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// 광고 시청 후 재화를 부분 충전한다.
        /// 하트: +1개 / 티켓: +3개. 하루 그룹별 2회 제한.
        /// 성공 시 true, 횟수 초과 시 false.
        /// </summary>
        public bool WatchAdRefill(GameType gameType)
        {
            if (!CanWatchAd(gameType)) return false;

            var config  = GetGameConfig(gameType);
            int groupId = config.groupId;
            string today = GetTodayString();

            int newWatchCount = GetAdWatchCount(gameType) + 1;
            PlayerPrefs.SetInt(AdWatchCountKey(groupId), newWatchCount);
            PlayerPrefs.SetString(AdWatchDateKey(groupId), today);

            switch (config.type)
            {
                case TicketType.Heart:  
                    AddHearts(gameType, AD_HEART_REFILL_AMOUNT);            
                    EventLog.HeartRefill(LogEventHeartRefillSource.RewardAd, AD_HEART_REFILL_AMOUNT);    
                    EventLog.RewardAdComplete(GameInfo.Instance.adPlacement, LogEventRewardType.Heart, AD_HEART_REFILL_AMOUNT);
                    break;
                case TicketType.Ticket: 
                    AddTickets(gameType, config, AD_TICKET_REFILL_AMOUNT);  
                    EventLog.TicketRefill(LogEventHeartRefillSource.RewardAd, AD_TICKET_REFILL_AMOUNT);   
                    EventLog.RewardAdComplete(GameInfo.Instance.adPlacement, LogEventRewardType.Ticket, AD_TICKET_REFILL_AMOUNT);
                    break;
            }

            FlushPrefs();
            return true;
        }

        // ─────────────────────────────────────────────────────────────
        // 통합 API
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 해당 게임을 플레이할 재화가 있는지 확인한다.
        /// </summary>
        public bool CanPlay(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return true;

            int groupId = config.groupId;
            switch (config.type)
            {
                case TicketType.Heart:
                    if (IsInfiniteHeartActive()) return true;
                    UpdateHeartRegen(groupId, config.maxCount, config.regenTimeMinutes);
                    return PlayerPrefs.GetInt(HeartCountKey(groupId), config.maxCount) > 0;

                case TicketType.Ticket:
                    if (IsInfiniteTicketActive()) return true;
                    UpdateTicketRegen(groupId, config.maxCount, config.regenTimeMinutes);
                    return PlayerPrefs.GetInt(TicketCountKey(groupId), config.maxCount) > 0;

                default: return true;
            }
        }

        /// <summary>
        /// 해당 게임의 재화가 무한인지 확인한다.
        /// </summary>
        /// <param name="gameType"></param>
        /// <returns></returns>
        public bool IsInfiniteResource(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return false;
            return config.type == TicketType.Heart ? IsInfiniteHeartActive() : IsInfiniteTicketActive();
        }

        /// <summary>
        /// 게임 시작 시 재화를 1단위 소모한다. 성공 시 true.
        /// 재화 부족 시 false를 반환하고 OnResourceInsufficient 이벤트를 발생시킨다.
        /// </summary>
        public bool Consume(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return true;

            bool result = config.type switch
            {
                TicketType.Heart  => ConsumeHeart(gameType),
                TicketType.Ticket => ConsumeTicket(gameType, config),
                _                 => true,
            };

            if (!result) OnResourceInsufficient?.Invoke(gameType);
            return result;
        }

        /// <summary>
        /// 현재 보유 수량을 반환한다 (재생 갱신 후).
        /// </summary>
        public int GetCurrentCount(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return 0;

            switch (config.type)
            {
                case TicketType.Heart:  return GetHeartCount(gameType);
                case TicketType.Ticket: return GetTicketCount(gameType, config);
                default:                return 0;
            }
        }

        /// <summary>
        /// 해당 게임의 재화가 최대치인지 확인한다.
        /// </summary>
        /// <param name="gameType"></param>
        /// <returns></returns>
        public bool IsResourceFull(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return false;
            return config.type == TicketType.Heart ? IsHeartFull(gameType) : IsTicketFull(gameType, config);
        }

        /// <summary>
        /// 재생(충전)까지 남은 시간을 반환한다.
        /// 하트: 다음 1개 충전까지 / 티켓: 전량 충전까지
        /// 오프라인 상태이면 Zero.
        /// </summary>
        public TimeSpan GetRegenRemaining(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return TimeSpan.Zero;

            return config.type switch
            {
                TicketType.Heart  => GetHeartRegenRemaining(gameType),
                TicketType.Ticket => GetTicketRegenRemaining(gameType, config),
                _                 => TimeSpan.Zero,
            };
        }

        /// <summary>
        /// 오프라인 상태일 때 "--:--", 아닐 때 mm:ss (1시간 이상이면 hh:mm:ss) 형식 문자열을 반환한다.
        /// </summary>
        public string GetRegenRemainingText(GameType gameType, bool allowHours = false)
        {
            if (_isOfflineMode) return "--:--";
            TimeSpan t = GetRegenRemaining(gameType);
            if (allowHours && t.Hours > 0) return t.ToString(@"hh\:mm\:ss");
            return t.ToString(@"mm\:ss");
        }

        /// <summary>
        /// 무한 재화 남은 시간 텍스트. 오프라인이면 "--:--", 1시간 이상이면 hh:mm:ss, 아니면 mm:ss.
        /// </summary>
        public string GetInfiniteRemainingText(GameType gameType)
        {
            if (_isOfflineMode) return "--:--";
            var config = GetGameConfig(gameType);
            TimeSpan t = config.type == TicketType.Heart
                ? GetInfiniteHeartRemaining()
                : GetInfiniteTicketRemaining();
            return t.Hours > 0 ? t.ToString(@"hh\:mm\:ss") : t.ToString(@"mm\:ss");
        }

        /// <summary>
        /// 재화를 즉시 최대치로 충전한다 (Gold 구매 등 사용).
        /// </summary>
        public void RefillFull(GameType gameType)
        {
            var config = GetGameConfig(gameType);
            if (!config.HasResource) return;

            switch (config.type)
            {
                case TicketType.Heart:  RefillHeartFull(gameType);          break;
                case TicketType.Ticket: RefillTicketFull(gameType); break;
            }
        }

        // ─────────────────────────────────────────────────────────────
        // 클라우드 저장 / 복원
        // ─────────────────────────────────────────────────────────────

        /// <summary>
        /// 현재 하트·티켓 수량과 무한 아이템 만료 시각을 HeartSaveData로 반환한다.
        /// </summary>
        public HeartSaveData GetHeartSaveData()
        {
            var data = new HeartSaveData();

            foreach (var config in _uniqueHeartGroupConfigs)
            {
                data.heartGroups.Add(new GroupResourceData
                {
                    groupId = config.groupId,
                    count   = PlayerPrefs.GetInt(HeartCountKey(config.groupId), config.maxCount),
                });
            }

            foreach (var config in _uniqueTicketGroupConfigs)
            {
                data.ticketGroups.Add(new GroupResourceData
                {
                    groupId = config.groupId,
                    count   = PlayerPrefs.GetInt(TicketCountKey(config.groupId), config.maxCount),
                });
            }

            data.infiniteHeartEndTime  = PlayerPrefs.GetString(KEY_INFINITE_HEART_END,   string.Empty);
            data.infiniteTicketEndTime = PlayerPrefs.GetString(KEY_INFINITE_TICKET_END, string.Empty);

            return data;
        }

        /// <summary>
        /// 클라우드에서 받아온 HeartSaveData를 PlayerPrefs에 적용한다.
        /// 리젠 시작 시각은 초기화(재설치 후 리젠 재시작 허용).
        /// </summary>
        public void ApplyHeartSaveData(HeartSaveData data)
        {
            if (data == null) return;

            foreach (var g in data.heartGroups)
            {
                PlayerPrefs.SetInt(HeartCountKey(g.groupId), g.count);
                PlayerPrefs.SetString(HeartRegenStartKey(g.groupId), string.Empty);
                _nextHeartRegenAt.Remove(g.groupId);
                FireHeartChangedForGroup(g.groupId, g.count);
            }

            foreach (var g in data.ticketGroups)
            {
                PlayerPrefs.SetInt(TicketCountKey(g.groupId), g.count);
                PlayerPrefs.SetString(TicketRegenStartKey(g.groupId), string.Empty);
                _nextTicketRegenAt.Remove(g.groupId);
                FireTicketChangedForGroup(g.groupId, g.count);
            }

            if (!string.IsNullOrEmpty(data.infiniteHeartEndTime))
            {
                PlayerPrefs.SetString(KEY_INFINITE_HEART_END, data.infiniteHeartEndTime);
                _infiniteHeartEndTime   = ParseUtcEndTime(KEY_INFINITE_HEART_END);
                _wasInfiniteHeartActive = IsInfiniteHeartActive();
            }
            else
            {
                PlayerPrefs.DeleteKey(KEY_INFINITE_HEART_END);
                _infiniteHeartEndTime   = null;
                _wasInfiniteHeartActive = false;
            }

            if (!string.IsNullOrEmpty(data.infiniteTicketEndTime))
            {
                PlayerPrefs.SetString(KEY_INFINITE_TICKET_END, data.infiniteTicketEndTime);
                _infiniteTicketEndTime   = ParseUtcEndTime(KEY_INFINITE_TICKET_END);
                _wasInfiniteTicketActive = IsInfiniteTicketActive();
            }
            else
            {
                PlayerPrefs.DeleteKey(KEY_INFINITE_TICKET_END);
                _infiniteTicketEndTime   = null;
                _wasInfiniteTicketActive = false;
            }

            PlayerPrefs.Save();
        }

        // ─────────────────────────────────────────────────────────────
        // Unity 생명주기
        // ─────────────────────────────────────────────────────────────

        private float _regenCheckTimer;
        private const float REGEN_CHECK_INTERVAL = 10f;

        private void Update()
        {
            _regenCheckTimer += Time.deltaTime;
            if (_regenCheckTimer < REGEN_CHECK_INTERVAL) return;

            _regenCheckTimer = 0f;

            CheckInfiniteHeartExpiry();
            CheckInfiniteTicketExpiry();

            if (!IsTimeAvailable()) return;

            // 고유 하트 그룹만 순회 (중복 처리 없음)
            foreach (var config in _uniqueHeartGroupConfigs)
                UpdateHeartRegen(config.groupId, config.maxCount, config.regenTimeMinutes);

            // 고유 티켓 그룹 순회
            foreach (var config in _uniqueTicketGroupConfigs)
                UpdateTicketRegen(config.groupId, config.maxCount, config.regenTimeMinutes);

            if (_prefsNeedsSave)
            {
                PlayerPrefs.Save();
                _prefsNeedsSave = false;
            }
        }

        private bool _serverTimeInitialized = false;

        protected override void Awake()
        {
            base.Awake();
            NetworkChecker.OnConnectivityChanged += OnNetworkConnectivityChanged;

            // NetworkChecker가 이미 첫 체크를 완료한 경우 이벤트를 놓칠 수 있으므로 현재 상태를 즉시 반영
            if (NetworkChecker.Instance != null && NetworkChecker.Instance.IsInitialized)
                OnNetworkConnectivityChanged(NetworkChecker.Instance.IsConnected);

            StartCoroutine(ServerTimeManager.Instance.FetchServerTime(FetchServerCallback));
            BuildConfigMap();
        }

        private void OnDestroy()
        {
            NetworkChecker.OnConnectivityChanged -= OnNetworkConnectivityChanged;
        }

        private void OnNetworkConnectivityChanged(bool isConnected)
        {
            _isOfflineMode = !isConnected;

            if (isConnected && !_serverTimeInitialized)
                StartCoroutine(ServerTimeManager.Instance.FetchServerTime(FetchServerCallback));
        }

        private void FetchServerCallback(bool success)
        {
            _infiniteHeartEndTime    = ParseUtcEndTime(KEY_INFINITE_HEART_END);
            _infiniteTicketEndTime   = ParseUtcEndTime(KEY_INFINITE_TICKET_END);
            _wasInfiniteHeartActive  = IsInfiniteHeartActive();
            _wasInfiniteTicketActive = IsInfiniteTicketActive();

            if (!IsTimeAvailable()) return;

            _serverTimeInitialized = true;

            foreach (var config in _uniqueHeartGroupConfigs)
                UpdateHeartRegen(config.groupId, config.maxCount, config.regenTimeMinutes);

            foreach (var config in _uniqueTicketGroupConfigs)
                UpdateTicketRegen(config.groupId, config.maxCount, config.regenTimeMinutes);

            if (_prefsNeedsSave)
            {
                PlayerPrefs.Save();
                _prefsNeedsSave = false;
            }
        }

        private void BuildConfigMap()
        {
            _configMap = new Dictionary<int, GameTicketConfig>(_gameConfigs.Count);
            var heartGroupSet  = new HashSet<int>();
            var ticketGroupSet = new HashSet<int>();
            _uniqueHeartGroupConfigs  = new List<GameTicketConfig>();
            _uniqueTicketGroupConfigs = new List<GameTicketConfig>();

            foreach (var config in _gameConfigs)
            {
                _configMap[config.gameId] = config;

                if (config.type == TicketType.Heart && heartGroupSet.Add(config.groupId))
                    _uniqueHeartGroupConfigs.Add(config);
                else if (config.type == TicketType.Ticket && ticketGroupSet.Add(config.groupId))
                    _uniqueTicketGroupConfigs.Add(config);
            }

            _heartTypeGameConfig = _uniqueHeartGroupConfigs.First();
            _ticketTypeGameConfig = _uniqueTicketGroupConfigs.First();
        }
    }
}
