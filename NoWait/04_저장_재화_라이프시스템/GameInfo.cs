using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using FinalFlow;

#if UNITY_ANDROID
using GooglePlayGames;
#endif
using Singular;
using UnityEngine;
#if USE_FB == true
using Facebook.Unity;
#endif
#if USE_GA == true
using GameAnalyticsSDK;
#endif
#if USE_FIREBASE == true
// using GameAnalyticsSDK;
#endif

namespace Shorts
{

	public enum LogEventType
	{
		Unique,
		DailyUnique,
		Normal,
	}

	[System.Serializable]
	public class ChannelGameSaveData
	{
		/// <summary>
		/// 형식 : key = "Game{(int)gameType}"
		/// </summary>
		public string key;
		public int Id;
		public int LastStageId;
		public int BestScore;
		public int StageStar;
		public int PlayCount;
		public int CurrentStagePlayCount;
		public bool IsShowHowTo;
		public bool IsPlayed;
		public bool IsLiked;
		public bool IsStared;
		public int DailyRewardCount;
		public int LastDailyRewardDay;
		public string customSaveData;

		public ChannelGameSaveData()
		{
		}

		public ChannelGameSaveData(GameType gameType)
		{
			key = $"Game{(int)gameType}";
			Id = (int)gameType;
		}

		public void SetType(GameType gameType)
		{
			key = $"Game{(int)gameType}";
			Id = (int)gameType;
		}

		public virtual void Save(GameBaseProperty property)
		{
			LastStageId = property.LastStageId;
			BestScore = property.BestScore;
			// StageStar는 개별 스테이지별로 저장되므로 최고 별점만 수집 (필요시 변경 가능)
			int maxStageStar = 0;
			for (int i = 1; i <= property.stageCount; i++)
			{
				maxStageStar = Mathf.Max(maxStageStar, property.GetStageStar(i));
			}
			StageStar = maxStageStar;
			PlayCount = property.PlayCount;
			CurrentStagePlayCount = property.CurrentStagePlayCount;
			IsShowHowTo = property.IsShowHowTo;
			IsPlayed = property.IsPlayed;
			IsLiked = property.IsLiked;
			IsStared = property.IsStared;
			DailyRewardCount = property.DailyRewardCount;
			LastDailyRewardDay = (int)property.LastDailyRewardDay;
		}
		public virtual void Load(GameBaseProperty property)
		{
			// LastStageId는 현재 값보다 클 때만 적용
			if (LastStageId > property.LastStageId)
			{
				PlayerPrefs.SetInt($"LastStageId{(int)property.type}", LastStageId);
			}

			// BestScore는 현재 값보다 클 때만 적용
			if (BestScore > property.BestScore)
			{
				PlayerPrefs.SetInt($"BestScore{(int)property.type}", BestScore);
			}

			PlayerPrefs.SetInt($"GameTypePoint_{(int)property.type}", PlayCount);

			// 나머지 값들은 그대로 적용 (필요시 조건부 적용으로 변경 가능)
			property.IsShowHowTo = IsShowHowTo;
			property.IsPlayed = IsPlayed;
			property.IsLiked = IsLiked;
			property.IsStared = IsStared;
			property.DailyRewardCount = DailyRewardCount;
			property.LastDailyRewardDay = (System.DayOfWeek)LastDailyRewardDay;
		}
	}

	public partial class GameInfo : MonoSingleton<GameInfo>
	{

		public GameSpriteProperty spriteProperty;

		public DeviceTier deviceTier = DeviceTier.Medium;

		public const string LANGUAGE_KEY = "LANGUAGE_KEY";
		public string GetLocale() => PlayerPrefs.GetString(LANGUAGE_KEY, "en-US");

		//	Game Properties
		public ShortsModeType GetShortsMode() => shortsMode;
		public void SetShortsMode(ShortsModeType mode) => shortsMode = mode;

		[SerializeField] private ShortsModeType shortsMode = ShortsModeType.Timeline;

		public EncryptedPref<int> adPoint = new("AdPoint", 0);
		public EncryptedPref<int> gold = new("Gold", 200);
		public EncryptedPref<int> totalScore = new("TotalScore", 1000);
		public EncryptedPref<bool> noAds = new("NOADS", false);
		public EncryptedPref<bool> tutorialSwipeCompleted = new("TutorialSwipeCompleted", false);
		public EncryptedPref<bool> tutorialFeaturedCompleted = new("TutorialFeaturedCompleted", false);

		public List<ChannelGameSaveData> channelGameSaveData = new();

		public bool GetNoAdsState() => noAds.Value;

		public EncryptedPref<int> TotalPlayCount = new("TotalPlayCount", 0);

		public EncryptedPref<int> LastPlayGameId = new("LastPlayGameId", 0);
        public int LastPlayStageId = 0;

		public EncryptedPref<string> attendanceDate = new("ATTENDANCE_DATE", "");
		public EncryptedPref<int> attendanceCount = new("ATTENDANCE_COUNT", 0);
		public EncryptedPref<bool> youtubeFollow = new("YOUTUBEFOLLOW", false);
		public EncryptedPref<bool> tiktokFollow = new("TIKTOKFOLLOW", false);
		public EncryptedPref<bool> instagramFollow = new("INSTAGRAMFOLLOW", false);

		public EncryptedPref<int> CheckIn = new("CheckIn", 0);
		public EncryptedPref<string> CheckDate = new("CheckDate", "");
		public EncryptedPref<string> FirstLaunchTime = new("FirstLaunchTime", "");
		public bool IsAdProtectedByTime()
		{
			if (string.IsNullOrEmpty(FirstLaunchTime.Value)) return true;
			return dcUtil.GetElapseTime(FirstLaunchTime.Value) < 24 * 3600;
		}

		public EncryptedPref<bool> IsReceivedFirstDayHeartBonus = new("IsReceivedFirstDayHeartBonus", false);
		public EncryptedPref<bool> IsReceivedFirstDayTicketBonus = new("IsReceivedFirstDayTicketBonus", false);

		public EncryptedPref<bool> ShowFirstResultBanner = new("ShowFirstResultBanner", true);

		// public EncryptedPref<int> TodayInterstitialCount = new("TodayInterstitialCount", 0);
		public int TodayInterstitialCount = 0;
		public EncryptedPref<string> LastInterstitialCountDate = new("LastInterstitialCountDate", "");
		public EncryptedPref<string> LastNoAdsPopupShowDate = new("LastNoAdsPopupShowDate", "");
		public EncryptedPref<string> LastPremiumPackPopupShowDate = new("LastPremiumPackPopupShowDate", "");
		
		public EncryptedPref<bool> IsBuyLimitedHeartPack = new("IsBuyLimitedHeartPack", false);
		public EncryptedPref<string> LastLimitedHeartPopupShowDate = new("LastLimitedHeartPopupShowDate", "");

		public EncryptedPref<bool> IsShownLimitedHeartPackPopup = new("IsShownLimitedHeartPackPopup", false);

		public EncryptedPref<bool> IsShownGiftTotalScorePopup = new("IsShownGiftTotalScorePopup", false);
		public EncryptedPref<bool> IsShownBuyTotalScorePackPopup = new("IsShownBuyTotalScorePackPopup", false);
		public EncryptedPref<bool> IsShownBuyTotalScorePack10000Popup = new("IsShownBuyTotalScorePack10000Popup", false);

		// [Header("부활관련")]
		public EncryptedPref<int> ContinueCount = new("ContinueCount", 0);
		public EncryptedPref<bool> IsFirstContinue = new("IsFirstContinue", true);

		// EventLog 관련
		public EncryptedPref<int> PayingCount = new("PayingCount", 0);
		public bool IsPayingUser => PayingCount.Value > 0 || GetNoAdsState() == true;
		public LogEventGamePlayLocation gamePlayLocation = LogEventGamePlayLocation.NA;
		public LogEventPurchaseLocation purchaseLocation = LogEventPurchaseLocation.NA;
		public void SetPurchaseLocation(LogEventPurchaseLocation location) {
			purchaseLocation = location;
			if(location != LogEventPurchaseLocation.NA)
				FinalFlow.EventLog.PurchaseShow(purchaseLocation);
		}

		public LogEventPlacement adPlacement = LogEventPlacement.NA;
		public void SetAdPlacement(LogEventPlacement placement) {
			adPlacement = placement;
			switch(adPlacement) {
				case LogEventPlacement.InterMove:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Interstitial);	break;
				case LogEventPlacement.InterRetry:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Interstitial);	break;
				case LogEventPlacement.InterWins:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Interstitial);	break;
				case LogEventPlacement.InterTimeup:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Interstitial);	break;
				case LogEventPlacement.InterGetCoin:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Interstitial);	break;
				case LogEventPlacement.RwRevive:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
				case LogEventPlacement.RwX2Coin:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
				case LogEventPlacement.RwHeartRefill:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
				case LogEventPlacement.RwTicketRefill:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
				case LogEventPlacement.RwBonusCoin:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
				case LogEventPlacement.RwItem:	FinalFlow.EventLog.AdOpportunity(adPlacement, LogEventAdType.Reward);	break;
			}
		}

		public int ShownNoCoinPopupCount
		{
			get => PlayerPrefs.GetInt("ShownNoCoinPopupCount", 0);
			set => PlayerPrefs.SetInt("ShownNoCoinPopupCount", value);
		}

		public int LastResultInterstitialSeconds = 0;
		public int LastResumeInterstitialSeconds = 0;
		public int AppOpenTimeSeconds = 0;

		public const int AdPointForReview = 200;
		public const int AdPointForBanner = 80;
		public const int AdPointForInterstitial = 300;
		public const int ResultInterstitialIntervalSeconds = 120;
		public const int ResumeInterstitialIntervalSeconds = 120;
		public const int AppOpenTimerForInterstitial = 120;

		public const int HeartTicketRefillPrice = 900;
		public const int PromotionRewardAdCoin = 100;
		public const int PromotionRewardAdRegenSec = 86400;

		public const int EasyStageReward = 5;

		public bool IsOnPurchasing = false;
		public bool isOnRewardAd = false;
		public bool isOnInterstitial = false;

		#region Daily Reward

		public int DailyReviveMaxCount = 5;
		public int DailyTwiceMaxCount = 5;
		public int DailyItemAdMaxCount = 3;

		public int DailyRewardReviveCount
		{
			get
			{
				if(LastDailyRewardReviveDate == dcUtil.GetDate_UTC())
				{
					return PlayerPrefs.GetInt("DailyRewardReviveCount", 0);
				}
				else
				{
					PlayerPrefs.SetInt("DailyRewardReviveCount", 0);
					return 0;
				}
			}
			set => PlayerPrefs.SetInt("DailyRewardReviveCount", value);	
		}
		public int DailyRewardTwiceCount
		{
			get
			{
				if(LastDailyRewardTwiceDate == dcUtil.GetDate_UTC())
				{
					return PlayerPrefs.GetInt("DailyRewardTwiceCount", 0);
				}
				else
				{
					PlayerPrefs.SetInt("DailyRewardTwiceCount", 0);
					return 0;
				}
			}
			set => PlayerPrefs.SetInt("DailyRewardTwiceCount", value);
		}

		public int DailyItemAdCount
		{
			get
			{
				if(LastDailyItemAdDate == dcUtil.GetDate_UTC())
				{
					return PlayerPrefs.GetInt("DailyItemAdCount", 0);
				}
				else
				{
					PlayerPrefs.SetInt("DailyItemAdCount", 0);
					return 0;
				}
			}
			set => PlayerPrefs.SetInt("DailyItemAdCount", value);
		}

		public string LastDailyRewardReviveDate
		{
			get => PlayerPrefs.GetString("LastDailyRewardReviveDate", "");
			set => PlayerPrefs.SetString("LastDailyRewardReviveDate", value);
		}
		public string LastDailyRewardTwiceDate
		{
			get => PlayerPrefs.GetString("LastDailyRewardTwiceDate", "");
			set => PlayerPrefs.SetString("LastDailyRewardTwiceDate", value);
		}
		public string LastDailyItemAdDate
		{
			get => PlayerPrefs.GetString("LastDailyItemAdDate", "");
			set => PlayerPrefs.SetString("LastDailyItemAdDate", value);
		}

		public bool IsAvailableDailyRewardRevive
		{
			get => LastDailyRewardReviveDate != dcUtil.GetDate_UTC() || DailyRewardReviveCount < DailyReviveMaxCount;
		}

		public bool IsAvailableDailyRewardTwice
		{
			get => LastDailyRewardTwiceDate != dcUtil.GetDate_UTC() || DailyRewardTwiceCount < DailyTwiceMaxCount;
		}

		public bool IsAvailableDailyItemAd
		{
			get => LastDailyItemAdDate != dcUtil.GetDate_UTC() || DailyItemAdCount < DailyItemAdMaxCount;
		}
		#endregion

		public bool IsTutorial
		{
			get; set;
		} = false;


		public int Gold => gold.Value;

		public bool ReviveByCoin
		{
			get
			{
				return PlayerPrefs.GetInt("ReviveByCoin", 0) == 1 ? true : false;
			}
			set
			{
				PlayerPrefs.SetInt("ReviveByCoin", value == true ? 1 : 0);
			}
		}

		public void IncreaseGold(int amount)
		{
			gold.Value += amount;
			totalScore.Value += amount;
#if !UNITY_EDITOR && UNITY_ANDROID
			PlayGamesPlatform.Instance.ReportScore(totalScore.Value, "CgkI25Xbyq0IEAIQCg", (bool success) =>
			{
				if (success)
				{
					dcUtil.Log("Success to report score. leaderboardId: " + "CgkI25Xbyq0IEAIQCg");
				}
			});
#elif !UNITY_EDITOR && UNITY_IOS
			GameCenter.ReportScore(totalScore.Value, "CgkI25Xbyq0IEAIQCg");
#endif
			Save();
		}

		public void IncreaseShopGold(int amount)
		{
			gold.Value += amount;
			Save();
		}
		public bool DecreaseGold(int amount)
		{
			if (gold.Value < amount)
				return false;
			gold.Value -= amount;
			Save();
			MainController.Instance?.mainSoundController.PlayEffect("HIT-METAL-COIN-MULTIPLE");
			return true;
		}


		public int TotalScore => totalScore.Value;

		public const int PriceContinue = 100;

		//	Common Properties
		public bool UseVibrate
		{
			get
			{
				return PlayerPrefs.GetInt("UseVibrate", 1) == 1 ? true : false;
			}
			set
			{
				PlayerPrefs.SetInt("UseVibrate", value == true ? 1 : 0);
			}
		}

		public bool UseSound
		{
			get
			{
				return PlayerPrefs.GetInt("UseSound", 1) == 1 ? true : false;
			}
			set
			{
				PlayerPrefs.SetInt("UseSound", value == true ? 1 : 0);
			}
		}

		public bool PurchaseNoAds
		{
			get
			{
				return noAds.Value;
			}
			set
			{
				noAds.Value = value;
				if (value == true)
				{
					AdManager.Instance.HideBanner();
					AdManager.Instance.ClearBanner();
				}
			}
		}

		public int AdPoint => adPoint.Value;

		public void IncreaseAdPoint(int point)
		{
			adPoint.Value += point;
			if (adPoint.Value >= AdPointForBanner)
			{
				AdManager.Instance.ShowBanner();
			}
		}

		public void IncreaseInterstitialCount()
		{
			string today = dcUtil.GetDate();
			if (LastInterstitialCountDate.Value != today)
			{
				TodayInterstitialCount = 1;
				LastInterstitialCountDate.Value = today;
			}
			else
			{
				TodayInterstitialCount++;
			}
			Save();
		}

		#region Cloud Save
		public class GameSaveData
		{
			public List<EncryptedPrefData> encryptedPrefs = new();
			public List<ChannelGameSaveData> channelGameSaveData = new();
			public HeartSaveData heartSaveData = new();
		}

		public bool IsInited() {
			return PlayerPrefs.GetInt("GameInfo.Inited", 0) == 1;
		}

		public async Task CheckCloudData()
		{

			if (PlayerPrefs.GetInt("GameInfo.Inited", 0) == 0)
			{
				PlayerPrefs.SetInt("GameInfo.Inited", 1);
				await LoadAsync();
			}
			else
			{
				SyncGameData();
			}
		}

		public void Save()
		{
			Debug.Log("Cloud Save");

			var json = ShortsGameSaveSerializer.Serialize(this);
			CloudSaveManager.Save(json);

			dcUtil.Log(json);
		}

		[ContextMenu("SyncGameData")]
		public void SyncGameData()
		{
			foreach (var game in MainController.Instance.gameListProperty.list)
			{
				var data = channelGameSaveData.Find(x => x.Id == (int)game.type);
				if (data == null && game.PlayCount > 0)
				{
					ChannelGameSaveData newData = new ChannelGameSaveData(game.type);
					channelGameSaveData.Add(newData);
					data = newData;
				}
				GameInfo.Instance.SyncChannelGameSaveData(game.type, game);
			}
		}

		public void Load(Action<string> callback)
		{
			Debug.Log("Cloud Load");
			CloudSaveManager.Load(json =>
			{
				if (json.Length > 0)
				{
					ShortsGameSaveSerializer.Deserialize(this, json);
				}
				callback?.Invoke(json);
			});
		}


		public Task<string> LoadAsync()
		{
			var tcs = new TaskCompletionSource<string>();
			Load(json =>
			{
				tcs.SetResult(json);
			});
			return tcs.Task;
		}


		[ContextMenu("DeleteData")]
		public async Task DeleteDataAsync()
		{
			dcUtil.Log();
			await CloudSaveManager.DeleteData();
			// ShortsGameSaveSerializer.Clear(this);

			PlayerPrefs.DeleteAll();

			ShortsUIManager.Instance.popupConfirm.Show("앱을 재시작해주세요", CommonUIType.Dark3D, UIPopupConfirmType.Confirm, null, null);

			// UnityEngine.SceneManagement.SceneManager.LoadScene(0);
		}

		#endregion



		public bool ForceAds
		{
			get; set;
		}

		public bool ForceNoAds
		{
			get; set;
		}

		// Use this for initialization
		void Start()
		{

			ForceAds = false;
			ForceNoAds = false;

			// #if USE_FIREBASE == true
			// 		Firebase.FirebaseApp.CheckAndFixDependenciesAsync().ContinueWith(task => {
			// 			var dependencyStatus = task.Result;
			// 			if (dependencyStatus == Firebase.DependencyStatus.Available) {
			// 				// Create and hold a reference to your FirebaseApp,
			// 				// where app is a Firebase.FirebaseApp property of your application class.
			// 				// appFirebase = Firebase.FirebaseApp.DefaultInstance;

			// 				// Set a flag here to indicate whether Firebase is ready to use by your app.
			// 			} else {
			// 				UnityEngine.Debug.LogError(System.String.Format(
			// 				"Could not resolve all Firebase dependencies: {0}", dependencyStatus));
			// 				// Firebase Unity SDK is not safe to use here.
			// 			}
			// 		});
			// #endif
		}

		public static void LogEvent(string name, LogEventType type = LogEventType.Normal)
		{
			// if (GameInfo.Property.IsDev() == true)
			// 	return;

			switch (type)
			{
				case LogEventType.Unique:
					{
						string eventLogName = $"EVENTLOG_{name}";
						if (PlayerPrefs.GetInt(eventLogName, 0) == 1)
						{
							return;
						}

						PlayerPrefs.SetInt(eventLogName, 1);
					}
					break;
				case LogEventType.DailyUnique:
					{
						string eventLogName = $"EVENTLOG_{name}";
						if (PlayerPrefs.GetString(eventLogName, "") == dcUtil.GetDate_UTC())
							return;

						PlayerPrefs.SetString(eventLogName, dcUtil.GetDate_UTC());
					}
					break;
			}
#if DEBUG
			dcUtil.Log(name);
#endif
#if !DEBUG || TEST_EVENTLOG
	#if USE_FIREBASE
			BB.FirebaseManager.Event(name);
	#endif
	#if USE_SINGULAR
			SingularSDK.Event(name);
	#endif
#endif
		}

		/*
		- 이벤트의 유니크 체크를 name을 기준으로 한다. number의 입력값은 상관이 없음.
		*/
		public static void LogEvent(string name, int number, LogEventType type)
		{
			// if (GameInfo.Property.IsDev() == true)
			// 	return;

			switch (type)
			{
				case LogEventType.Unique:
					{
						string eventLogName = $"EVENTLOG_{name}";
						if (PlayerPrefs.GetInt(eventLogName, 0) == 1)
						{
							return;
						}

						PlayerPrefs.SetInt(eventLogName, 1);
					}
					break;
				case LogEventType.DailyUnique:
					{
						string eventLogName = $"EVENTLOG_{name}";
						if (PlayerPrefs.GetString(eventLogName, "") == dcUtil.GetDate_UTC())
							return;

						PlayerPrefs.SetString(eventLogName, dcUtil.GetDate_UTC());
					}
					break;
			}
			string eventName = $"{name}_{number}";
#if DEBUG
			dcUtil.Log(eventName);
#endif
#if !DEBUG || TEST_EVENTLOG
	#if USE_FIREBASE
			BB.FirebaseManager.Event(eventName);
	#endif
	#if USE_SINGULAR
			SingularSDK.Event(eventName);
	#endif
#endif
		}

		public static void LogEventMMP(string name, LogEventType type = LogEventType.Normal)
		{
			// 신규 파라메터 이벤트 적용으로 인한 비활성 처리 - 260320
			// LogEvent(name, type);
			return;
		}
		public static void LogEventMMP(string name, int number, LogEventType type)
		{
			string eventName = $"{name}_{number}";
			LogEventMMP(eventName, type);
		}

		#region ChannelGameSaveData Management

		/// <summary>
		/// GameType으로 ChannelGameSaveData 가져오기 (없으면 생성)
		/// </summary>
		public ChannelGameSaveData GetOrCreateChannelGameSaveData(GameType gameType)
		{
			if (gameType == GameType.NA)
				return null;

			string key = $"Game{(int)gameType}";
			var data = channelGameSaveData.Find(x => x.key == key);

			if (data == null)
			{
				data = new ChannelGameSaveData(gameType);
				channelGameSaveData.Add(data);
			}

			return data;
		}

		/// <summary>
		/// GameBaseProperty의 현재 PlayerPrefs 값을 ChannelGameSaveData로 수집
		/// </summary>
		public ChannelGameSaveData CollectFromGameBaseProperty(GameBaseProperty property)
		{
			if (property == null || property.type == GameType.NA)
				return null;

			ChannelGameSaveData data = null;
			switch (property.type)
			{
				case GameType.DrawArrow:
					data = new DrawArrowSaveLoad();
					data.SetType(property.type);
					break;
				case GameType.DropKitty:
					data = new DropAway.DropKittySaveLoad();
					data.SetType(property.type);
					break;
				default:
					data = new ChannelGameSaveData(property.type);
					break;
			}
			// data = new ChannelGameSaveData(property.type);

			data.Save(property);

			return data;
		}

		/// <summary>
		/// ChannelGameSaveData를 GameBaseProperty의 PlayerPrefs에 반영
		/// </summary>
		public void ApplyToGameBaseProperty(ChannelGameSaveData data, GameBaseProperty property)
		{
			if (data == null || property == null)
				return;

			if (data.Id != (int)property.type)
			{
				dcUtil.LogError($"GameType mismatch: data.Id={data.Id}, property.type={property.type}");
				return;
			}

			data.Load(property);
		}

		/// <summary>
		/// 특정 게임의 데이터를 수집하여 channelGameSaveData 리스트 업데이트
		/// </summary>
		public void SyncChannelGameSaveData(GameType gameType, GameBaseProperty property)
		{
			if (gameType == GameType.NA || property == null)
				return;

			var collectedData = CollectFromGameBaseProperty(property);
			if (collectedData == null)
				return;

			// 기존 데이터 찾기
			string key = $"Game{(int)gameType}";
			int index = channelGameSaveData.FindIndex(x => x.key == key);

			if (index >= 0)
			{
				// 기존 데이터 업데이트
				channelGameSaveData[index] = collectedData;
			}
			else
			{
				// 새 데이터 추가
				channelGameSaveData.Add(collectedData);
			}
		}

		public void AddPlayCount(GameType gameType)
		{
			if (gameType == GameType.NA || gameType >= GameType.Promotion_Page)
				return;

			GetOrCreateChannelGameSaveData(gameType).PlayCount++;
		}

		#endregion

		#region Timeline

		public int GetGamePlayPoint(GameType gameType)
		{
			if (gameType == GameType.NA)
				return 0;
			string name = $"GameTypePoint_{(int)gameType}";
			return PlayerPrefs.GetInt(name, 0);
		}
		public int GetGenrePoint(GameGenreType1 gameGenreType)
		{
			if (gameGenreType == GameGenreType1.NA)
				return 0;
			string name = $"Genre1Point_{(int)gameGenreType}";
			return PlayerPrefs.GetInt(name, 0);
		}
		public GameGenderType GetGenderType()
		{
			int malePoint = PlayerPrefs.GetInt("GenderPoint_1", 0);
			int femalePoint = PlayerPrefs.GetInt("GenderPoint_2", 0);
			return malePoint > femalePoint ? GameGenderType.Male : (malePoint < femalePoint ? GameGenderType.Female : GameGenderType.NA);
		}

		public void IncreaseGenderPoint(GameGenderType genderType)
		{
			if (genderType == GameGenderType.NA)
				return;
			string name = $"GenderPoint_{(int)genderType}";
			PlayerPrefs.SetInt(name, PlayerPrefs.GetInt(name, 0) + 1);
		}
		public void IncreaseGenrePoint(GameGenreType1 gameGenreType)
		{
			if (gameGenreType == GameGenreType1.NA)
				return;
			string name = $"Genre1Point_{(int)gameGenreType}";
			PlayerPrefs.SetInt(name, PlayerPrefs.GetInt(name, 0) + 1);
		}
		public void IncreaseGamePlayPoint(GameType gameType)
		{
			if (gameType == GameType.NA)
				return;
			string name = $"GameTypePoint_{(int)gameType}";
			PlayerPrefs.SetInt(name, PlayerPrefs.GetInt(name, 0) + 1);
		}

		public void CheckInGame()
        {
			if (string.IsNullOrEmpty(FirstLaunchTime.Value))
			{
				FirstLaunchTime.Value = dcUtil.ToString(DateTime.Now);
			}

            if (CheckDate.Value != dcUtil.GetDate())
            {
                CheckIn.Value++;
                CheckDate.Value = dcUtil.GetDate();
                // switch (CheckIn.Value)
                // {
                //     case 1:
                //     case 2:
                //     case 3:
                //     case 4:
                //     case 5:
                //     case 6:
                //     case 7:
                //     case 14:
                //     case 21:
                //     case 30:
                //     case 60:
                //     case 90:
                //         LogEventMMP($"checkin{CheckIn.Value:D2}", LogEventType.Unique); break;
                // }
            }
        }

		#endregion
	}
}
