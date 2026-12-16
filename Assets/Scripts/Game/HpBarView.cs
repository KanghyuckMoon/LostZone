using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 이름과 체력바 한 묶음(전투 HUD의 내 캐릭터, 적). 모양과 자리는 BattleHud 프리팹 안에서 고친다.
    /// 코드는 이름, 체력 숫자, 채움 비율만 바꾼다. 채움은 fill의 오른쪽 앵커를 비율만큼 옮겨서 나타낸다.
    /// </summary>
    public class HpBarView : MonoBehaviour
    {
        public Text nameText;
        [Tooltip("채워지는 막대. 부모(바 안쪽 영역)를 꽉 채우도록 앵커가 잡혀 있어야 한다")] public Image fill;
        public Text valueText;
        [Tooltip("숫자 표시 형식. {0}: 현재, {1}: 최대")] public string valueFormat = "{0} / {1}";

        public void Set(string name, int hp, int max)
        {
            if (nameText != null) nameText.text = name;
            float f = max <= 0 ? 0 : Mathf.Clamp01((float)hp / max);
            if (fill != null)
            {
                var rt = fill.rectTransform; rt.anchorMin = Vector2.zero; rt.anchorMax = new Vector2(f, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
                fill.enabled = f > 0;
            }
            if (valueText != null) valueText.text = string.Format(valueFormat, Mathf.Max(0, hp), max);
        }

        /// <summary>기본 모양(420x76): 위에 이름 띠, 아래에 체력바. 에디터가 BattleHud 프리팹을 구울 때 쓴다.</summary>
        public static HpBarView Build(Transform parent, string name, float x, float y, Color fillColor)
        {
            var root = Ui.Rect(parent, name, x, y, 420, 76);
            var v = root.gameObject.AddComponent<HpBarView>();
            Ui.Box(root, 0, 0, 420, 36, new Color(.06f, .06f, .07f, .82f), "NameBack");
            v.nameText = Ui.Label(root, 0, 0, 420, 36, "이름", 22, null, TextAnchor.MiddleCenter, true); v.nameText.name = "Name";
            Ui.Round(root, 56, 34, 308, 38, Ui.Hex(0x0b0c10)).name = "BarBack";
            var area = Ui.Rect(root, "FillArea", 60, 38, 300, 30);
            v.fill = Ui.Box(area, 0, 0, 300, 30, fillColor, "Fill");
            v.valueText = Ui.Label(root, 60, 38, 300, 30, "0 / 0", 22, Color.white, TextAnchor.MiddleCenter, true); v.valueText.name = "Value";
            return v;
        }
    }
}
