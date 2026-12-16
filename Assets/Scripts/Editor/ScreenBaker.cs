using System.Collections.Generic;
using System.IO;
using System.Linq;
using LostZone.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.EditorTools
{
    /// <summary>
    /// 실행 중에 그려진 화면 틀을 Art/Screens 프리팹으로 굽는다. 화면 테스트를 LOSTZONE_BAKE를 켜고 돌리면 호출된다.
    /// 이미 있는 화면 프리팹은 덮어쓰지 않는다(그래픽을 고친 것을 지키기 위해). 다시 굽고 싶으면 그 파일을 지운다.
    /// </summary>
    public static class ScreenBaker
    {
        const string Dir = "Assets/Art/Prefabs/Screens";

        public static void Save(GameRoot g)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Prefabs", "Screens");
            foreach (var layer in new[] { g.ScreenLayer, g.OverlayLayer })
                for (int i = 0; i < layer.childCount; i++)
                {
                    var c = layer.GetChild(i);
                    string path = Dir + "/" + c.name + ".prefab";
                    if (File.Exists(path) || c.GetComponentsInChildren<UiNode>(true).Length == 0) continue;
                    var copy = Object.Instantiate(c.gameObject);
                    copy.name = c.name;
                    try { Prepare(copy.transform); PrefabUtility.SaveAsPrefabAsset(copy, path); }
                    finally { Object.DestroyImmediate(copy); }
                }
            AssetDatabase.SaveAssets();
        }

        static void Prepare(Transform root)
        {
            // 잠깐 보이는 연출은 굽지 않는다.
            foreach (var n in root.GetComponentsInChildren<UiNode>(true).Where(n => n != null && n.transient).ToList())
                if (n != null) Object.DestroyImmediate(n.gameObject);
            // 연출 도중(커지기, 쓰러짐, 흐려짐)에 구워지지 않도록 코드가 놓은 자리와 색으로 되돌린다.
            foreach (var n in root.GetComponentsInChildren<UiNode>(true)) Normalize(n);
            foreach (var cg in root.GetComponentsInChildren<CanvasGroup>(true)) cg.alpha = 1;
            // 프리팹으로 찍은 요소(버튼, 카드, 캐릭터)는 프리팹 연결을 살려 둔다: 프리팹을 고치면 화면에도 반영된다.
            foreach (var n in root.GetComponentsInChildren<UiNode>(true).Where(n => n.source != null).ToList()) Relink(n);
            foreach (var n in root.GetComponentsInChildren<UiNode>(true)) { n.baked = true; n.gameObject.SetActive(true); }
            root.gameObject.SetActive(true);
        }

        static void Normalize(UiNode n)
        {
            var rt = (RectTransform)n.transform;
            rt.localRotation = Quaternion.identity;
            if (n.hasRect)
            {
                var c = n.codeRect;
                if (n.kind == "Figure")
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.sizeDelta = Vector2.zero;
                    rt.anchoredPosition = new Vector2(c.x, -c.y);
                    float k = c.z / 200f; var b = n.source != null ? n.source.transform.localScale : Vector3.one;
                    rt.localScale = new Vector3(b.x * k, b.y * k, 1);
                }
                else
                {
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.sizeDelta = new Vector2(c.z, c.w); rt.anchoredPosition = new Vector2(c.x + c.z / 2, -c.y - c.w / 2);
                    rt.localScale = Vector3.one;
                }
            }
            else rt.localScale = Vector3.one;
            if (n.hasColor) { var i = n.Img; if (i != null) i.color = n.codeColor; }
            if (n.hasText) { var t = n.Txt; if (t != null) t.color = n.codeTextColor; }
        }

        static void Relink(UiNode n)
        {
            var old = n.gameObject;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(n.source, old.transform.parent);
            inst.name = old.name;
            var a = (RectTransform)old.transform; var b = (RectTransform)inst.transform;
            b.anchorMin = a.anchorMin; b.anchorMax = a.anchorMax; b.pivot = a.pivot; b.sizeDelta = a.sizeDelta; b.anchoredPosition = a.anchoredPosition;
            b.localScale = a.localScale; b.localRotation = a.localRotation;
            b.SetSiblingIndex(a.GetSiblingIndex());
            // 카드와 HUD는 프리팹이 모양을 다 맡는다: 화면에 덮어쓴 값(override)이 없어야 프리팹을 고친 대로 보인다.
            bool ownsLook = n.source.GetComponent<CardView>() != null || n.source.GetComponent<BattleHudView>() != null || n.source.GetComponent<RunTopBarView>() != null;
            if (!ownsLook) CopyLooks(old.transform, inst.transform);
            EditorUtility.CopySerialized(n, inst.AddComponent<UiNode>());
            // 코드가 프리팹 안에 더 붙인 요소(예: 캐릭터 카드의 Mask)는 옮긴다.
            var extra = new List<Transform>();
            for (int i = 0; i < old.transform.childCount; i++) if (old.transform.GetChild(i).GetComponent<UiNode>() != null) extra.Add(old.transform.GetChild(i));
            foreach (var t in extra) t.SetParent(inst.transform, false);
            Object.DestroyImmediate(old);
        }

        /// <summary>프리팹 안쪽의 글자와 색(예: 카드 이름, 버튼 글자)을 같은 구조끼리 옮긴다.</summary>
        static void CopyLooks(Transform from, Transform to)
        {
            var ti = from.GetComponent<Text>(); var to_ = to.GetComponent<Text>();
            if (ti != null && to_ != null) { to_.text = ti.text; to_.color = ti.color; to_.fontSize = ti.fontSize; }
            var ii = from.GetComponent<Image>(); var io = to.GetComponent<Image>();
            if (ii != null && io != null) io.color = ii.color;
            var go = to.gameObject; go.SetActive(from.gameObject.activeSelf);
            int k = 0;
            for (int i = 0; i < from.childCount && k < to.childCount; i++)
            {
                var c = from.GetChild(i);
                if (c.GetComponent<UiNode>() != null) continue; // 코드가 붙인 요소는 따로 옮긴다
                CopyLooks(c, to.GetChild(k++));
            }
        }
    }
}
