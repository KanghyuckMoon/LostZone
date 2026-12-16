using System;
using System.Collections.Generic;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>
    /// 그래픽 설정 한 곳. Resources/LostZoneSkin 에셋을 고치면 게임 전체에 반영된다.
    /// 색, 글꼴, 기본 도형, 그리고 화면에 찍어내는 프리팹(버튼, 카드, 캐릭터, 적, 이펙트)을 가리킨다.
    /// 비어 있는 칸은 코드가 만드는 기본 모양을 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "LostZone/UI Skin", fileName = "LostZoneSkin")]
    public class UiSkin : ScriptableObject
    {
        [Serializable] public class Art { public string id; public GameObject prefab; }

        [Header("글꼴 (비우면 OS의 맑은 고딕)")]
        public Font font;
        public Font heading;
        [Tooltip("본문과 숫자에 쓰는 고딕체")] public Font bodyFont;
        [Header("성소 UI · 장식, 배경, 초상화")]
        public Sprite[] artwork;
        Dictionary<string, Sprite> byName;

        public Sprite Find(string key)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, Sprite>();
                if (artwork != null)
                    foreach (var sprite in artwork)
                        if (sprite != null) byName[sprite.name] = sprite;
            }
            return byName.TryGetValue(key, out var value) ? value : null;
        }

        void OnValidate() => byName = null;

        [Header("기본 색")]
        public Color background = Ui.Hex(0x14161c);
        public Color panel = Ui.Hex(0x232732), panelHi = Ui.Hex(0x343b4c), text = Ui.Hex(0xe8e6df), dim = Ui.Hex(0x9097a6);
        public Color good = Ui.Hex(0x7fd18b), bad = Ui.Hex(0xe8705f), gold = Ui.Hex(0xf0c75e), accent = Ui.Hex(0x6fb3e8), primary = Ui.Hex(0x3d6fa8), orb = Ui.Hex(0x8fd8ff);

        [Header("카드 바탕색")]
        public Color violenceCard = Ui.Hex(0x6a4a22);
        public Color faithCard = Ui.Hex(0x2c4566), commonCard = Ui.Hex(0x37455f), enemyCard = Ui.Hex(0x5f3434), uniqueCard = Ui.Hex(0x2f5a45);
        [Tooltip("고유 카드 테두리와 무늬 색")] public Color uniqueEdge = Ui.Hex(0x7fe3c4);

        [Header("기본 도형 스프라이트")]
        [Tooltip("패널과 버튼의 둥근 사각형 (9-slice)")] public Sprite rounded;
        public Sprite circle;

        [Header("UI 프리팹")]
        public GameObject button;
        [Tooltip("CardView가 붙은 카드 한 장")] public GameObject card;
        [Tooltip("전투 준비, 전투 화면의 HUD 한 벌 (BattleHudView)")] public GameObject battleHud;
        [Tooltip("카드가 없는 자리에 보이는 빈 슬롯 한 칸. BattleHud의 슬롯 12칸이 이 프리팹을 쓴다")] public GameObject emptySlot;
        [Tooltip("스테이지 화면 위쪽 막대 (RunTopBarView)")] public GameObject runTopBar;

        [Header("전투 연출 프리팹")]
        [Tooltip("떠오르는 글자 (Text)")] public GameObject floatText;
        [Tooltip("맞은 자리의 베기 자국. 자식 Image들이 사라지며 커진다")] public GameObject slash;
        [Tooltip("방어막 조각 하나. 네 개를 쌓아 쓴다")] public GameObject guardPiece;
        [Tooltip("전투 무대 (바닥, 빈 슬롯). 씬에 이미 있으면 씬 것을 쓴다")] public GameObject battleStage;

        [Header("캐릭터와 적 (id로 찾는다. 키 200 기준, 발 중앙이 원점)")]
        public List<Art> characters = new List<Art>();
        public List<Art> enemies = new List<Art>();

        public GameObject Character(string id) { var a = characters.Find(x => x.id == id); return a == null ? null : a.prefab; }
        public GameObject Enemy(string id) { var a = enemies.Find(x => x.id == id); return a == null ? null : a.prefab; }
    }
}
