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

        [Header("상태 색")]
        public Color selectedEdge = Ui.Hex(0xe8705f);
        public Color shieldEdge = Ui.Hex(0xf0c75e), tauntEdge = Ui.Hex(0xb9bec9), normalEdge = Ui.Hex(0x0b0c10);
        [Tooltip("기본보다 오른 수치의 색")] public Color raised = Ui.Hex(0xb8ffb8);
        [Tooltip("다친 내구도 색")] public Color hurt = Ui.Hex(0xffb0a0);

        static void SetType(Text field, int size, bool bold = false)
        {
            if (field == null) return;
            field.font = Ui.Body;
            field.fontSize = size;
            field.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            field.resizeTextForBestFit = true;
            field.resizeTextMinSize = Mathf.Min(16, size);
            field.resizeTextMaxSize = size;
            field.color = Ui.LabelColor;
        }

        public void Set(CardSnap s, bool enemy, bool selected)
        {
            SetType(title, 23, true);
            SetType(stars, 18);
            SetType(tags, 19, true);
            SetType(description, 20);
            SetType(power, 32, true);
            SetType(durability, 30, true);
            bool uq = !enemy && s.def.unique;
            if (edge != null) edge.color = selected ? selectedEdge : s.shield ? shieldEdge : s.taunt ? tauntEdge : uq ? Ui.UniqueEdge : normalEdge;
            if (body != null)
            {
                string frame = enemy ? "CardEnemy" : uq ? "CardUnique" : s.def.creed == Creed.Violence ? "CardViolence"
                    : s.def.creed == Creed.Faith ? "CardFaith" : "CardCommon";
                body.sprite = Ui.S.Find(frame);
                body.color = body.sprite != null ? Color.white : enemy ? Ui.Enemy : Ui.KindColor(s.def);
                if (powerBox != null) powerBox.color = Color.clear;
                if (durabilityBox != null) durabilityBox.color = Color.clear;
                if (stars != null) stars.color = Ui.Secondary;
                if (title != null) { title.color = Ui.LabelColor; }
                if (description != null) description.color = Ui.LabelColor;
                if (tags != null) tags.color = Ui.Gold;
                float bw = selected || s.shield || s.taunt || uq ? strongEdgeWidth : edgeWidth;
                var rt = body.rectTransform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(bw, bw); rt.offsetMax = new Vector2(-bw, -bw);
            }
            if (uniqueDeco != null) uniqueDeco.SetActive(uq && Ui.S.Find("CardUnique") == null);

            if (title != null) title.text = s.def.name + (s.upgrade > 0 ? Ui.Tag(Ui.Gold, " +" + s.upgrade) : "");
            if (stars != null) stars.text = Ui.Stars(s.def.star) + (enemy ? "" : uq ? Ui.Tag(Ui.UniqueEdge, "  ◆ 고유") : Ui.Tag(Ui.Dim, "  " + s.def.Kind));

            if (tags != null)
            {
                var t = Names.Keywords(s.def.keywords);
                if (s.taunt && (s.def.keywords & Keyword.Taunt) == 0) t += (t == "" ? "" : " · ") + "도발";
                if (s.tough && (s.def.keywords & Keyword.Tough) == 0) t += (t == "" ? "" : " · ") + "튼튼함";
                if (s.shield && (s.def.keywords & Keyword.Shield) == 0) t += (t == "" ? "" : " · ") + "보호막";
                if (s.windfury && (s.def.keywords & Keyword.Windfury) == 0) t += (t == "" ? "" : " · ") + "질풍";
                if (s.howlBonus > 0) t += (t == "" ? "" : " · ") + Ui.Tag(Ui.Good, "울음 횟수+" + s.howlBonus);
                tags.text = t;
            }
            if (description != null)
            {
                string d = s.def.effect == CardEffect.None && s.def.keywords != Keyword.None ? Ui.KeywordHelp(s.def.keywords) : s.def.Describe(s.upgrade);
                if (s.def.questGoal > 0 && (s.def.keywords & Keyword.Quest) != 0) d += s.questDone ? "\n(완료)" : "\n(" + s.questProgress + "/" + s.def.questGoal + ")";
                if ((s.def.keywords & Keyword.Reborn) != 0) d += s.rebornReady ? "" : "\n(환생 소모됨)";
                description.text = d;
            }
            if (power != null) { power.text = s.power.ToString(); power.color = s.power > s.def.power ? raised : Color.white; }
            if (durability != null)
            {
                string d = s.durability < s.maxDurability ? Ui.Tag(hurt, s.durability.ToString()) : s.durability.ToString();
                durability.text = d + "<size=20>/" + s.maxDurability + "</size>";
                durability.color = s.maxDurability > s.def.durability ? raised : Color.white;
            }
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
            // 아래 두 칸은 카드 아래쪽에 붙어 있게 한다(테두리 두께가 바뀌어도 자리가 유지된다)
            foreach (var box in new[] { v.powerBox.rectTransform, v.durabilityBox.rectTransform })
            {
                var p = box.anchoredPosition; box.anchorMin = box.anchorMax = new Vector2(0, 0); box.anchoredPosition = new Vector2(p.x, p.y + h);
            }
            return v;
        }
    }
}
