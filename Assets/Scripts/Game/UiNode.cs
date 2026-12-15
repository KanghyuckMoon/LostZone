using System;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 화면 요소 하나의 표식. 씬에 미리 배치된(baked) 요소는 화면을 그릴 때 새로 만들지 않고 다시 쓴다.
    ///
    /// 씬에서 고친 값이 이긴다: 코드가 굽던 때와 같은 자리, 색, 글자 크기를 요구하면 씬에 저장된 값을 그대로 쓰고,
    /// 상태에 따라 다른 값을 요구할 때만(예: 선택된 탭 색, 체력바 길이) 코드 값을 쓴다.
    /// 그래픽을 고칠 때 이 컴포넌트의 값은 건드리지 않아도 된다.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiNode : MonoBehaviour
    {
        [Tooltip("요소 종류와 이름. 코드가 같은 요소를 찾는 데 쓴다")] public string kind, key;
        [Tooltip("씬에 미리 배치된 요소")] public bool baked;
        [Tooltip("이 요소를 만든 프리팹(버튼, 카드, 캐릭터 등). 안쪽은 프리팹이 책임진다")] public GameObject source;

        // 구울 때 코드가 요구한 값. 지금 코드가 같은 값을 요구하면 씬 값을 쓴다.
        [HideInInspector] public Vector4 codeRect;
        [HideInInspector] public bool hasRect, hasColor, hasText, codeBold;
        [HideInInspector] public Color codeColor, codeTextColor;
        [HideInInspector] public int codeSize, codeAlign;
        [HideInInspector] public bool transient;

        [NonSerialized] public int claimed = -1;

        // 씬에 저장된 값(처음 쓰기 직전에 읽어 둔다)
        bool captured;
        Vector2 bMin, bMax, bPivot, bSize, bPos;
        Vector3 bScale;
        Quaternion bRot;
        Color bColor, bTextColor;
        int bFontSize;
        TextAnchor bAlign;
        FontStyle bStyle;

        public Image Img { get { return GetComponent<Image>(); } }
        public Text Txt
        {
            get
            {
                var t = GetComponent<Text>();
                if (t == null && (source != null || kind == "Button" || kind == "Card")) t = GetComponentInChildren<Text>(true);
                return t;
            }
        }

        public void Capture()
        {
            if (captured || !baked) return;
            captured = true;
            var rt = (RectTransform)transform;
            bMin = rt.anchorMin; bMax = rt.anchorMax; bPivot = rt.pivot; bSize = rt.sizeDelta; bPos = rt.anchoredPosition;
            bScale = rt.localScale; bRot = rt.localRotation;
            var i = Img; if (i != null) bColor = i.color;
            var t = Txt; if (t != null) { bTextColor = t.color; bFontSize = t.fontSize; bAlign = t.alignment; bStyle = t.fontStyle; }
        }

        static bool Near(Vector4 a, Vector4 b) { return (a - b).sqrMagnitude < 0.01f; }
        static bool Near(Color a, Color b) { return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) < 0.004f; }

        /// <summary>코드가 이 자리를 요구한다. 씬 값을 쓰면 true.</summary>
        public bool KeepRect(Vector4 code)
        {
            if (baked && hasRect && Near(codeRect, code))
            {
                Capture();
                var rt = (RectTransform)transform;
                rt.anchorMin = bMin; rt.anchorMax = bMax; rt.pivot = bPivot; rt.sizeDelta = bSize; rt.anchoredPosition = bPos;
                rt.localScale = bScale; rt.localRotation = bRot;
                return true;
            }
            if (!baked) { codeRect = code; hasRect = true; }
            else { Capture(); transform.localScale = bScale; transform.localRotation = bRot; }
            return false;
        }

        public bool SameRect(Vector4 code) { return hasRect && Near(codeRect, code); }

        public void SetColor(Graphic g, Color code)
        {
            if (g == null) return;
            if (baked && hasColor && Near(codeColor, code)) { Capture(); g.color = bColor; return; }
            g.color = code;
            if (!baked) { codeColor = code; hasColor = true; }
        }

        public void SetText(Text t, int size, Color color, TextAnchor align, bool bold)
        {
            if (t == null) return;
            bool lobby = Ui.InLobby(t.transform);
            bool heading = bold && (lobby || size >= 32);
            t.font = heading && Ui.S.heading != null ? Ui.S.heading : lobby ? Ui.Font : Ui.Body;
            if (baked && hasText)
            {
                Capture();
                if (size == codeSize && bFontSize != codeSize) size = bFontSize;
                if (Near(color, codeTextColor) && !Near(bTextColor, codeTextColor)) color = bTextColor;
                if ((int)align == codeAlign) align = bAlign;
            }

            int preferred = lobby ? size : Mathf.Max(21, size);
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(14, preferred);
            t.resizeTextMaxSize = preferred;
            t.fontSize = preferred;
            t.color = lobby ? color : color == Ui.Dim ? Ui.Secondary : color == Ui.Text ? Ui.LabelColor : color;
            t.alignment = align;
            t.fontStyle = bold && !heading && !lobby ? FontStyle.Bold : FontStyle.Normal;
            if (!baked) { codeSize = size; codeTextColor = color; codeAlign = (int)align; codeBold = bold; hasText = true; }
        }
    }
}
