using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 전투 준비, 전투 화면의 HUD 한 벌(Art/Prefabs/UI/BattleHud). 자리, 크기, 색, 글꼴, 스프라이트는 프리팹에서 고친다.
    /// 코드는 글자와 숫자, 켜고 끄기, 버튼 동작만 정한다. 카드는 이 HUD 위의 Cards 층에 따로 그린다.
    /// </summary>
    public class BattleHudView : MonoBehaviour
    {
        [Header("체력")]
        public HpBarView playerHp;
        public HpBarView enemyHp;

        [Header("왼쪽: 턴, 누적, 게이지, 뽑기 더미")]
        public Text info;

        [Header("가운데 안내문")]
        public Text banner;
        [Tooltip("전투 준비 화면에서 안내문 뒤에 까는 판")] public GameObject bannerPrepBack;
        [Tooltip("전투 화면에서 안내문 뒤에 까는 판")] public GameObject bannerBattleBack;

        [Header("오른쪽: 처음 보는 키워드와 전투 기록")]
        public GameObject keywordGroup;
        public Text keywordTitle;
        [Tooltip("키워드 한 줄씩")] public Text keywords;
        public Text log;
        [Tooltip("키워드가 있을 때와 없을 때 기록에 보이는 줄 수")] public int logLinesWithKeywords = 3, logLines = 9;

        [Header("필살기 (전투 준비, 첫 턴만)")]
        public Button ultimate;
        public Text ultimateText;
        public Color ultimateReady = Ui.Hex(0x8a6a1a), ultimateCan = Ui.Hex(0x7a3fb0), ultimateOff = Ui.Hex(0x232732);

        [Header("아래 도움말 (전투 준비만)")]
        public GameObject hintGroup;
        public Text hint;

        [Header("빈 슬롯 (카드가 없는 자리에 보인다)")]
        [Tooltip("0~5: 내 슬롯, 6~11: 적 슬롯")] public GameObject[] slots = new GameObject[12];

        public void Mode(bool prep)
        {
            if (bannerPrepBack != null) bannerPrepBack.SetActive(prep);
            if (bannerBattleBack != null) bannerBattleBack.SetActive(!prep);
            if (hintGroup != null) hintGroup.SetActive(prep);
            if (ultimate != null) ultimate.gameObject.SetActive(false);
        }

        public void SetKeywords(string text)
        {
            bool any = !string.IsNullOrEmpty(text);
            if (keywordGroup != null) keywordGroup.SetActive(any);
            if (keywords != null) keywords.text = text ?? "";
        }

        public int LogLines => keywordGroup != null && keywordGroup.activeSelf ? logLinesWithKeywords : logLines;

        public void SetUltimate(string text, int state, System.Action onClick)
        {
            if (ultimate == null) return;
            ultimate.gameObject.SetActive(true);
            if (ultimateText != null) ultimateText.text = text;
            var c = state == 2 ? ultimateReady : state == 1 ? ultimateCan : ultimateOff;
            if (ultimate.image != null) ultimate.image.color = ultimate.image.sprite != null ? Color.Lerp(Color.white, c, 0.35f) : c;
            ultimate.interactable = state > 0;
            ultimate.onClick.RemoveAllListeners();
            if (onClick != null) ultimate.onClick.AddListener(() => onClick());
        }

        /// <summary>빈 슬롯 한 칸의 기본 모양(카드 크기). 에디터가 EmptySlot 프리팹을 구울 때 쓴다.</summary>
        public static GameObject BuildEmptySlot(Transform parent, string name = "EmptySlot", float x = 0, float y = 0)
        {
            var slot = Ui.Box(parent, x, y, Ui.CardW, Ui.CardH, new Color(.08f, .08f, .09f, .72f), name);
            Ui.Label(slot.transform, 0, 0, Ui.CardW, Ui.CardH, "빈 슬롯\n<size=16>맞으면 본체 피해</size>", 20, Ui.Dim, TextAnchor.MiddleCenter).name = "Label";
            return slot.gameObject;
        }

        /// <summary>기본 HUD 모양(1920x1080 좌표). 에디터가 BattleHud 프리팹을 구울 때 쓴다.</summary>
        public static BattleHudView Build(Transform parent)
        {
            var root = Ui.Rect(parent, "BattleHud", 0, 0, 1920, 1080);
            var v = root.gameObject.AddComponent<BattleHudView>();
            // 빈 슬롯
            var slotLayer = Ui.Rect(root, "Slots", 0, 0, 1920, 1080);
            for (int i = 0; i < 12; i++)
            {
                bool mine = i < 6; float x = 250 + (i % 6) * 240, y = mine ? 662 : 12;
                string name = (mine ? "MySlot " : "EnemySlot ") + (i % 6);
                v.slots[i] = Ui.S.emptySlot != null ? Ui.Place(Ui.S.emptySlot, slotLayer, name, x, y, Ui.CardW, Ui.CardH).gameObject : BuildEmptySlot(slotLayer, name, x, y);
                v.slots[i].name = name;
            }
            // 체력
            v.playerHp = HpBarView.Build(root, "PlayerHp", 430, 347, Ui.Hex(0x2f9a60));
            v.enemyHp = HpBarView.Build(root, "EnemyHp", 1070, 357, Ui.Hex(0xb83a3a));
            // 왼쪽 정보
            var infoGroup = Ui.Rect(root, "Info", 30, 300, 430, 190);
            Ui.Art(infoGroup, "Dock", 0, 9, 430, 174).name = "Back";
            v.info = Ui.Label(infoGroup, 24, 0, 382, 190, "1번째 턴", 24); v.info.name = "Text";
            // 가운데 안내문
            var bannerGroup = Ui.Rect(root, "Banner", 746, 375, 428, 220);
            v.bannerPrepBack = Ui.Art(bannerGroup, "Dialogue", 0, 0, 428, 220).gameObject; v.bannerPrepBack.name = "PrepBack";
            v.bannerBattleBack = Ui.Art(bannerGroup, "Dialogue", 0, 47, 428, 126).gameObject; v.bannerBattleBack.name = "BattleBack";
            v.banner = Ui.Label(bannerGroup, 29, 15, 370, 190, "", 26, null, TextAnchor.MiddleCenter, true); v.banner.name = "Text";
            // 오른쪽 키워드, 기록
            var side = Ui.Rect(root, "Side", 1490, 300, 415, 336);
            Ui.Art(side, "Dock", 0, 0, 415, 336).name = "Back";
            var kw = Ui.Rect(side, "Keywords", 22, 8, 385, 228);
            v.keywordTitle = Ui.Label(kw, 0, 0, 380, 44, "처음 보는 키워드", 22, Ui.Gold, TextAnchor.MiddleLeft, true); v.keywordTitle.name = "Title";
            v.keywords = Ui.Label(kw, 0, 48, 385, 184, "", 20, null, TextAnchor.UpperLeft); v.keywords.name = "Lines"; v.keywords.lineSpacing = 1.25f;
            v.keywordGroup = kw.gameObject;
            v.log = Ui.Label(side, 15, 10, 385, 316, "", 21, null, TextAnchor.LowerLeft); v.log.name = "Log";
            // 필살기
            v.ultimate = Ui.Button(root, 30, 500, 470, 140, "필살기", null, Ui.Panel, true, 20);
            v.ultimate.name = "Ultimate"; v.ultimateText = v.ultimate.GetComponentInChildren<Text>();
            // 아래 도움말
            var hintGroup = Ui.Rect(root, "Hint", 204, 1026, 900, 52);
            Ui.Art(hintGroup, "Dialogue", 0, 0, 720, 52).name = "Back";
            v.hint = Ui.Label(hintGroup, 46, 6, 900, 36, "", 19, Ui.Dim); v.hint.name = "Text";
            v.hintGroup = hintGroup.gameObject;
            return v;
        }
    }
}
