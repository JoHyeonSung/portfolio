using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using SimpleJSON;
using UnityEditor.Rendering;
using System;

namespace BF.Data {
	[System.Serializable]
    public class Player : Item
    {
        public PlayerStatData stat = new ();
        public BB.PlayerRecord record = new BB.PlayerRecord();
        // public BB.PlayerInstantRecord instantRecord = new BB.PlayerInstantRecord();

        public int level = 1;
        public int exp = 0;
        public int totalPiece = 0;
        public int NextExp => Card;	// 다음 레벨업에 필요한 경험치

		public bool IsMaxLv => PlayerLevelData.GetMaxLevel(stat.GRADE) <= level;

		public PlayerLevelData levelTable = null;
		public PlayerLevelData nextLevelTable = null;

		public int LevelUpCost => nextLevelTable != null ? nextLevelTable.Cost(stat.GRADE) : 0;
		public int Card => nextLevelTable != null ? nextLevelTable.Card(stat.GRADE) : 0;
		public int Income => levelTable != null ? levelTable.Income(stat.GRADE) : 0;

		// 우승반지 리스트(리그6, 리그5, ... 순서대로 들어간다)
		public int[] vrings = {0, 0, 0, 0, 0, 0};

        public int seasonBegin = 0;
		public int SeasonAvailable => stat.SEASON - (Account.season - seasonBegin);

		public PlayerCondition condition = PlayerCondition.Normal;
		public float ConditionRate() {
			switch(condition) {
				default: return 1f;
				case PlayerCondition.Fatigue: return 0.9f;
				case PlayerCondition.Injury: return 0.8f;
				// case PlayerCondition.Tutorial_Weak: return 0.95f;
				// case PlayerCondition.Tutorial_Strong: return 1f;
			}
		} 
			
		
		public int statIncrement_1 = 0;
        public int statIncrement_2 = 0;
        public int statIncrement_3 = 0;
        public int statIncrement_4 = 0;
        public int statIncrement_5 = 0;
        public int statIncrement_6 = 0;
        public int statIncrement_7 = 0;
        public int statIncrement_8 = 0;
        public int statIncrement_9 = 0;
        public int statIncrement_10 = 0;

		public int training_1 = 0;
        public int training_2 = 0;
        public int training_3 = 0;
        public int training_4 = 0;
        public int training_5 = 0;
        public int training_6 = 0;
        public int training_7 = 0;
        public int training_8 = 0;
        public int training_9 = 0;
        public int training_10 = 0;

		// 장비 아이디가 설정됨
		public int[] equipmentSlot = {0, 0, 0, 0};
        private Dictionary<int, int> equipStatDict = new(4);

        public int redCard = 0;
		public int yellowCard = 0;

		public StadiumBonus stadiumBonus = null;

		public int GetBaseStat(int index)
		{
            switch (index)
            {
                case 1: return stat.STAT_1;
                case 2: return stat.STAT_2;
                case 3: return stat.STAT_3;
                case 4: return stat.STAT_4;
                case 5: return stat.STAT_5;
                case 6: return stat.STAT_6;
                case 7: return stat.STAT_7;
                case 8: return stat.STAT_8;
                case 9: return stat.STAT_9;
                case 10: return stat.STAT_10;
                case 11: return stat.STAT_11;
            }
            return 0;
        }

		public int GetIncrementStat(int index)
		{
            switch (index)
            {
                case 1: return statIncrement_1;
                case 2: return statIncrement_2;
                case 3: return statIncrement_3;
                case 4: return statIncrement_4;
                case 5: return statIncrement_5;
                case 6: return statIncrement_6;
                case 7: return statIncrement_7;
                case 8: return statIncrement_8;
                case 9: return statIncrement_9;
                case 10: return statIncrement_10;
            }
            return 0;
        }

		public int GetOVRALL() {
			return GetOVRALL(stat.POSITION);
		}

		public int GetOVRALL(FormationType type, int positionIndex)
		{
			return GetOVRALL(FormationClass.GetPositionLists(type)[positionIndex]);
		}

		public int GetOVRALLWeight(int position)
		{
            FormationType formationType = (FormationType)BF.Data.DeckPreset.deck.formation;
            int positionIndex = FormationClass.GetPositionLists(formationType)[position];
            return GetOVRALL(positionIndex);
        }

        public int GetOVRALLWeight()
		{
			int index = BF.Data.DeckPreset.deck.main.IndexOf(stat.ID);

			if(index < 0)
			{
                return GetOVRALL();
            }

			FormationType formationType = (FormationType)BF.Data.DeckPreset.deck.formation;
            int positionIndex = FormationClass.GetPositionLists(formationType)[index];
			return GetOVRALL(positionIndex);
        }

        public int GetOVRALL(int positionIndex)
		{
			PositionOVRData ovrData = PositionOVRData.Get(positionIndex);

			bool isMinus = stat.POSITION != positionIndex;


            int loopCount = (PlayerPositionsInServer)positionIndex == PlayerPositionsInServer.GK
				? 10 : 9;
			int sumStat = 0;
			int mainSumStat = 0;

			for(int i = 1; i <= loopCount; i++)
			{
                sumStat += Stat(i);
            }

			for(int i = 0; i < ovrData.mainStatList.Count; i++)
			{
				mainSumStat += Stat(ovrData.mainStatList[i]);
			}

            mainSumStat = Mathf.RoundToInt(mainSumStat / ovrData.mainStatList.Count);
            sumStat = Mathf.RoundToInt((sumStat / loopCount) / 10);

			int result = isMinus ? (mainSumStat + sumStat) - ovrData.NO_POSITION
				: (mainSumStat + sumStat);

            return result;
		}

		public int GetEquipStat(int statIndex)
		{
            //Dictionary<int, int> equipStatDict = new(4);
            equipStatDict.Clear();

            foreach (var equipId in equipmentSlot)
			{
				if (equipId == 0) continue;

				EquipmentData data = EquipmentData.Get(equipId);
				if (data == null) continue;

				if (!equipStatDict.TryAdd(data.STAT_OPTION, data.BUFF_PARAM))
					equipStatDict[data.STAT_OPTION] += data.BUFF_PARAM;
			}

			return equipStatDict.TryGetValue(statIndex, out int value) ? value : 0;
		}

        public int GetOVRDown(int currentOVR)
            => currentOVR - GetOVRALL();

        public bool CheckOVRMinus(int currentOVR)
        {
            //float percent = ((currentOVR - baseOVR) / (float)baseOVR) * 100f;
            return GetOVRDown(currentOVR) <= -10;
        }

		public string GetSkillLocalizeNameByGrade()
		{
			int rankupIndex = levelTable.RankUpIndex(stat.GRADE);
			return stat.PlayerSkillLocalizeNameByGrade(rankupIndex);
		}

        public PositionOVRData GetPositionOVRData()
			=> PositionOVRData.Get(stat.POSITION);

		public int Stat(int index) {
			switch(index) {
				case 1: return stat.STAT_1 + statIncrement_1 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 2: return stat.STAT_2 + statIncrement_2 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 3: return stat.STAT_3 + statIncrement_3 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 4: return stat.STAT_4 + statIncrement_4 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 5: return stat.STAT_5 + statIncrement_5 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 6: return stat.STAT_6 + statIncrement_6 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 7: return stat.STAT_7 + statIncrement_7 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 8: return stat.STAT_8 + statIncrement_8 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 9: return stat.STAT_9 + statIncrement_9 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 10: return stat.STAT_10 + statIncrement_10 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
				case 11: return stat.STAT_11 + Built.GetStaminaBonus() + (stadiumBonus?.GetStaminaBonus(stat.POSITION_DEFAULT) ?? 0);
			}
			return 0;
		}

		public int GetStatBuff(int index)
		{
			//dcUtil.Log($"인덱스 : {index}\n" +
			//$"이름 : {stat.PlayerLocalizeName}\n" +
			//$"증가스텟 : {GetIncrementStat(index)}\n" +
			//$"장비스텟 : {GetEquipStat(index)}\n" +
			//$"경기장 스텟 : {(stadiumBonus?.GetMainStatBonus(this, index) ?? 0)}\n" +
			//$"스테미너 : {(index != 11 ? 0 : Account.GetStaminaBonus() + Built.GetStaminaBonus() + (stadiumBonus?.GetStaminaBonus(stat.POSITION_DEFAULT) ?? 0))}");

            switch (index)
            {
                case 1: return statIncrement_1 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 2: return statIncrement_2 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 3: return statIncrement_3 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 4: return statIncrement_4 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 5: return statIncrement_5 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 6: return statIncrement_6 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 7: return statIncrement_7 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 8: return statIncrement_8 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 9: return statIncrement_9 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 10: return statIncrement_10 + GetEquipStat(index) + (stadiumBonus?.GetMainStatBonus(this, index) ?? 0);
                case 11: return Built.GetStaminaBonus() + (stadiumBonus?.GetStaminaBonus(stat.POSITION_DEFAULT) ?? 0);
            }
            return 0;
        }


        public int GetStatMax(int index) {
			switch(index) {
				case 1: return stat.STAT_1_MAX + GetEquipStat(index);
				case 2: return stat.STAT_2_MAX + GetEquipStat(index);
				case 3: return stat.STAT_3_MAX + GetEquipStat(index);
				case 4: return stat.STAT_4_MAX + GetEquipStat(index);
				case 5: return stat.STAT_5_MAX + GetEquipStat(index);
				case 6: return stat.STAT_6_MAX + GetEquipStat(index);
				case 7: return stat.STAT_7_MAX + GetEquipStat(index);
				case 8: return stat.STAT_8_MAX + GetEquipStat(index);
				case 9: return stat.STAT_9_MAX + GetEquipStat(index);
				case 10: return stat.STAT_10_MAX + GetEquipStat(index);
			}
			return 0;
		}
		public bool IsStatMax(int index) {
			switch(index) {
				case 1: return Stat(index) >= stat.STAT_1_MAX;
				case 2: return Stat(index) >= stat.STAT_2_MAX;
				case 3: return Stat(index) >= stat.STAT_3_MAX;
				case 4: return Stat(index) >= stat.STAT_4_MAX;
				case 5: return Stat(index) >= stat.STAT_5_MAX;
				case 6: return Stat(index) >= stat.STAT_6_MAX;
				case 7: return Stat(index) >= stat.STAT_7_MAX;
				case 8: return Stat(index) >= stat.STAT_8_MAX;
				case 9: return Stat(index) >= stat.STAT_9_MAX;
				case 10: return Stat(index) >= stat.STAT_10_MAX;
			}
			return true;
		}

		/** 모든 스텟이 최대치인지 확인한다 */
		public bool IsStatAllMax()
		{
            return 
				IsStatMax(1) &&
				IsStatMax(2) &&
				IsStatMax(3) &&
				IsStatMax(4) &&
				IsStatMax(5) &&
				IsStatMax(6) &&
				IsStatMax(7) &&
				IsStatMax(8) &&
				IsStatMax(9) &&
				IsStatMax(10);
        }

        public int Training(int index) {
			switch(index) {
				case 1: return training_1;
				case 2: return training_2;
				case 3: return training_3;
				case 4: return training_4;
				case 5: return training_5;
				case 6: return training_6;
				case 7: return training_7;
				case 8: return training_8;
				case 9: return training_9;
				case 10: return training_10;
			}
			return 0;
		}
		public void IncreaseTraining(int index) {
			switch(index) {
				case 1: training_1++; statIncrement_1++; break;
				case 2: training_2++; statIncrement_2++; break;
				case 3: training_3++; statIncrement_3++; break;
				case 4: training_4++; statIncrement_4++; break;
				case 5: training_5++; statIncrement_5++; break;
				case 6: training_6++; statIncrement_6++; break;
				case 7: training_7++; statIncrement_7++; break;
				case 8: training_8++; statIncrement_8++; break;
				case 9: training_9++; statIncrement_9++; break;
				case 10: training_10++; statIncrement_10++; break;
			}
		}


        public bool IsMainTeam() => GetMainTeamIndex() >= 0;
        public bool IsSubTeam() => GetSubTeamIndex() >= 0;

        public int GetMainTeamIndex() {
            for(int i = 0; i < 11; ++i) {
                // if(PlayerPrefs.GetInt($"MainPlayer{i+1}", 0) == itemId)
                if(BF.Data.DeckPreset.deck.main[i] == itemId)
                    return i;
            }
            return -1;
        }
        public int GetSubTeamIndex() {
            for(int i = 0; i < 8; ++i) {
                // if(PlayerPrefs.GetInt($"SubPlayer{i+1}", 0) == itemId)
				if(BF.Data.DeckPreset.deck.sub[i] == itemId)
                    return i;
            }
            return -1;
        }

		public override int DeckId {
			get {
				if(GetMainTeamIndex() > -1)
					return 1;
				if(GetSubTeamIndex() > -1)
					return 2;
				return 0;
			}
		}

		public int GetLevelMaxUpCost()
		{
			int sum = 0;
			int exp = this.exp;
			int currentLevel = level;

			if (IsMaxLv)
				return 0;

			while (currentLevel < BF.Data.PlayerList.maxLevel)
			{
                PlayerLevelData levelData = GetLevelData(currentLevel + 1);
                int nextExp = levelData.Card(stat.GRADE);
                int levelUpCost = levelData.Cost(stat.GRADE);

				if(exp >= nextExp)
				{	
					currentLevel++;
                    exp -= nextExp;
                    sum += levelUpCost;
                }
				else
				{
					return sum;
				}
            }

			return sum;
		}

		public PlayerLevelData GetLevelData(int level)
		{
			return PlayerLevelData.Get(level);
		}

		// 해당 선수의 최대로 모을수 있는 조각수.
		public int GetMaxPiece() {
			return PlayerList.GetMaxPiece(stat.GRADE);
		}

		// 해당 선수의 획득한 조각수가 최대에 도달했는지 여부.
		public bool IsReachMaxPiece() => totalPiece >= GetMaxPiece();

        public virtual void SetData(int id) {
            itemId = id;
            orderId = id;

            stat.Load(itemId);
            record.player = this;

			levelTable = PlayerLevelData.Get(level);
			nextLevelTable = PlayerLevelData.Get(level+1);
        }

		public virtual void SetData(JSONNode json) {
			int seq = 0;
			try {
				// [64,8,90,43,19,0,5,4,1,2,0,0,1,1,0,0,0,0,0,0,0,0,0,0,0,1,0,0,0,0,0,0,1,1,0,0]
				this.itemId = (int)json[seq++].AsInt;
				this.level = (int)json[seq++].AsInt;
				this.totalPiece = (int)json[seq++].AsInt;
				this.exp = (int)json[seq++].AsInt;
				this.seasonBegin = (int)json[seq++].AsInt;
				this.statIncrement_1 = (int)json[seq++].AsInt;
				this.statIncrement_2 = (int)json[seq++].AsInt;
				this.statIncrement_3 = (int)json[seq++].AsInt;
				this.statIncrement_4 = (int)json[seq++].AsInt;
				this.statIncrement_5 = (int)json[seq++].AsInt;
				this.statIncrement_6 = (int)json[seq++].AsInt;
				this.statIncrement_7 = (int)json[seq++].AsInt;
				this.statIncrement_8 = (int)json[seq++].AsInt;
				this.statIncrement_9 = (int)json[seq++].AsInt;
				this.statIncrement_10 = (int)json[seq++].AsInt;

				this.training_1 = (int)json[seq++].AsInt;
				this.training_2 = (int)json[seq++].AsInt;
				this.training_3 = (int)json[seq++].AsInt;
				this.training_4 = (int)json[seq++].AsInt;
				this.training_5 = (int)json[seq++].AsInt;
				this.training_6 = (int)json[seq++].AsInt;
				this.training_7 = (int)json[seq++].AsInt;
				this.training_8 = (int)json[seq++].AsInt;
				this.training_9 = (int)json[seq++].AsInt;
				this.training_10 = (int)json[seq++].AsInt;

				this.condition = (PlayerCondition)json[seq++].AsInt;

				for(var i = 0; i < 6; ++i)
					this.vrings[i] = (int)json[seq++].AsInt;

				for(var i = 0; i < 4; ++i)
					this.equipmentSlot[i] = (int)json[seq++].AsInt;

				this.yellowCard = (int)json[seq++].AsInt;
				this.redCard = (int)json[seq++].AsInt;

				this.owned = true;

				SetData(itemId);

				// PrintInfo();

			} catch(System.Exception e) {
				dcUtil.Log(e);
			}
		}

		public virtual void SetDataOpponentInfo(JSONNode json) {
			int seq = 0;
			try {
				// [id,lv,stat1...stat10,eq1,eq2]
				// [5,2,0,0,2,6,0,1,0,0,1,0,0,0]
				this.itemId = (int)json[seq++].AsInt;
				this.level = (int)json[seq++].AsInt;
				this.statIncrement_1 = (int)json[seq++].AsInt;
				this.statIncrement_2 = (int)json[seq++].AsInt;
				this.statIncrement_3 = (int)json[seq++].AsInt;
				this.statIncrement_4 = (int)json[seq++].AsInt;
				this.statIncrement_5 = (int)json[seq++].AsInt;
				this.statIncrement_6 = (int)json[seq++].AsInt;
				this.statIncrement_7 = (int)json[seq++].AsInt;
				this.statIncrement_8 = (int)json[seq++].AsInt;
				this.statIncrement_9 = (int)json[seq++].AsInt;
				this.statIncrement_10 = (int)json[seq++].AsInt;

				for(var i = 0; i < 2; ++i)
					this.equipmentSlot[i] = (int)json[seq++].AsInt;
				this.owned = true;

				SetData(itemId);
			} catch(System.Exception e) {
				dcUtil.Log(e);
			}
		}

		public void InitStats(List<int> stats) {
			if(stats.Count == 0) {
				this.statIncrement_1 = 0;
				this.statIncrement_2 = 0;
				this.statIncrement_3 = 0;
				this.statIncrement_4 = 0;
				this.statIncrement_5 = 0;
				this.statIncrement_6 = 0;
				this.statIncrement_7 = 0;
				this.statIncrement_8 = 0;
				this.statIncrement_9 = 0;
				this.statIncrement_10 = 0;
				return;
			}
			this.statIncrement_1 = stats[0];
			this.statIncrement_2 = stats[1];
			this.statIncrement_3 = stats[2];
			this.statIncrement_4 = stats[3];
			this.statIncrement_5 = stats[4];
			this.statIncrement_6 = stats[5];
			this.statIncrement_7 = stats[6];
			this.statIncrement_8 = stats[7];
			this.statIncrement_9 = stats[8];
			this.statIncrement_10 = stats[9];
		}
		public void InitStats(int stat) {
			this.statIncrement_1 = stat;
			this.statIncrement_2 = stat;
			this.statIncrement_3 = stat;
			this.statIncrement_4 = stat;
			this.statIncrement_5 = stat;
			this.statIncrement_6 = stat;
			this.statIncrement_7 = stat;
			this.statIncrement_8 = stat;
			this.statIncrement_9 = stat;
			this.statIncrement_10 = stat;
		}

		public void InitEquips(List<int> equips) {
			for(var i = 0; i < equipmentSlot.Length; ++i) {
				if(equips.Count > i) {
					equipmentSlot[i] = equips[i];
				} else {
					equipmentSlot[i] = 0;
				}
			}
		}

		public void UpdateLevelUp(int exp, int level, List<int> stats, List<int> statIndex) {
			this.exp = exp;
			this.level = level;

			// SetData()

			for(var i = 0; i < statIndex.Count; ++i) {
				var index = statIndex[i];
				var stat = stats[i];
				switch(index) {
					case 1: this.statIncrement_1 = stat; break;
					case 2: this.statIncrement_2 = stat; break;
					case 3: this.statIncrement_3 = stat; break;
					case 4: this.statIncrement_4 = stat; break;
					case 5: this.statIncrement_5 = stat; break;
					case 6: this.statIncrement_6 = stat; break;
					case 7: this.statIncrement_7 = stat; break;
					case 8: this.statIncrement_8 = stat; break;
					case 9: this.statIncrement_9 = stat; break;
					case 10: this.statIncrement_10 = stat; break;
				}
			}
			
			levelTable = PlayerLevelData.Get(level);
			nextLevelTable = PlayerLevelData.Get(level+1);

			// PrintInfo();
		}
		public virtual void PrintInfo() {
            dcUtil.Log(
					$@"
					itemId = {this.itemId}
					level = {this.level}
					totalPiece = {this.totalPiece}
					exp = {this.exp}
					NextExp = {this.NextExp}
					LevelUpCost = {this.LevelUpCost}
					statIncrement_1 = {this.statIncrement_1}
					statIncrement_2 = {this.statIncrement_2}
					statIncrement_3 = {this.statIncrement_3}
					statIncrement_4 = {this.statIncrement_4}
					statIncrement_5 = {this.statIncrement_5}
					statIncrement_6 = {this.statIncrement_6}
					statIncrement_7 = {this.statIncrement_7}
					statIncrement_8 = {this.statIncrement_8}
					statIncrement_9 = {this.statIncrement_9}
					statIncrement_10 = {this.statIncrement_10}
					slot1 = {this.equipmentSlot[0]}
					slot2 = {this.equipmentSlot[1]}
					slot3 = {this.equipmentSlot[2]}
					slot4 = {this.equipmentSlot[3]}
					yellow = {this.yellowCard}
					red = {this.redCard}
					training_1 = {this.training_1}
					training_2 = {this.training_2}
					training_3 = {this.training_3}
					training_4 = {this.training_4}
					training_5 = {this.training_5}
					training_6 = {this.training_6}
					training_7 = {this.training_7}
					training_8 = {this.training_8}
					training_9 = {this.training_9}
					training_10 = {this.training_10}
					"
				);
			// dcUtil.Log(
			// 		$@"
			// 		itemId = {this.itemId}
			// 		level = {this.level}
			// 		max_level = {this.max_level}
			// 		name = {this.name}
			// 		owned = {this.owned}
			// 		"
			// 	);
		}

		public void RemoveDatas() {
			PlayerPrefs.DeleteKey($"Player{stat.ID}_PTS");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_FGA");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_FGM");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_TPA");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_TPM");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_REB");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_AST");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_FTA");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_FTM");

			for(var i = this.seasonBegin; i <= BF.Data.Account.season; ++i) {
				PlayerPrefs.DeleteKey($"Player{stat.ID}_PTS_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_FGA_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_FGM_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_TPA_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_TPM_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_REB_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_AST_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_FTA_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_FTM_S{i}");
				PlayerPrefs.DeleteKey($"Player{stat.ID}_Game_S{i}");
			}
			
			PlayerPrefs.DeleteKey($"Player{stat.ID}_Season");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_Game");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_Regular");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_PlayOff");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_Pickup");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_BestScorePlayer");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_Best3P");
			PlayerPrefs.DeleteKey($"Player{stat.ID}_BestDef");
		}

    }

	public class PlayerList
    {
        public static List<Player> list = new ();
        public static List<Player> retireList = new ();
        public static List<(int, int)> retired = new ();
        private static readonly List<int> maxPiece = new ();
        public static List<int> newInjuryList = new ();

        public static int retireReward = 0;
        public static double retireRankP = 0;
        public static double retireRankP_Dollar = 0;
		public static int maxPlayer = 16;
		public static int maxLevel = 1;

		public static bool needCheckCondition = false;

		public static bool IsMax() {
			return list.Count >= maxPlayer;
		}

		public static Player Get(int itemId) {
			foreach(var info in list) {
				if(info.itemId == itemId)
					return info;
			}

			return null;
		}

		public static void Remove(Player p) {
			p.RemoveDatas();
			list.Remove(p);
		}
        public static Player GetMainTeamAt(int index) {
            return list.Find(x => x.GetMainTeamIndex() == index);
        }
        public static List<Player> GetMainTeam() {
            List<Player> temp = null;
            temp = list.FindAll(x => x.IsMainTeam());
            temp.Sort((a,b) => a.GetMainTeamIndex() - b.GetMainTeamIndex());
            return temp;
        }
        public static List<Player> GetSubTeam() {
            List<Player> temp = null;
            temp = list.FindAll(x => x.IsSubTeam());
            temp.Sort((a,b) => a.GetSubTeamIndex() - b.GetSubTeamIndex());
            return temp;
        }
		public static Player GetByOrder(int itemOrder) {
			foreach(var info in list) {
				if(info.orderId == itemOrder)
					return info;
			}

			return null;
		}
		public static Player GetLastByOrder() {
			return list.OrderByDescending(x=>x.orderId).First();
		}
		public static Player GetFirstByOrder() {
			return list.OrderBy(x=>x.orderId).First();
		}

		public static int GetMaxPiece(int grade) {
			if(maxPiece.Count < grade)
				return 0;
			return maxPiece[grade-1];
		}

		// public static Player GetCurrent() {
		// 	return BF.Data.DeckPreset.deck.GetWeapon(1);
		// 	// foreach(var info in list) {
		// 	// 	if(info.equiped == true)
		// 	// 		return info;
		// 	// }
		// 	// return null;
		// }

		public static void IncreaseExp(int itemId, int exp) {
			var p = Get(itemId);
			if(p != null) {
				p.exp += exp;
				p.totalPiece += exp;
				p.newItem = true;
				Data.Achievement.IncreasePlayerSummon(p);
			} else {
				AddNewPlayer(itemId);
				if(exp > 0)
					IncreaseExp(itemId, exp);
			}
		}

		public static void AddNewPlayer(int itemId) {
			if(list.Find(x=>x.itemId == itemId) != null)
				return;

			var info = new BF.Data.Player();
			info.SetData(itemId);
			info.seasonBegin = BF.Data.Account.season;
			info.stadiumBonus = StadiumList.stadiumBonus;
			info.newItem = true;
			BF.Data.PlayerList.list.Add(info);	
			// dcUtil.Log(itemId);
			// Data.Achievement.IncreasePlayerSummon(info);
		}

		public static void MakeUpgradeStone(int itemId, int count) {
			var item = Get(itemId);
			if(item != null) {
				item.exp -= count;
				item.totalPiece -= count;
				Account.upgradeStone += (ulong)count;
			}
		}

		public static void SetData(JSONNode json) {
            BF.Data.PlayerList.list.Clear();
            BF.Data.PlayerList.retireList.Clear();

			foreach(var el in json.Childs) {
				var info = new BF.Data.Player();
				info.SetData(el);
				info.stadiumBonus = StadiumList.stadiumBonus;
				BF.Data.PlayerList.list.Add(info);

				var remainSeason = info.stat.SEASON - (BF.Data.Account.season - info.seasonBegin); 
				if(remainSeason <= 0)
					retireList.Add(info);

				// dcUtil.Log($"{info.itemId} - remainSeason - {remainSeason}");
			}
			retireList.Sort((a,b)=>b.stat.GRADE-a.stat.GRADE);

			// PrintInfo();
        }


		public static void ClearNewInjuryList()
		{
			newInjuryList.Clear();
		}
		public static List<int> SetDataConditions(JSONNode json)
		{
			int fCount = 0;
			int iCount = 0;
			newInjuryList.Clear();
			if (json["con"] != null)
			{
				if (json["con"]["n"] != null)
				{
					foreach (var token in json["con"]["n"].Childs)
					{
						var id = token.AsInt;
						var item = BF.Data.PlayerList.Get(id);
						if (item != null)
						{
							item.condition = BF.Data.PlayerCondition.Normal;
						}
					}
				}
				if (json["con"]["f"] != null)
				{
					foreach (var token in json["con"]["f"].Childs)
					{
						var id = token.AsInt;
						var item = BF.Data.PlayerList.Get(id);
						if (item != null)
						{
							item.condition = BF.Data.PlayerCondition.Fatigue;
							needCheckCondition = true;
							fCount++;
							newInjuryList.Add(item.itemId);
						}
					}
				}
				if (json["con"]["i"] != null)
				{
					foreach (var token in json["con"]["i"].Childs)
					{
						var id = token.AsInt;
						var item = BF.Data.PlayerList.Get(id);
						if (item != null)
						{
							item.condition = BF.Data.PlayerCondition.Injury;
							needCheckCondition = true;
							iCount++;
							newInjuryList.Add(item.itemId);
						}
					}
				}
			}
			return new List<int> { fCount, iCount };
		}

		public static void SetDataMaxPiece(JSONNode json) {
			maxPiece.Clear();
			for(var i = 0; i < json.Childs.Count(); ++i) {
				var max = json[i].AsInt;
				maxPiece.Add(max);
			}
			// dcUtil.Log($"maxPiece = {string.Join(",", maxPiece)}");
			// foreach(var info in list) {
			// 	dcUtil.Log($"{info.itemId}, maxPiece = {info.GetMaxPiece()}, totalPiece = {info.totalPiece}, IsReachMaxPiece = {info.IsReachMaxPiece()}");
			// }
		}

		public static void PrintInfo() {
			foreach(var item in BF.Data.PlayerList.list) {
				item.PrintInfo();
			}
		}

		public static void SetDataRetire(JSONNode json) {
            BF.Data.PlayerList.retireList.Clear();

			var list = json["list"];
			foreach(var l in list.Childs) {
				var p = Get(l.AsInt);
				if(p != null) {
					retireList.Add(p);
					BF.Data.PlayerList.list.Remove(p);
				}
			}

			var reward = json["reward"];
			if(reward != null) {
				// BF.Data.Reward.SetData(reward);
				retireReward = 0;
			}
        }

		public static int GetNewItemCount() {
			int count = 0;
			foreach(var info in list) {
				if(info.newItem == true)
					count++;
			}
			return count;
		}
		public static void ClearNewItemCount() {
			foreach(var info in list) {
				info.newItem = false;
			}
		}

		public static void ClearUpdatedItem() {
			foreach(var info in list) {
				info.bUpdated = false;
			}
		}
    }
}
