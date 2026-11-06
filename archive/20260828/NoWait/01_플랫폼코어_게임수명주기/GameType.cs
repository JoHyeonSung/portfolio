using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shorts {
    public enum ShortsModeType 
    {
        Timeline,
        Channel,
    }
    public enum ShortsPageType 
    {
        NA = 0,
        Timeline = 1,
        Channel,
        MyGame,
        Shop,
        Setting,
    }
    public enum GamePlayType 
    {
        Stage,
        EndlessScore,
        Endless,
        StageStar,
    }
	public enum GameState {
		Ready,
		Playing,
		GameOver,
	}
    public enum GameResultType 
    {
        Win = 1,
        Lose,
    }
    public enum CommonUIType 
    {
        NA = 0,
        Dark3D = 1,
        Dark2D,
        Light2D,
        Light3D,
        Flat,

    }
    public enum GameGenreType1
    {
        NA = 0,
        Puzzle,
        Racing,
        Sports,
        Interaction,
        Action,
        Run,
        Quiz,
        
    }
    public enum GameGenreType2
    {
        NA = 0,
        Action,
        Story,
        Card,
        
    }
    public enum GameGenreType3
    {
        NA = 0,
        HybridPuzzle,
        HyperCasual,
        MiniGame,
        Quiz
        
    }

    public enum GameGenderType
    {
        NA = 0,
        Male,
        Female,
        
    }
    public enum NoAdsPositionType
    {
        Down = 0,
        Right,
        Off,
        
    }
    public enum HowToPositionType
    {
        Off = 0,
        Default = 1,
        LeftTop_Right,
        LeftTop_Down,
        RightTop_Down,

    }

    public enum EGamePanelType
    {
        Default,
        OnlyCoin,
    }

    public enum GameType
    {
        NA,
        [InspectorName("1 - 헥사매치")]
        HexaSort,
        [InspectorName("2 - 피자라이더")]
        Rider,
        [InspectorName("3 - 홈런킹덤")]
        BaseballHomeRunKing,
        [InspectorName("4 - 머지스윗멜론")]
        WatermelonGame,
        [InspectorName("5 - 터미널잼")]
        CarJamBus,
        [InspectorName("6 - 스크류퍼즐")]
        ScrewNut,
        [InspectorName("7 - 아쳐리매치")]
        Archery,
        [InspectorName("8 - 볼링킹즈")]
        Bowling,
        [InspectorName("9 - 얼굴맞추기")]
        FaceMaker,
        [InspectorName("10 - 농구 전쟁")]
        BasketballFreeThrow,
        [InspectorName("11 - 플리피 햄버거")]
        FlippyHamburger,
        [InspectorName("12 - 데이트 블라스트")]
        ToonBlastDate,
        [InspectorName("13 - 마이 피자타운")]
        PizzaGame,
        [InspectorName("14 - 스틱맨 고고")]
        StickmanRun,
        [InspectorName("15 - 스노우맨 고")]
        CrossyRoad,
        [InspectorName("16 - 멜론 킥")]
        WatermelonKick,
        [InspectorName("17 - 골프킹덤")]
        GolfPutting,
        [InspectorName("18 - 볼록매치-클래식")]
        BlockBlastClassic,
        [InspectorName("19 - 블록매치-쿡")]
        BlockBlastCookingStage,
        [InspectorName("20 - 블록매치-탈출")]
        ColorBlockJam,
        [InspectorName("21 - 드랍 잇 2048")]
        DropTheNumber,
        [InspectorName("22 - 로테이트 돔")]
        ScrewDome,
        [InspectorName("23 - 블록매치-찾아라")]
        MatchFactory,
        [InspectorName("24 - 솔리테어")]
        Solitaire,
        [InspectorName("25 - 쥬스소트")]
        WaterSort,
        [InspectorName("26 - 컬러 애로우")]
        ColorArrow,
        [InspectorName("27 - 컬러 케이크")]
        ColorCake,
        [InspectorName("28 - 트릭샷 킹")]
        TrickShotGame,
        [InspectorName("29 - 드랍 더 볼")]
        VoodooHelixJump,
        [InspectorName("30 - 슛 넘버스")]
        BallBlastCannonBlitzMania,
        [InspectorName("31 - 스나이퍼 아쳐리")]
        SniperGameVoodooArchery,
        [InspectorName("32 - 사과가 10개")]
        AppleGame,
        [InspectorName("33 - 러브앤워")]
        StoryChoiceFemale,
        [InspectorName("34 - 존퀵")]
        StoryChoiceMale,
        [InspectorName("35 - YES!")]
        BongBongInteraction20,
        [InspectorName("36 - 난 누구일까?")]
        PersonalityTest20,
        [InspectorName("37 - OMG 데이트!")]
        TimingGame12,
        [InspectorName("38 - 운명")]
        FortuneCookieMbti20,
        [InspectorName("39 - 리틀아티스트")]
        ChildDrawingGuess20,
        [InspectorName("40 - 라인업")]
        ImageQuiz20,
        [InspectorName("41 - 보여?")]
        IllusionQuiz20,
        [InspectorName("42 - 드로우 밸런스")]
        DrawBalance,
        [InspectorName("43 - 스택 레이드")]
        StackRaid,
        [InspectorName("44 - 드로우 애로우")]
        DrawArrow,
        [InspectorName("45 - 드롭 스네이크")]
        DropSnake,
        [InspectorName("46 - 고양이 2048")]
        Cat2048,
        [InspectorName("47 - 블록 어웨이")]
        BlockAway,
        [InspectorName("48 - 타일클럽")]
        TileClub,
        [InspectorName("49 - 굿소팅")]
        GoodsSorting,
        [InspectorName("50 - 샌드 블래스트")]
        SandBlast,
        [InspectorName("51 - 직솔리테어")]
        JigSolitaire,
        [InspectorName("52 - 드롭 키티")]
        DropKitty,
        [InspectorName("53 - 애로우 고고")]
        ArrowFlow,

        Prototype2D_1 = 1001,
        Prototype2D_2,
        Prototype3D_Dunk,
        Prototype3D_Shoot,

        Promotion_Page = 10001,
        Promotion_Interstitial,
        Promotion_NoAds,
        Promotion_PremiumPack,
        Promotion_RewardAds,
        Promotion_Attendance,
        Promotion_AddNewGame,
        Promotion_Shop,
        Promotion_End,
    }

    public static class GameTypeExtensions
    {
        /*GAME_NAME_001	헥사매치	30
GAME_NAME_002	피자라이더	-
GAME_NAME_003	홈런킹덤	-
GAME_NAME_004	머지스윗멜론	45
GAME_NAME_005	터미널잼	40
GAME_NAME_006	스크류퍼즐	-
GAME_NAME_007	아쳐리매치	30
GAME_NAME_008	볼링킹즈	-
GAME_NAME_009	얼굴맞추기	25
GAME_NAME_010	농구 전쟁	25
GAME_NAME_011	플리피 햄버거	25
GAME_NAME_012	데이트 블라스트	25
GAME_NAME_013	마이 피자타운	25
GAME_NAME_014	스틱맨 고고	30
GAME_NAME_015	스노우맨 고	30
GAME_NAME_016	멜론 킥	-
GAME_NAME_017	골프킹덤	25
GAME_NAME_018	볼록매치-클래식	45
GAME_NAME_019	블록매치-쿡	30
GAME_NAME_020	블록매치-탈출	30
GAME_NAME_021	드랍 잇 2048	50
GAME_NAME_022	로테이트 돔	30
GAME_NAME_023	블록매치-찾아라	30
GAME_NAME_024	솔리테어	50
GAME_NAME_025	쥬스소트	25
GAME_NAME_026	컬러 애로우	-
GAME_NAME_027	컬러 케이크	25
GAME_NAME_028	트릭샷 킹	-
GAME_NAME_029	드랍 더 볼	-
GAME_NAME_030	슛 넘버스	-
GAME_NAME_031	아쳐리 소세지	25
GAME_NAME_032	사과가 10개	40
GAME_NAME_033	러브앤워	25
GAME_NAME_034	존퀵	25
GAME_NAME_035	YES!	20
GAME_NAME_036	난 누구일까?	-
GAME_NAME_037	OMG 데이트!	-
GAME_NAME_038	운명	-
GAME_NAME_039	리틀아티스트	20
GAME_NAME_040	라인업	20
GAME_NAME_041	보여?	20
GAME_NAME_042	드로우 밸런스	25
GAME_NAME_043	스택 레이드	-
GAME_NAME_044	드로우 애로우	25
GAME_NAME_045	드롭 스네이크	25
GAME_NAME_046	고양이 2048	45
GAME_NAME_047	화살 블록 고	30
GAME_NAME_048	타일 매치3 GO	25
GAME_NAME_049	라스트 오브 소팅	30
GAME_NAME_050	샌드 블록 매치	50
GAME_NAME_051	슬라이드 아트 퍼즐	25
GAME_NAME_052	드랍키티	35
GAME_NAME_053	애로우 고고	-*/
        public static int GetAdPoint(this GameType gameType)
        {
            int point = 0;
            switch ((int)gameType)
            {
                case 1: point = 30; break;
                case 2: point = 0; break;
                case 3: point = 0; break;
                case 4: point = 45; break;
                case 5: point = 40; break;
                case 6: point = 0; break;
                case 7: point = 30; break;
                case 8: point = 0; break;
                case 9: point = 25; break;
                case 10: point = 25; break;
                case 11: point = 25; break;
                case 12: point = 25; break;
                case 13: point = 25; break;
                case 14: point = 30; break;
                case 15: point = 30; break;
                case 16: point = 0; break;
                case 17: point = 25; break;
                case 18: point = 45; break;
                case 19: point = 30; break;
                case 20: point = 30; break;
                case 21: point = 50; break;
                case 22: point = 30; break;
                case 23: point = 30; break;
                case 24: point = 50; break;
                case 25: point = 25; break;
                case 26: point = 0; break;
                case 27: point = 25; break;
                case 28: point = 0; break;
                case 29: point = 0; break;
                case 30: point = 0; break;
                case 31: point = 25; break;
                case 32: point = 40; break;
                case 33: point = 25; break;
                case 34: point = 25; break;
                case 35: point = 20; break;
                case 36: point = 0; break;
                case 37: point = 0; break;
                case 38: point = 0; break;
                case 39: point = 20; break;
                case 40: point = 20; break;
                case 41: point = 20; break;
                case 42: point = 25; break;
                case 43: point = 0; break;
                case 44: point = 25; break;
                case 45: point = 25; break;
                case 46: point = 45; break;
                case 47: point = 30; break;
                case 48: point = 25; break;
                case 49: point = 30; break;
                case 50: point = 50; break;
                case 51: point = 25; break;
                case 52: point = 35; break;
                case 53: point = 0; break;
                default: point = 10; break;

            }
            return point;
        }
    }

}