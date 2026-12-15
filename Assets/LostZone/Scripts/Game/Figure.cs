using System.Collections.Generic;
using LostZone.Core;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// 캐릭터와 적의 모습. 스킨에 캐릭터(id)나 적(id) 프리팹이 있으면 그것을 찍고,
    /// 없으면 원과 사각형으로 만든 기본 모습을 그린다. 프리팹은 키 200 기준, 발 중앙이 원점이다.
    /// </summary>
    public static class Figure
    {
        /// <summary>캐릭터 순번(도감 순서)을 id로 바꾸는 표. GameRoot가 채운다.</summary>
        public static List<string> CharacterIds = new List<string>();

        static RectTransform FromPrefab(GameObject prefab, Transform p, float x, float footY, float height, string name)
        {
            var g = Object.Instantiate(prefab, p, false);
            g.name = name; g.SetActive(true);
            var rt = (RectTransform)g.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.sizeDelta = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, -footY);
            float s = height / 200f; var b = prefab.transform.localScale;
            rt.localScale = new Vector3(b.x * s, b.y * s, 1);
            Ui.ApplyFont(g);
            return rt;
        }

        /// <summary>야수 조련사와 작은 짐승 동료. index는 도감 순서.</summary>
        public static RectTransform Trainer(Transform p, float x, float footY, float height, int index, bool companion = true)
        {
            var prefab = index >= 0 && index < CharacterIds.Count ? Ui.S.Character(CharacterIds[index]) : null;
            if (prefab == null) return BuildTrainer(p, x, footY, height, index, companion);
            var r = FromPrefab(prefab, p, x, footY, height, "Trainer");
            var v = r.GetComponent<FigureView>();
            if (v != null && v.companion != null) v.companion.SetActive(companion);
            return r;
        }

        public static RectTransform Enemy(Transform p, float x, float footY, float height, EnemyDef e)
        {
            var prefab = Ui.S.Enemy(e.id);
            return prefab == null ? BuildEnemy(p, x, footY, height, e) : FromPrefab(prefab, p, x, footY, height, "Enemy");
        }

        /// <summary>팔(휘두르는 부분). 프리팹은 FigureView.arm, 기본 모습은 "Arm" 자식.</summary>
        public static Transform ArmOf(Transform figure)
        {
            var v = figure.GetComponent<FigureView>();
            return v != null && v.arm != null ? v.arm : figure.Find("Arm");
        }

        static readonly Color[] Accents = { Ui.Hex(0x58a6d8), Ui.Hex(0xe59a4a), Ui.Hex(0xb07ae0), Ui.Hex(0x6fc48a), Ui.Hex(0x9aa0b0), Ui.Hex(0xe8d070), Ui.Hex(0xd05a4a), Ui.Hex(0xe070b0), Ui.Hex(0x58d0c8) };
        public static Color Accent(int i) { return Accents[i % Accents.Length]; }

        /// <summary>발 중앙이 (x, footY)에 오는 캐릭터. 기본은 오른쪽을 보고, faceLeft면 뒤집는다.</summary>
        static RectTransform Root(Transform p, float x, float footY, float height, bool faceLeft, string name)
        {
            var rt = Ui.Rect(p, name, x, footY, 0, 0);
            float s = height / 200f; // 아래 도형들은 키 200 기준 좌표다
            rt.localScale = new Vector3(faceLeft ? -s : s, s, 1);
            return rt;
        }

        static void Part(Transform p, float cx, float bottom, float w, float h, Color c, bool round = false, float rot = 0)
        {
            var i = Ui.Box(p, cx - w / 2, -bottom - h, w, h, c, "Part");
            if (round) i.sprite = Ui.Circle;
            i.rectTransform.localRotation = Quaternion.Euler(0, 0, rot);
        }
        /// <summary>(x, y)를 축으로 도는 묶음. 안의 도형은 축 기준 좌표로 그린다.</summary>
        static RectTransform Arm(Transform p, float x, float y) { return Ui.Rect(p, "Arm", x, -y, 0, 0); }
        static Color Dark(Color c, float f = 0.6f) { return new Color(c.r * f, c.g * f, c.b * f); }

        /// <summary>야수 조련사와 작은 짐승 동료.</summary>
        public static RectTransform BuildTrainer(Transform p, float x, float footY, float height, int index, bool companion = true)
        {
            var r = Root(p, x, footY, height, false, "Trainer");
            var a = Accent(index); var skin = Ui.Hex(0xe8c9a8); var cloth = Ui.Hex(0x3a4560);
            Part(r, 0, -8, 130, 18, new Color(0, 0, 0, 0.35f), true);
            if (companion)
            {
                var b = Ui.Rect(r, "Companion", -74, 0, 0, 0);
                b.localScale = new Vector3(0.36f, 0.36f, 1);
                BeastParts(b, Dark(a, 0.75f), Ui.Gold);
            }
            Part(r, -12, 70, 62, 84, Dark(a), false, -8);                       // 망토
            Part(r, -13, 0, 18, 66, Dark(cloth)); Part(r, 13, 0, 18, 66, cloth); // 다리
            Part(r, 0, 58, 52, 74, cloth); Part(r, 0, 84, 52, 12, a);            // 몸통, 띠
            var arm = Arm(r, 22, 122);                                           // 어깨를 축으로 휘두른다
            Part(arm, 8, -44, 15, 52, skin, false, 35);                          // 팔
            Part(arm, 26, -116, 7, 172, Ui.Hex(0x8a6a48)); Part(arm, 26, 46, 24, 24, a, true); // 지팡이
            int hair = index % 3;
            if (index >= 7) Part(r, 0, 120, 104, 96, new Color(1f, 0.85f, 0.4f, 0.35f), true); // SSR 후광
            if (hair == 1) Part(r, -20, 122, 18, 64, Dark(a, 0.8f), true, 12);  // 묶은 머리
            if (hair == 2) { Part(r, -22, 112, 22, 70, Dark(a, 0.8f), true); Part(r, 20, 124, 14, 50, Dark(a, 0.8f), true); } // 긴 머리
            Part(r, -3, 134, 60, 62, Dark(a, 0.8f), true); Part(r, 4, 132, 48, 50, skin, true);
            Part(r, 0, 162, 54, 22, Dark(a, 0.8f), true);                        // 앞머리
            if (index >= 3) { Part(r, -22, 182, 14, 30, Dark(a), false, 18); Part(r, 20, 182, 14, 30, Dark(a), false, -18); } // 짐승 귀 머리장식
            if (index >= 3) Part(r, 2, 122, 50, 14, a);                            // 목도리
            Part(r, 10, 150, 6, 9, Ui.Bg, true); Part(r, 22, 150, 6, 9, Ui.Bg, true);
            var v = r.gameObject.AddComponent<FigureView>(); v.arm = arm; v.companion = companion ? r.Find("Companion").gameObject : null;
            return r;
        }

        public static RectTransform BuildEnemy(Transform p, float x, float footY, float height, EnemyDef e)
        {
            var r = Root(p, x, footY, height, true, "Enemy");
            var eye = Ui.Hex(0xff5a48);
            var main = e.tier == EnemyTier.Weak ? Ui.Hex(0x7a6a58) : e.tier == EnemyTier.Danger ? Ui.Hex(0x8a5540) : e.tier == EnemyTier.Despair ? Ui.Hex(0x8a3440) : Ui.Hex(0x6a2048);
            Part(r, 0, -8, 150, 18, new Color(0, 0, 0, 0.35f), true);
            switch (e.shape)
            {
                case FigureShape.Beast: BeastParts(r, main, eye); break;
                case FigureShape.Machine:
                    Part(r, -34, 0, 30, 50, Dark(main)); Part(r, 34, 0, 30, 50, Dark(main));
                    Part(r, 0, 44, 122, 92, main); Part(r, 0, 66, 76, 12, Dark(main)); Part(r, 0, 88, 76, 12, Dark(main));
                    var gun = Arm(r, 50, 74); Part(gun, 24, -12, 60, 24, Dark(main)); Part(r, -72, 56, 24, 70, Dark(main));
                    Part(r, 6, 136, 70, 46, main); Part(r, 18, 150, 34, 14, eye);
                    break;
                default:
                    bool lord = e.shape == FigureShape.Lord;
                    Part(r, -16, 22, lord ? 120 : 64, 120, Dark(main), false, -6);
                    Part(r, -16, 0, 22, 62, Dark(main)); Part(r, 16, 0, 22, 62, Dark(main, 0.75f));
                    Part(r, 0, 54, lord ? 88 : 60, 84, main);
                    var hand = Arm(r, 26, 116);
                    Part(hand, 14, -50, 18, 60, Dark(main, 0.8f), false, 40);
                    Part(hand, 44, -76, lord ? 16 : 9, lord ? 150 : 96, Ui.Hex(0xa9afbb), false, -18);
                    Part(r, 2, 130, 52, 54, Dark(main, 0.8f), true);
                    Part(r, 12, 152, 9, 7, eye, true); Part(r, 24, 152, 9, 7, eye, true);
                    if (lord) for (int i = -1; i <= 1; i++) Part(r, 2 + i * 18, 174, 14, 32 - Mathf.Abs(i) * 8, Ui.Gold, false, -i * 12);
                    break;
            }
            r.gameObject.AddComponent<FigureView>().arm = (RectTransform)r.Find("Arm");
            return r;
        }

        static void BeastParts(Transform r, Color c, Color eye)
        {
            Part(r, -88, 92, 60, 14, Dark(c), true, -35);
            foreach (int x in new[] { -48, -26, 30, 50 }) Part(r, x, 0, 16, 62, Dark(c, x == -26 || x == 30 ? 0.5f : 0.75f));
            Part(r, 0, 46, 144, 74, c, true);
            Part(r, 48, 120, 18, 44, Dark(c), false, 14); Part(r, 72, 122, 18, 44, Dark(c), false, -10);
            Part(r, 62, 78, 68, 64, c, true); Part(r, 92, 82, 42, 30, Dark(c, 0.85f), true);
            Part(r, 74, 112, 11, 9, eye, true);
            Part(r, 92, 76, 6, 12, Color.white); Part(r, 104, 78, 6, 10, Color.white);
        }
    }
}

