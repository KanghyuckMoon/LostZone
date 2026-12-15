using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>상점, 모집(가챠), 퀘스트.</summary>
    public partial class GameRoot
    {
        readonly Rng hubRng = new Rng(Environment.TickCount);
        int banner0;
        GrowthTuning G { get { return Data.tuning.growth; } }

        int UnlockLevel(string tab) { return tab == "제작" || tab == "연구소" || tab == "탐사" ? G.unlockCraft : tab == "개조" ? G.unlockMod : 1; }
        bool TabOpen(string tab) { return Meta.accountLevel >= UnlockLevel(tab); }

        /// <summary>출전과 상관없는 거점 기록. 시험용 결제와 뽑기, 구매를 남긴다.</summary>
        void HubLog(string kind, string detail, int amount)
        {
            try { Directory.CreateDirectory(Dir); File.AppendAllText(Path.Combine(Dir, "lostzone_hublog.csv"), string.Join(",", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), kind, detail, amount, "계정 " + Meta.accountLevel, "크리스탈 " + Meta.crystals, "골드 " + Meta.gold) + "\n"); }
            catch (IOException e) { Debug.LogWarning("거점 기록을 쓰지 못했습니다: " + e.Message); }
        }

        // ---------- 상점 ----------
        /// <summary>상품 한 칸: 아이콘, 이름, 가격. 누르면 구매 창이 뜬다.</summary>
        void Goods(Transform p, float x, float y, float w, float h, string kind, int count, string name, string note, string money, int price, bool enabled, Action onClick, string id)
        {
            Ui.Button(p, x, y, w, h, "", onClick, Glass, enabled).name = id;
            float s = Mathf.Min(w, h) * 0.44f;
            Item(p, x + (w - s) / 2, y + 28, s, kind, count);
            Ui.Label(p, x + 10, y + 38 + s, w - 20, 50, name, 27, null, TextAnchor.MiddleCenter, true);
            Ui.Label(p, x + 10, y + 86 + s, w - 20, 36, note, 20, Ui.Dim, TextAnchor.MiddleCenter);
            Ui.Round(p, x + 16, y + h - 78, w - 32, 62, Ui.Hex(0x171b25));
            Glyph(p, x + w / 2 - 48, y + h - 47, 32, money); Ui.Label(p, x + w / 2 - 22, y + h - 78, 140, 62, price.ToString("N0"), 28, null, TextAnchor.MiddleLeft, true);
            if (!enabled) Ui.Round(p, x, y, w, h, new Color(0.04f, 0.05f, 0.08f, 0.6f));
        }

        void ShopPage(Transform p)
        {
            Side(p, "shop", "오늘의 재료", "재료 꾸러미", "충전");
            switch (View("shop"))
            {
                case 1:
                    int g = View("pack");
                    for (int i = 0; i < G.crystalMatPrice.Length; i++) { int k = i; Ui.Button(p, 360 + i * 200, 140, 188, 66, new[] { "일반", "고급", "희귀" }[i], () => { views["pack"] = k; ShowHub("상점"); }, g == i ? Ui.Primary : Glass, true, 26).name = "Pack grade " + i; }
                    for (int l = 0; l < 4; l++)
                    {
                        var line = (MatLine)l; int m = Mats.Id(line, g);
                        Goods(p, 360 + l * 380, 260, 360, 480, "m" + m, G.crystalMatCount[g], Mats.Name(m), Mats.Lines[l] + " 재료", "crystal", G.crystalMatPrice[g], true, () => ShowPack(line, g), "Pack " + m);
                    }
                    break;
                case 2:
                    for (int i = 0; i < G.packs.Length; i++)
                    {
                        int n = G.packs[i]; float x = 360 + i * 510;
                        Ui.Button(p, x, 200, 480, 620, "", () => ConfirmPack(n), Glass).name = "Pay " + i;
                        Ui.Disc(p, x + 240, 420, 300, new Color(0.5f, 0.88f, 0.91f, 0.04f));
                        for (int k = 0; k <= i * 2; k++) Glyph(p, x + 240 + (k - i) * (i == 2 ? 58 : 74), 420 + (k % 2 == 0 ? 0 : -60), 130, "crystal");
                        Ui.Label(p, x, 600, 480, 90, n.ToString("N0"), 56, Crystal, TextAnchor.MiddleCenter, true);
                        Ui.Label(p, x, 710, 480, 60, "테스트 결제", 26, Ui.Dim, TextAnchor.MiddleCenter);
                    }
                    Ui.Label(p, 360, 860, 1500, 60, "테스트용, 실제로 결제되지 않음", 26, Ui.Bad, TextAnchor.MiddleCenter);
                    break;
                default:
                    for (int i = 0; i < Meta.shop.Count && i < 8; i++)
                    {
                        var s = Meta.shop[i]; int k = i;
                        Goods(p, 360 + i % 4 * 380, 140 + i / 4 * 410, 360, 390, "m" + s.mat, 0, Mats.Name(s.mat), s.left > 0 ? "남은 수량 " + s.left : "품절", "gold", s.price, s.left > 0, () => ShowBuy(k, 1), "Goods " + i);
                    }
                    var now = DateTime.Now; var left = now.AddHours(-G.refreshHour).Date.AddDays(1).AddHours(G.refreshHour) - now;
                    Ui.Label(p, 360, 965, 1500, 50, "새 물건까지 " + (int)left.TotalHours + "시간 " + left.Minutes + "분", 23, Ui.Dim, TextAnchor.MiddleCenter);
                    break;
            }
        }

        void ShowBuy(int index, int count)
        {
            var s = Meta.shop[index]; int afford = Mathf.Min(s.left, Meta.gold / Mathf.Max(1, s.price)); count = Mathf.Clamp(count, 1, Mathf.Max(1, afford));
            var r = Popup("구매", 760, 660);
            Item(r, 300, 100, 160, "m" + s.mat); Ui.Label(r, 40, 270, 680, 50, "<b>" + MatName(s.mat) + "</b>" + Ui.Tag(Ui.Dim, "   보유 " + Meta.mats[s.mat]), 28, null, TextAnchor.MiddleCenter);
            Ui.Button(r, 150, 345, 90, 80, "-", () => ShowBuy(index, count - 1), null, count > 1, 40).name = "Less";
            Ui.Label(r, 240, 345, 180, 80, count.ToString(), 46, null, TextAnchor.MiddleCenter, true);
            Ui.Button(r, 420, 345, 90, 80, "+", () => ShowBuy(index, count + 1), null, count < afford, 40).name = "More";
            Ui.Button(r, 525, 345, 110, 80, "최대", () => ShowBuy(index, afford), null, count < afford, 25).name = "Max";
            Glyph(r, 320, 480, 40, "gold"); Ui.Label(r, 350, 450, 250, 60, (count * s.price).ToString("N0"), 34, afford > 0 ? Ui.Text : Ui.Bad, TextAnchor.MiddleLeft, true);
            Ui.Button(r, 180, 530, 400, 95, afford > 0 ? "구매" : "골드 부족", () => { int got = Meta.BuyGold(s, count); Save(); HubLog("shop", Mats.Name(s.mat), got); ShowHub("상점", Mats.Name(s.mat) + " +" + got); }, Ui.Primary, afford > 0, 32).name = "Buy";
        }

        void ShowPack(MatLine line, int g)
        {
            int m = Mats.Id(line, g), price = G.crystalMatPrice[g]; var r = Popup("구매", 760, 560); bool can = Meta.crystals >= price;
            Item(r, 290, 100, 180, "m" + m, G.crystalMatCount[g]); Ui.Label(r, 40, 290, 680, 50, "<b>" + MatName(m) + "</b>" + Ui.Tag(Ui.Dim, "   보유 " + Meta.mats[m]), 28, null, TextAnchor.MiddleCenter);
            Glyph(r, 320, 380, 44, "crystal"); Ui.Label(r, 350, 350, 250, 60, price.ToString("N0"), 34, can ? Ui.Text : Ui.Bad, TextAnchor.MiddleLeft, true);
            Ui.Button(r, 180, 430, 400, 95, can ? "구매" : "크리스탈 부족", () => { if (Meta.BuyCrystalMats(Data, line, g)) { Save(); HubLog("crystal_mat", Mats.Name(m), price); ShowHub("상점", Mats.Name(m) + " +" + G.crystalMatCount[g]); } }, Ui.Primary, can, 32).name = "Buy";
        }

        void ConfirmPack(int n)
        {
            var r = Popup("크리스탈 충전", 760, 560);
            Glyph(r, 380, 190, 130, "crystal"); Ui.Label(r, 40, 270, 680, 80, n.ToString("N0"), 52, Crystal, TextAnchor.MiddleCenter, true);
            Ui.Label(r, 40, 355, 680, 50, "테스트용, 실제로 결제되지 않음", 25, Ui.Bad, TextAnchor.MiddleCenter);
            Ui.Button(r, 180, 430, 400, 95, "받기", () => { Meta.crystals += n; Save(); HubLog("test_payment", "pack", n); ShowHub("상점", "크리스탈 +" + n.ToString("N0")); }, Ui.Primary, true, 32).name = "Pay confirm";
        }

        // ---------- 모집 ----------
        List<CharacterDef> Pool { get { return Data.characters.Where(c => c.grade != Grade.Base).OrderByDescending(c => c.grade).ToList(); } }
        float RateOf(CharacterDef w) { return G.gachaRate[(int)w.grade - 1] / (float)Data.characters.Count(c => c.grade == w.grade); }

        /// <summary>배너 한 장. 확률과 목록은 버튼을 눌러야 보인다.</summary>
        void GachaPage(Transform p)
        {
            var top = Pool.Where(c => c.grade == Grade.SSR).ToList(); banner0 = (banner0 + top.Count) % top.Count; var w = top[banner0]; int look = Data.characters.IndexOf(w);
            Ui.Disc(p, 1180, 520, 980, new Color(1, 1, 1, 0.015f)); Ui.Disc(p, 1180, 520, 700, new Color(1, 1, 1, 0.02f));
            Figure.Trainer(p, 1180, 1200, 1080, look, false);
            Ui.Label(p, 110, 220, 700, 60, GradeText(Grade.SSR), 46, null, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 105, 280, 800, 160, w.name.Substring(w.name.LastIndexOf(' ') + 1), 120, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(p, 110, 450, 640, 100, w.text, 28);
            if (top.Count > 1)
            {
                Ui.Button(p, 30, 500, 60, 110, "<", () => { banner0--; ShowHub("모집"); }, Glass, true, 34).name = "Banner prev";
                Ui.Button(p, 1830, 500, 60, 110, ">", () => { banner0++; ShowHub("모집"); }, Glass, true, 34).name = "Banner next";
            }
            Ui.Button(p, 110, 930, 200, 76, "확률", ShowRates, Glass, true, 26).name = "Rates";
            Ui.Button(p, 325, 930, 200, 76, "캐릭터", ShowPool, Glass, true, 26).name = "Pool";
            int until = G.pity - Meta.sinceSSR + 1;
            Ui.Label(p, 1180, 835, 690, 50, until <= 1 ? "다음은 SSR 확정" : "SSR 확정까지 " + until + "회", 24, Ui.Gold, TextAnchor.MiddleRight);
            void PullButton(float x, float bw, int n, Color c)
            {
                int cost = G.pullCost * n;
                Ui.Button(p, x, 895, bw, 130, "", () => Draw(n), c, Meta.crystals >= cost).name = "Pull " + n;
                Ui.Label(p, x, 900, bw, 64, n + "회 모집", 34, null, TextAnchor.MiddleCenter, true);
                Glyph(p, x + bw / 2 - 52, 990, 36, "crystal"); Ui.Label(p, x + bw / 2 - 24, 962, 160, 56, cost.ToString("N0"), 28, Meta.crystals >= cost ? Ui.Text : Ui.Bad);
            }
            PullButton(1130, 350, 1, Ui.Hex(0x3a4670)); PullButton(1500, 370, 10, Ui.Hex(0x8a4ab0));
        }

        void Draw(int n)
        {
            var r = Meta.Pull(Data, n, hubRng); if (r == null) return;
            Save(); HubLog("gacha", string.Join(" ", r.Select(x => x.who.grade + (x.isNew ? "*" : ""))), n); ShowHub("모집"); Reveal(r, 0);
        }

        /// <summary>한 명씩 크게 보여 준다. 화면을 누르면 다음으로 넘어간다.</summary>
        void Reveal(List<PullResult> l, int i)
        {
            if (i >= l.Count) { if (l.Count == 1) CloseOverlay(); else ShowPulls(l); return; }
            var r = l[i]; var tint = GradeTint[(int)r.who.grade];
            OverlayPanel("Popup Reveal");
            Ui.Button(overlay, -400, -400, 2720, 1880, "", () => Reveal(l, i + 1), Color.Lerp(Ui.Bg, tint, 0.16f)).name = "Reveal";
            for (int k = 0; k < (int)r.who.grade * 2 + 2; k++) Ui.Box(overlay, 900, -300, 120, 1700, new Color(tint.r, tint.g, tint.b, 0.07f), "Ray").rectTransform.localRotation = Quaternion.Euler(0, 0, k * 180f / ((int)r.who.grade * 2 + 2) + 15);
            var art = Ui.Rect(overlay, "Art", 460, 40, 1000, 1000);
            Ui.Disc(art, 500, 480, 760, new Color(tint.r, tint.g, tint.b, 0.18f));
            Figure.Trainer(art, 500, 1000, 900, Data.characters.IndexOf(r.who));
            StartCoroutine(PopIn(art));
            Ui.Label(overlay, 110, 700, 500, 90, GradeText(r.who.grade), 76, null, TextAnchor.MiddleLeft, true);
            Ui.Label(overlay, 110, 790, 700, 120, r.who.name.Substring(r.who.name.LastIndexOf(' ') + 1), 92, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(overlay, 115, 915, 700, 60, r.isNew ? Ui.Tag(Ui.Good, "새 캐릭터") : Ui.Tag(Seal, "승급 코인 +" + r.seals), 32);
            if (l.Count > 1) Ui.Button(overlay, 1660, 40, 220, 76, "건너뛰기", () => Reveal(l, l.Count), Glass, true, 26).name = "Skip reveal";
        }

        void ShowPulls(List<PullResult> l)
        {
            var r = Popup("모집 결과", 1500, 880);
            for (int i = 0; i < l.Count; i++)
            {
                var x = l[i];
                Bust(r, 50 + i % 5 * 284, 100 + i / 5 * 330, 264, 310, Data.characters.IndexOf(x.who), x.who.grade, x.who.name.Substring(x.who.name.LastIndexOf(' ') + 1), x.isNew ? Ui.Tag(Ui.Good, "NEW") : Ui.Tag(Seal, "인장 +" + x.seals), null);
            }
            Ui.Button(r, 550, 775, 400, 80, "확인", CloseOverlay, Ui.Primary, true, 30).name = "Pulls ok";
        }

        void ShowRates()
        {
            var r = Popup("모집 확률", 860, 780);
            for (int g = 3; g >= 1; g--) { float y = 100 + (3 - g) * 88; Ui.Round(r, 50, y, 760, 76, Ui.Panel); Ui.Label(r, 90, y, 300, 76, GradeText((Grade)g), 36, null, TextAnchor.MiddleLeft, true); Ui.Label(r, 470, y, 300, 76, G.gachaRate[g - 1] + "%", 34, null, TextAnchor.MiddleRight, true); }
            Ui.Label(r, 60, 385, 740, 360, "같은 등급 안에서는 확률이 모두 같다.\n\n10회 모집은 SR 이상 1명을 보장한다.\n" + G.pity + "회 동안 SSR이 없으면 다음은 SSR이다.\n\n이미 가진 캐릭터는 승급 인장으로 바뀐다.\n" + Ui.Tag(Ui.Dim, "R " + G.duplicateSeals[0] + "개     SR " + G.duplicateSeals[1] + "개     SSR " + G.duplicateSeals[2] + "개"), 26, null, TextAnchor.UpperLeft);
        }

        void ShowPool()
        {
            var l = Pool; var r = Popup("나오는 캐릭터", 1180, 880);
            for (int i = 0; i < l.Count && i < 6; i++)
            {
                var w = l[i];
                Bust(r, 60 + i % 3 * 365, 100 + i / 3 * 380, 335, 360, Data.characters.IndexOf(w), w.grade, w.name.Substring(w.name.LastIndexOf(' ') + 1), RateOf(w).ToString("0.0") + "%" + (Meta.characters.Exists(c => c.id == w.id) ? "   " + Ui.Tag(Ui.Good, "보유") : ""), null);
            }
        }

        // ---------- 퀘스트와 업적 ----------
        void QuestPage(Transform p)
        {
            Side(p, "quest", "일간", "주간", "업적");
            int v = View("quest"), row = 0; var t = Scroll(p, "quest", 350, 130, 1520, 920, (v < 2 ? 3 : Achievement.All.Count) * 168 + 5);
            void Row(string text, int have, int goal, bool got, List<(string, int)> prize, Action claim, string id)
            {
                float y = 8 + row++ * 168; bool done = have >= goal;
                Ui.Round(t, 10, y, 1500, 150, Glass); if (done && !got) Ui.Box(t, 10, y + 14, 8, 122, Ui.Gold);
                Ui.Label(t, 60, y + (goal > 1 ? 14 : 0), 640, goal > 1 ? 72 : 150, text, 31, got ? Ui.Dim : Ui.Text, TextAnchor.MiddleLeft, true);
                if (goal > 1)
                {
                    Ui.Box(t, 62, y + 100, 440, 12, Ui.Hex(0x0c0e14)); Ui.Box(t, 62, y + 100, 440 * Mathf.Clamp01(have / (float)goal), 12, done ? Ui.Good : Ui.Accent);
                    Ui.Label(t, 520, y + 80, 150, 50, have + " / " + goal, 23, Ui.Dim);
                }
                for (int i = 0; i < prize.Count; i++) Item(t, 940 + i * 122, y + 20, 110, prize[i].Item1, prize[i].Item2);
                Ui.Button(t, 1240, y + 32, 240, 86, got ? "완료" : done ? "받기" : "진행 중", claim, done && !got ? Ui.Hex(0xc8862a) : Ui.Panel, done && !got, 29).name = id;
            }
            if (v < 2)
            {
                int unlock = v == 0 ? G.unlockDaily : G.unlockWeekly;
                if (Meta.accountLevel < unlock) { Ui.Label(p, 360, 300, 1500, 300, "계정 레벨 " + unlock + "에 열린다", 36, Ui.Dim, TextAnchor.MiddleCenter); return; }
                var l = v == 0 ? Meta.daily : Meta.weekly;
                for (int i = 0; i < l.Count; i++)
                {
                    var q = l[i]; var (kind, count) = PrizeIcon(q);
                    Row(q.Text, q.progress, q.goal, q.claimed, new List<(string, int)> { ("crystal", v == 0 ? G.dailyCrystals : G.weeklyCrystals), (kind, count) }, () => { Meta.Claim(Data, q, hubRng); Save(); ShowHub("퀘스트", "보상을 받았다"); }, "Quest " + i);
                }
                Ui.Label(p, 360, 670, 1500, 50, (v == 0 ? "매일 " : "월요일 ") + G.refreshHour.ToString("00") + ":00에 새로 바뀐다", 23, Ui.Dim, TextAnchor.MiddleCenter);
                return;
            }
            var all = Achievement.All.OrderBy(a => Meta.CanClaim(a) ? 0 : Meta.achievements.Contains(a.id) ? 2 : 1).ToList();
            foreach (var a0 in all)
            {
                var a = a0; bool got = Meta.achievements.Contains(a.id);
                Row(a.text, got || Meta.CanClaim(a) ? 1 : 0, 1, got, new List<(string, int)> { ("crystal", a.crystals) }, () => { Meta.Claim(a); Save(); ShowHub("퀘스트", "크리스탈 +" + a.crystals); }, "Achievement " + a.id);
            }
        }

        (string, int) PrizeIcon(Quest q)
        {
            switch (q.prize)
            {
                case QuestPrize.Orbs: return ("orb", G.dailyOrbs);
                case QuestPrize.Mats: return ("m0", G.dailyMats);
                case QuestPrize.Notes: return ("notes", G.dailyNotes);
                case QuestPrize.Seal: return ("orb", G.dailyOrbs);
                case QuestPrize.RareMats: return ("m2", G.weeklyMats);
                default: return ("m" + Mats.Core, G.weeklyCores);
            }
        }
    }
}
