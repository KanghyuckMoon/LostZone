using LostZone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 카드 한 장의 모양. 카드 프리팹(Art/Prefabs/UI/Card)에 붙어 있고, 칸마다 무엇을 보여 줄지만 정한다.
    /// 프리팹에서 위치, 크기, 스프라이트, 글꼴을 바꿔도 되고, 비워 둔 칸은 쓰지 않는다.
    /// </summary>
    public class CardView : MonoBehaviour
    {
        [Header("바탕")]
        [Tooltip("바깥 테두리. 선택, 보호막, 도발, 고유 상태에 따라 색이 바뀐다")] public Image edge;
        [Tooltip("카드 바탕. 사상과 적에 따라 색이 바뀐다")] public Image body;
        [Tooltip("고유 카드에만 켜는 무늬와 안쪽 테두리 묶음")] public GameObject uniqueDeco;
        [Tooltip("테두리 두께: 보통, 강조(선택, 보호막, 도발, 고유)")] public float edgeWidth = 3, strongEdgeWidth = 6;

        [Header("글자")]
        public Text title;
        [Tooltip("별과 종류(폭력, 신앙, 공용, 고유)")] public Text stars;
        [Tooltip("키워드 줄")] public Text tags;
        [Tooltip("효과 설명")] public Text description;
        public Text power, durability;

        [Header("수치 칸")]
        public Image powerBox;
        public Image durabilityBox;

        [Header("종류별 바탕 (비워 두면 아래 색을 쓴다)")]
        public Sprite violenceSprite;
        public Sprite faithSprite, commonSprite, uniqueSprite, enemySprite;
        public Color violenceColor = Ui.Hex(0x6a4a22), faithColor = Ui.Hex(0x2c4566), commonColor = Ui.Hex(0x37455f), uniqueColor = Ui.Hex(0x2f5a45), enemyColor = Ui.Hex(0x5f3434);

        [Header("상태 색")]
        public Color selectedEdge = Ui.Hex(0xe8705f);
        public Color shieldEdge = Ui.Hex(0xf0c75e), tauntEdge = Ui.Hex(0xb9bec9), normalEdge = Ui.Hex(0x0b0c10), uniqueEdge = Ui.Hex(0x7fe3c4);
        [Tooltip("위력, 내구도 숫자의 기본 색")] public Color number = Color.white;
        [Tooltip("기본보다 오른 수치의 색")] public Color raised = Ui.Hex(0xb8ffb8);
        [Tooltip("다친 내구도 색")] public Color hurt = Ui.Hex(0xffb0a0);
        [Tooltip("별 옆 종류 글자 색")] public Color kindText = Ui.Hex(0x9097a6);
        [HideInInspector] public int lookVersion; // 1: 모양을 프리팹이 맡는 방식으로 옮겨 온 카드
        [Tooltip("켜면 상태에 따라 테두리 두께(edgeWidth, strongEdgeWidth)만큼 바탕을 안쪽으로 줄인다")] public bool fitBodyToEdge = true;

        /// <summary>내용만 채운다. 글꼴, 크기, 색, 자리, 스프라이트는 프리팹에 있는 그대로 쓴다.</summary>
        public void Set(CardSnap s, bool enemy, bool selected)
        {
            bool uq = !enemy && s.def.unique;
            if (edge != null) edge.color = selected ? selectedEdge : s.shield ? shieldEdge : s.taunt ? tauntEdge : uq ? uniqueEdge : normalEdge;
            if (body != null)
            {
                var sprite = enemy ? enemySprite : uq ? uniqueSprite : s.def.creed == Creed.Violence ? violenceSprite : s.def.creed == Creed.Faith ? faithSprite : commonSprite;
                body.sprite = sprite;
                body.color = sprite != null ? Color.white : enemy ? enemyColor : uq ? uniqueColor : s.def.creed == Creed.Violence ? violenceColor : s.def.creed == Creed.Faith ? faithColor : commonColor;
                if (fitBodyToEdge)
                {
                    float bw = selected || s.shield || s.taunt || uq ? strongEdgeWidth : edgeWidth;
                    var rt = body.rectTransform;
                    rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(bw, bw); rt.offsetMax = new Vector2(-bw, -bw);
                }
            }
            if (uniqueDeco != null) uniqueDeco.SetActive(uq && uniqueSprite == null);

            if (title != null) title.text = s.def.name + (s.upgrade > 0 ? Ui.Tag(Ui.Gold, " +" + s.upgrade) : "");
            if (stars != null) stars.text = Ui.Stars(s.def.star) + (enemy ? "" : uq ? Ui.Tag(uniqueEdge, "  ◆ 고유") : Ui.Tag(kindText, "  " + s.def.Kind));

            if (tags != null)
            {
                var t = Names.Keywords(s.def.keywords);
                if (s.taunt && (s.def.keywords & Keyword.Taunt) == 0) t += (t == "" ? "" : " · ") + "도발";
                if (s.tough && (s.def.keywords & Keyword.Tough) == 0) t += (t == "" ? "" : " · ") + "튼튼함";
                if (s.shield && (s.def.keywords & Keyword.Shield) == 0) t += (t == "" ? "" : " · ") + "보호막";
                if (s.windfury && (s.def.keywords & Keyword.Windfury) == 0) t += (t == "" ? "" : " · ") + "질풍";
                if (s.howlBonus > 0) t += (t == "" ? "" : " · ") + Ui.Tag(raised, "울음 횟수+" + s.howlBonus);
                tags.text = t;
            }
            if (description != null)
            {
                string d = s.def.effect == CardEffect.None && s.def.keywords != Keyword.None ? Ui.KeywordHelp(s.def.keywords) : s.def.Describe(s.upgrade);
                if (s.def.questGoal > 0 && (s.def.keywords & Keyword.Quest) != 0) d += s.questDone ? "\n(완료)" : "\n(" + s.questProgress + "/" + s.def.questGoal + ")";
                if ((s.def.keywords & Keyword.Reborn) != 0) d += s.rebornReady ? "" : "\n(환생 소모됨)";
                description.text = d;
            }
            if (power != null) { power.text = s.power.ToString(); power.color = s.power > s.def.power ? raised : number; }
            if (durability != null)
            {
                string d = s.durability < s.maxDurability ? Ui.Tag(hurt, s.durability.ToString()) : s.durability.ToString();
                durability.text = d + "<size=" + Mathf.RoundToInt(durability.fontSize * 0.65f) + ">/" + s.maxDurability + "</size>";
                durability.color = s.maxDurability > s.def.durability ? raised : number;
            }
        }

        static void Type(Text field, int size, bool bold, Color c)
        {
            if (field == null) return;
            field.font = Ui.Body;
            field.fontSize = size;
            field.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            field.resizeTextForBestFit = true;
            field.resizeTextMinSize = Mathf.Min(16, size);
            field.resizeTextMaxSize = size;
            field.color = c;
        }

        /// <summary>
        /// 지금 게임의 기본 카드 모양(글꼴, 크기, 색, 종류별 스프라이트)을 프리팹에 써 넣는다.
        /// 프리팹을 처음 만들 때와 메뉴 "카드 프리팹을 기본 모양으로 되돌리기"에서만 쓴다. 게임 중에는 부르지 않는다.
        /// </summary>
        public void ApplyDefaultLook()
        {
            Type(title, 23, true, Ui.LabelColor);
            Type(stars, 18, false, Ui.Secondary);
            Type(tags, 19, true, Ui.Gold);
            Type(description, 20, false, Ui.LabelColor);
            Type(power, 32, true, Color.white);
            Type(durability, 30, true, Color.white);
            violenceSprite = Ui.S.Find("CardViolence"); faithSprite = Ui.S.Find("CardFaith"); commonSprite = Ui.S.Find("CardCommon");
            uniqueSprite = Ui.S.Find("CardUnique"); enemySprite = Ui.S.Find("CardEnemy");
            violenceColor = Ui.S.violenceCard; faithColor = Ui.S.faithCard; commonColor = Ui.S.commonCard; uniqueColor = Ui.S.uniqueCard; enemyColor = Ui.S.enemyCard;
            uniqueEdge = Ui.UniqueEdge; kindText = Ui.Dim; lookVersion = 1;
            bool framed = violenceSprite != null;
            if (powerBox != null) powerBox.color = framed ? Color.clear : Ui.Hex(0x9a4a32);
            if (durabilityBox != null) durabilityBox.color = framed ? Color.clear : Ui.Hex(0x2d5a7a);
        }

        /// <summary>기본 카드 모양을 g 위에 만든다(220x280). 에디터가 이것으로 카드 프리팹을 굽는다.</summary>
        public static CardView Build(GameObject g)
        {
            const float W = Ui.CardW, H = Ui.CardH, bw = 6, w = W - bw * 2, h = H - bw * 2;
            var v = g.AddComponent<CardView>();
            var t = g.transform;
            v.edge = Ui.Box(t, 0, 0, W, H, v.normalEdge, "Edge", true);
            v.body = Ui.Box(t, bw, bw, w, h, Ui.Common, "Body");
            var b = v.body.transform;

            // 고유 무늬: 바탕 전체에 옅은 마름모, 안쪽 민트색 테두리, 네 모서리 마름모
            var deco = Ui.Rect(b, "UniqueDeco", 0, 0, w, h);
            var pat = new Color(Ui.UniqueEdge.r, Ui.UniqueEdge.g, Ui.UniqueEdge.b, 0.07f);
            var rows = new System.Text.StringBuilder();
            for (int i = 0; i < 7; i++) rows.Append(i % 2 == 0 ? "◇     ◇     ◇" : "    ◇     ◇    ").Append('\n');
            Ui.Label(deco, 0, 0, w, h, rows.ToString(), 22, pat, TextAnchor.MiddleCenter).name = "Pattern";
            var line = new Color(Ui.UniqueEdge.r, Ui.UniqueEdge.g, Ui.UniqueEdge.b, 0.85f);
            Ui.Box(deco, 4, 4, w - 8, 2, line, "Line"); Ui.Box(deco, 4, h - 6, w - 8, 2, line, "Line");
            Ui.Box(deco, 4, 4, 2, h - 8, line, "Line"); Ui.Box(deco, w - 6, 4, 2, h - 8, line, "Line");
            foreach (var (cx, cy) in new[] { (0f, 0f), (w - 22, 0f), (0f, h - 24), (w - 22, h - 24) }) Ui.Label(deco, cx, cy, 22, 24, "◆", 16, Ui.UniqueEdge, TextAnchor.MiddleCenter).name = "Corner";
            deco.gameObject.SetActive(false);
            v.uniqueDeco = deco.gameObject;

            v.title = Ui.Label(b, 8, 4, w - 16, 34, "", 22, Ui.Text, TextAnchor.MiddleCenter, true); v.title.name = "Title";
            v.stars = Ui.Label(b, 8, 36, w - 16, 24, "", 16, Ui.Dim, TextAnchor.MiddleCenter); v.stars.name = "Stars";
            v.tags = Ui.Label(b, 6, 62, w - 12, 26, "", 17, Ui.Gold, TextAnchor.MiddleCenter, true); v.tags.name = "Keywords";
            v.description = Ui.Label(b, 10, 90, w - 20, h - 160, "", 18, Ui.Text, TextAnchor.MiddleCenter); v.description.name = "Description";
            v.powerBox = Ui.Box(b, 8, h - 64, 78, 56, Ui.Hex(0x9a4a32), "PowerBox");
            v.power = Ui.Label(v.powerBox.transform, 0, 0, 78, 56, "", 36, Color.white, TextAnchor.MiddleCenter, true); v.power.name = "Power";
            v.durabilityBox = Ui.Box(b, w - 106, h - 64, 98, 56, Ui.Hex(0x2d5a7a), "DurabilityBox");
            v.durability = Ui.Label(v.durabilityBox.transform, 0, 0, 98, 56, "", 34, Color.white, TextAnchor.MiddleCenter, true); v.durability.name = "Durability";
            v.ApplyDefaultLook();
            // 아래 두 칸은 카드 아래쪽에 붙어 있게 한다(테두리 두께가 바뀌어도 자리가 유지된다)
            foreach (var box in new[] { v.powerBox.rectTransform, v.durabilityBox.rectTransform })
            {
                var p = box.anchoredPosition; box.anchorMin = box.anchorMax = new Vector2(0, 0); box.anchoredPosition = new Vector2(p.x, p.y + h);
            }
            return v;
        }
    }
}
