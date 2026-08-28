using System;
using System.Collections.Generic;
using System.Reflection;
using Newtonsoft.Json;
using SimpleJSON;
using UnityEngine;
using UnityEngine.Purchasing.MiniJSON;

namespace Shorts
{
	public static class ShortsGameSaveSerializer
	{
		// ---------------------------
		// SAVE
		// ---------------------------
		public static string Serialize(GameInfo info)
		{
			var saveData = new GameInfo.GameSaveData();

			// 1) GameInfo 내부의 EncryptedPref<T>
			foreach (var (key, value) in ExtractEncryptedPrefs(info))
			{
				saveData.encryptedPrefs.Add(new EncryptedPrefData
				{
					key = key,
					value = value
				});
			}

			// 2) ChannelGameSaveData 리스트
			saveData.channelGameSaveData = info.channelGameSaveData;

			// 3) 하트·티켓 재화 데이터
			if (HeartManager.Instance != null)
				saveData.heartSaveData = HeartManager.Instance.GetHeartSaveData();

			var settings = new JsonSerializerSettings 
			{ 
				TypeNameHandling = TypeNameHandling.Auto 
			};

			return JsonConvert.SerializeObject(saveData, Formatting.Indented, settings);
		}


		// ---------------------------
		// LOAD
		// ---------------------------
		public static void Deserialize(GameInfo info, string json)
		{
			if (string.IsNullOrEmpty(json))
				return;			

			var settings = new JsonSerializerSettings 
			{ 
				TypeNameHandling = TypeNameHandling.Auto 
			};

			var saveData = JsonConvert.DeserializeObject<GameInfo.GameSaveData>(json, settings);
			if (saveData == null)
				return;

			// ChannelGameSaveData 리스트 복원
			if (saveData.channelGameSaveData != null)
			{
				info.channelGameSaveData = saveData.channelGameSaveData;
			}

			foreach (var game in MainController.Instance.gameListProperty.list)
			{
				var data = info.channelGameSaveData.Find(x => x.Id == (int)game.type);
				if (data != null)
				{
					GameInfo.Instance.ApplyToGameBaseProperty(data, game);
				}
			}

			// EncryptedPref<T> 복원
			RestoreEncryptedPrefs(info, saveData.encryptedPrefs);

			// 하트·티켓 재화 복원 (클라우드 우선)
			if (saveData.heartSaveData != null && HeartManager.Instance != null)
				HeartManager.Instance.ApplyHeartSaveData(saveData.heartSaveData);
		}

		// ---------------------------
		// CLEAR
		// ---------------------------
		public static void Clear(GameInfo info)
		{
			ClearEncryptedPrefs(info);
		}

		// ============================================================
		// 내부 전용: EncryptedPref<T> 복원
		// ============================================================
		private static void RestoreEncryptedPrefs(object target, List<EncryptedPrefData> dataList)
		{
			var fields = target.GetType()
				.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

			foreach (var field in fields)
			{
				var fType = field.FieldType;

				// 1) 직접 EncryptedPref<T>
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(EncryptedPref<>))
				{
					var instance = field.GetValue(target);
					if (instance == null) continue;

					RestoreSingleEncryptedPref(instance, fType, dataList);
				}

				// 2) List<T> 검사 (재귀적으로 EncryptedPref 찾기)
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(List<>))
				{
					var list = field.GetValue(target) as System.Collections.IEnumerable;
					if (list == null) continue;

					foreach (var item in list)
					{
						RestoreEncryptedPrefs(item, dataList);
					}
				}
			}
		}

		private static void RestoreSingleEncryptedPref(object instance, Type type, List<EncryptedPrefData> dataList)
		{
			var keyProp = type.GetProperty("Key");
			var valProp = type.GetProperty("Value");

			string key = (string)keyProp.GetValue(instance);

			foreach (var data in dataList)
			{
#if !UNITY_EDITOR
				if(data.key == "NOADS") continue;
#endif
				if (data.key == key)
				{
					var converted = Convert.ChangeType(data.value, valProp.PropertyType);
					valProp.SetValue(instance, converted);
					break;
				}
			}
		}


		// ============================================================
		// 재사용 가능한 Extract 함수
		// ============================================================
		private static IEnumerable<(string key, object value)> ExtractEncryptedPrefs(object target)
		{
			var result = new List<(string, object)>();

			var fields = target.GetType()
				.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

			foreach (var field in fields)
			{
				var fType = field.FieldType;

				// EncryptedPref<T>
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(EncryptedPref<>))
				{
					var instance = field.GetValue(target);
					if (instance == null) continue;

					var keyProp = fType.GetProperty("Key");
					var valProp = fType.GetProperty("Value");

					string key = (string)keyProp.GetValue(instance);
					object value = valProp.GetValue(instance);

					#if !UNITY_EDITOR
					if(key == "NOADS") continue;
					#endif

					result.Add((key, value));
				}

				// List<T>
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(List<>))
				{
					var list = field.GetValue(target) as System.Collections.IEnumerable;
					if (list == null) continue;

					foreach (var item in list)
					{
						result.AddRange(ExtractEncryptedPrefs(item));
					}
				}
			}

			return result;
		}

		// ============================================================
		// 내부 전용: EncryptedPref<T> 초기화
		// ============================================================
		private static void ClearEncryptedPrefs(object target)
		{
			var fields = target.GetType()
				.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

			foreach (var field in fields)
			{
				var fType = field.FieldType;

				// 1) 직접 EncryptedPref<T>
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(EncryptedPref<>))
				{
					var instance = field.GetValue(target);
					if (instance == null) continue;

					ClearSingleEncryptedPref(instance, fType);
				}

				// 2) List<T> 검사 (재귀적으로 EncryptedPref 찾기)
				if (fType.IsGenericType && fType.GetGenericTypeDefinition() == typeof(List<>))
				{
					var list = field.GetValue(target) as System.Collections.IEnumerable;
					if (list == null) continue;

					foreach (var item in list)
					{
						ClearEncryptedPrefs(item);
					}
				}
			}
		}

		private static void ClearSingleEncryptedPref(object instance, Type type)
		{
			var valProp = type.GetProperty("Value");
			if (valProp == null) return;

			var valueType = valProp.PropertyType;

			var keyProp = type.GetProperty("Key");
			string key = (string)keyProp.GetValue(instance);
			if(key == "NOADS" || key == "Gold") return;

			// 기본값으로 초기화
			object defaultValue = valueType.IsValueType ? Activator.CreateInstance(valueType) : null;
			valProp.SetValue(instance, defaultValue);
		}
	}
}
