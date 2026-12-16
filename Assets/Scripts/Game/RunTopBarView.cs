using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 스테이지 화면(지도, 상점, 야영, 이벤트 등) 위쪽 막대(Art/Prefabs/UI/RunTopBar). 자리와 모양은 프리팹에서 고친다.
    /// 코드는 글자, 체력바 채움, 버튼 동작, 긴급 탈출 버튼을 보일지만 정한다.
    /// </summary>
    public class RunTopBarView : MonoBehaviour
    {
        public Text title;
        public HpBarView hp;
        [Tooltip("골드, 구슬, 덱, 대기, 누적, 필살 게이지")] public Text resources;
        public Button auto, deck, gear, rules, emergency;

        public static void Wire(Button b, System.Action onClick)
        {
            if (b == null) return;
            b.onClick.RemoveAllListeners();
            if (onClick != null) b.onClick.AddListener(() => onClick());
        }

        /// <summary>기본 모양(1920x79). 에디터가 RunTopBar 프리팹을 구울 때 쓴다.</summary>
        public static RunTopBarView Build(Transform parent)
        {
            var root = Ui.Rect(parent, "RunTopBar", 0, -3, 1920, 79);
            var v = root.gameObject.AddComponent<RunTopBarView>();
            Ui.Art(root, "Dock", 0, 0, 1920, 79).name = "Back";
            v.title = Ui.Label(root, 30, 3, 310, 76, "지도", 26, null, TextAnchor.MiddleLeft, true); v.title.name = "Title";
            var hp = Ui.Rect(root, "Hp", 345, 21, 260, 40);
            Ui.Art(hp, "Meter", 0, 0, 260, 40).name = "Back";
            var area = Ui.Rect(hp, "FillArea", 3, 3, 254, 34);
            var hv = hp.gameObject.AddComponent<HpBarView>();
            hv.fill = Ui.Box(area, 0, 0, 254, 34, Ui.Hex(0xa83c3c), "Fill");
            hv.valueText = Ui.Label(hp, 0, 0, 260, 40, "본체  0 / 0", 24, Color.white, TextAnchor.MiddleCenter, true); hv.valueText.name = "Value";
            hv.valueFormat = "본체  {0} / {1}";
            v.hp = hv;
            v.resources = Ui.Label(root, 620, 3, 425, 76, "", 21); v.resources.name = "Resources";
            v.auto = Ui.Button(root, 1050, 17, 130, 48, "AUTO", null, null, true, 22); v.auto.name = "Auto";
            v.deck = Ui.Button(root, 1190, 17, 150, 48, "덱 보기", null); v.deck.name = "Deck";
            v.gear = Ui.Button(root, 1350, 17, 150, 48, "소지품", null); v.gear.name = "Gear";
            v.rules = Ui.Button(root, 1510, 17, 140, 48, "규칙", null); v.rules.name = "Rules";
            v.emergency = Ui.Button(root, 1660, 17, 230, 48, "긴급 탈출", null, Ui.Enemy); v.emergency.name = "Emergency";
            return v;
        }
    }
}
