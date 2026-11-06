using System;
using System.Collections.Generic;
using SimpleJSON;
using System.Linq;

namespace BF.Data
{
    public class DeckPreset {
		public static readonly List<int> PresetIdsLeague1 = new(){1,2,3};
		public static readonly List<int> PresetIdsLeague2 = new(){11,12,13};
		public static readonly List<int> PresetIdsLeague3 = new(){21,22,23};

		public static Deck deck;
		public static List<Deck> list = new();

		public static Deck Get(int presetId) {
			return list.Find(x=>x.presetId == presetId);
		}

		public static bool SelectPreset(int presetId) {
			deck = Get(presetId);
			if(deck == null)
				return false;
			else
				return true;
		}

		public static void SetData(JSONNode json) {
			list.Clear();
			foreach(var child in json.Childs) {
				var deck = new Deck();
				deck.SetDataSerialized(child);
				list.Add(deck);
			}
			deck = Get(1);
		}

		public static void Clone(int fromID, int toID) {
			if(Get(toID) != null)
				return;

			var fromDeck = Get(fromID);
			if(fromDeck != null) {
				var deckTo = new Deck();
				list.Add(deckTo);
				deckTo.presetId = toID;
				deckTo.used = false;
				deckTo.main = fromDeck.main.ToList();
				deckTo.sub = fromDeck.sub.ToList();
				deckTo.formation = fromDeck.formation;
				deckTo.corner_l = fromDeck.corner_l;
				deckTo.corner_r = fromDeck.corner_r;
				deckTo.freekick_l = fromDeck.freekick_l;
				deckTo.freekick_r = fromDeck.freekick_r;
				deckTo.penalty1 = fromDeck.penalty1;
				deckTo.penalty2 = fromDeck.penalty2;
				deckTo.penalty3 = fromDeck.penalty3;
				deckTo.penalty4 = fromDeck.penalty4;
				deckTo.penalty5 = fromDeck.penalty5;
				deckTo.first_off = fromDeck.first_off;
				deckTo.first_def = fromDeck.first_def;
				deckTo.second_off = fromDeck.second_off;
				deckTo.second_def = fromDeck.second_def;
				deckTo.tactic_win = fromDeck.tactic_win;
				deckTo.tactic_lose = fromDeck.tactic_lose;
				deckTo.tactic_draw = fromDeck.tactic_draw;
				foreach(var v in fromDeck.substitutions)
					deckTo.substitutions.Add(v.DeepCopy());
			}
		}
	}


	public class DeckAttackPattern {
		public const int Count = 16;
		public const int MaxPoint = 25;
		public const int MaxPointPerPattern = 6;

		public int id;
		public int point;
		public int level = 1;

		public override string ToString() {
			return $"{id},{point}";
		}
	}
	[Serializable]
	public class DeckSubstitutions
	{
		public int mainSlot;
		public int subSlot;
		public int substitutionTime;

		public override string ToString()
		{
			return $"{mainSlot},{subSlot},{substitutionTime}";
		}

		public DeckSubstitutions DeepCopy() {
			var newObj = new DeckSubstitutions();
			newObj.mainSlot = mainSlot;
			newObj.subSlot = subSlot;
			newObj.substitutionTime = substitutionTime;
			return newObj;
		}
	}

    public class Deck
    {
		public int presetId = 0;
		public bool used = false;

        public List<int> main = new List<int>();
        public List<int> sub = new List<int>();

		// 사용중인 포메이션 아이디
		public int formation = 1;

		// 전술 데이터
		public int corner_l = 2;
		public int corner_r = 3;
		public int freekick_l = 2;
		public int freekick_r = 3;

		public int penalty1 = 1;
		public int penalty2 = 2;
		public int penalty3 = 3;
		public int penalty4 = 4;
		public int penalty5 = 5;
		
		// 1, 2, 3 : low, n, high
		public int first_off = 2;
		public int first_def = 2;
		public int second_off = 2;
		public int second_def = 2;

		// 1, 2, 3 : def, n, atk
		public int tactic_win = 2;
		public int tactic_lose = 2;
		public int tactic_draw = 2;

		public List<DeckAttackPattern> attackpattern = new();
		public List<DeckSubstitutions> substitutions = new();


        public void SetData(JSONNode json) {
			if(json["main"] != null) {
				main.Clear();
				foreach(var c in json["main"].Childs) {
					main.Add(c.AsInt);
				}
				// dcUtil.Log(main);
			}
			if(json["sub"] != null) {
				sub.Clear();
				foreach(var c in json["sub"].Childs) {
					sub.Add(c.AsInt);
				}
				// dcUtil.Log(sub);
			}

			formation = json["formation"].AsInt;
			corner_l = json["corner_l"].AsInt;
			corner_r = json["corner_r"].AsInt;
			freekick_l = json["freekick_l"].AsInt;
			freekick_r = json["freekick_r"].AsInt;
			penalty1 = json["penalty1"].AsInt;
			penalty2 = json["penalty2"].AsInt;
			penalty3 = json["penalty3"].AsInt;
			penalty4 = json["penalty4"].AsInt;
			penalty5 = json["penalty5"].AsInt;
			first_off = json["first_off"].AsInt;
			first_def = json["first_def"].AsInt;
			second_off = json["second_off"].AsInt;
			second_def = json["second_def"].AsInt;
			tactic_win = json["tactic_win"].AsInt;
			tactic_lose = json["tactic_lose"].AsInt;
			tactic_draw = json["tactic_draw"].AsInt;
			
			// Print();
        }

        public void SetDataSerialized(JSONNode json) {
			int index = 0;
			presetId = json[index++].AsInt;
			used = json[index++].AsInt == 1 ? true : false;
			SetDataDeck(json, ref index);
			SetDataFormation(json, ref index);
			SetDataSetPiece(json, ref index);
			SetDataTactics(json, ref index);
			SetDataSubstitutions(json, ref index);
			SetDataAttackPattern(json, ref index);
			
			// Print();
        }

		public void SetDataDeck(JSONNode json, ref int index) {
			main.Clear();
			sub.Clear();
			for(int i = 0; i < 11; ++i)
				main.Add(json[index++].AsInt);
			for(int i = 0; i < 8; ++i)
				sub.Add(json[index++].AsInt);
			
			// Print();
        }
		public void SetDataFormation(JSONNode json, ref int index) {
			formation = json[index++].AsInt;
			
			// Print();
        }
		public void SetDataSetPiece(JSONNode json, ref int index) {
			corner_l = json[index++].AsInt;
			corner_r = json[index++].AsInt;
			freekick_l = json[index++].AsInt;
			freekick_r = json[index++].AsInt;
			penalty1 = json[index++].AsInt;
			penalty2 = json[index++].AsInt;
			penalty3 = json[index++].AsInt;
			penalty4 = json[index++].AsInt;
			penalty5 = json[index++].AsInt;
			
			// Print();
        }
		public void SetDataTactics(JSONNode json, ref int index) {
			first_off = json[index++].AsInt;
			first_def = json[index++].AsInt;
			second_off = json[index++].AsInt;
			second_def = json[index++].AsInt;
			tactic_win = json[index++].AsInt;
			tactic_lose = json[index++].AsInt;
			tactic_draw = json[index++].AsInt;
			
			// Print();
        }
		public void SetDataSubstitutions(JSONNode json, ref int index) {
			substitutions.Clear();
			if(json[index] != null) {
				var data = json[index++].AsString;
				var list = data.Split(",").ToList();
				if(list.Count > 0) {
					int count = list.Count / 3;
					for(var i = 0; i < count; ++i) {
						var from = list[i*3+0];
						var to = list[i*3+1];
						var time = list[i*3+2];
						var info = new DeckSubstitutions();
						info.mainSlot = int.Parse(from);
						info.subSlot = int.Parse(to);
						info.substitutionTime = int.Parse(time);
						substitutions.Add(info);
					}
				}
			}
			
			// Print();
        }
		public void SetDataAttackPattern(JSONNode json, ref int index) {
			attackpattern.Clear();
			if(json[index] != null) {
				var data = json[index++].AsString;
				var list = data.Split(",").ToList();
				if(list.Count == 32) {
					for(var i = 0; i < 16; ++i) {
						var id = list[i*2+0];
						var point = list[i*2+1];
						var info = new DeckAttackPattern();
						info.id = int.Parse(id);
						info.point = int.Parse(point);
						attackpattern.Add(info);
					}
					AttackPatternList.UpdateAllAttackPatternLevel();
				}
			}
			
			// Print();
        }

		public void Remove(int itemId) {
			for(var i = 0; i < main.Count; ++i) {
				if(main[i] == itemId) {
					main[i] = 0;
				}
			}
			for(var i = 0; i < sub.Count; ++i) {
				if(sub[i] == itemId) {
					sub[i] = 0;
				}
			}
		}

		public void Print() {
			dcUtil.Log(string.Join(",", main));
			dcUtil.Log(string.Join(",", sub));
			dcUtil.Log($"formation={formation}");
			dcUtil.Log($"corner_l={corner_l}");
			dcUtil.Log($"corner_r={corner_r}");
			dcUtil.Log($"freekick_l={freekick_l}");
			dcUtil.Log($"freekick_r={freekick_r}");
			dcUtil.Log($"penalty1={penalty1}");
			dcUtil.Log($"penalty2={penalty2}");
			dcUtil.Log($"penalty3={penalty3}");
			dcUtil.Log($"penalty4={penalty4}");
			dcUtil.Log($"penalty5={penalty5}");
			dcUtil.Log($"first_off={first_off}");
			dcUtil.Log($"first_def={first_def}");
			dcUtil.Log($"second_off={second_off}");
			dcUtil.Log($"second_def={second_def}");
			dcUtil.Log($"substitution={String.Join(",", substitutions)}");
			dcUtil.Log($"attackpattern={String.Join(",", attackpattern)}");
		}

    }
}
