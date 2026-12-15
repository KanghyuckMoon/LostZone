using System.Linq;
using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>연회: 캐릭터를 초대해 선물을 준다. 친밀도와 인연은 여기서만 오른다. 음식은 재료로 만든다.</summary>
    public partial class GameRoot
    {
        static readonly string[] BanquetViews = { "선물", "요리", "상점", "이야기" };

        void BanquetPage(Transform p)
        {
            var t = Data.tuning.social;
            var guests = Meta.guests.Select(Meta.Owned).Where(c => c != null).ToList();

            // 왼쪽: 자리 두 개
            for (int i = 0; i < 2; i++)
            {
                float x = 40 + i * 540, y = 115;
                Ui.Round(p, x, y, 520, 640, Glass);
                if (i >= guests.Count) { Ui.Label(p, x, y, 520, 640, "빈 자리\n<size=22>아래에서 캐릭터를 초대한다</size>", 34, Ui.Dim, TextAnchor.MiddleCenter); continue; }
                var c = guests[i]; int lv = Relations.AffinityLevel(Data, c); var (have, need) = Relations.Progress(t.affinityExp, c.affinity);
                Bust(p, x + 20, y + 20, 480, 400, Look(c), GradeOf(c), ShortName(c), "", () => { Meta.ToggleGuest(c.id); Save(); ShowHub("연회", ShortName(c) + "을(를) 돌려보냈다"); }).name = "Seat " + i;
                Ui.Label(p, x + 25, y + 430, 470, 50, "친밀도 " + Ui.Tag(Ui.Hex(0xe07a9a), "Lv." + lv) + Ui.Tag(Ui.Dim, " / " + t.affinityExp.Length), 28, null, TextAnchor.MiddleLeft, true);
                Bar(p, x + 25, y + 485, 470, 14, have, need, Ui.Hex(0xe07a9a));
                Ui.Label(p, x + 25, y + 505, 470, 36, need > 0 ? have + " / " + need : "최고 레벨", 19, Ui.Dim);
                Ui.Label(p, x + 25, y + 545, 470, 80, "좋아하는 것  " + string.Join(", ", Relations.Liked(c.id).Select(id => Relations.Gift(id).name)), 21, null, TextAnchor.UpperLeft);
            }
            // 인연 쌍이 함께 앉으면 인연도 오른다
            if (guests.Count == 2)
            {
                bool pair = Relations.IsPair(guests[0].id, guests[1].id);
                var b = Meta.FindBond(guests[0].id, guests[1].id); int bl = Relations.BondLevel(Data, b);
                Ui.Round(p, 360, 690, 400, 56, pair ? Ui.Hex(0x2a4a6a) : Ui.Panel);
                Ui.Label(p, 360, 690, 400, 56, pair ? "인연 " + Ui.Tag(Ui.Accent, "Lv." + bl + " / " + t.bondExp.Length) + Ui.Tag(Ui.Dim, "  선물마다 인연 +") : Ui.Tag(Ui.Dim, "인연이 없는 사이"), 23, null, TextAnchor.MiddleCenter);
            }

            // 아래: 초대할 캐릭터
            int n = Meta.characters.Count; const float w = 150; var row = Scroll(p, "guests", 40, 775, 1070, 280, n * (w + 10) + 10, true);
            for (int i = 0; i < n; i++)
            {
                var c = Meta.characters[i]; bool on = Meta.guests.Contains(c.id);
                Bust(row, 5 + i * (w + 10), 5, w, 260, Look(c), GradeOf(c), ShortName(c), "친밀도 Lv." + Relations.AffinityLevel(Data, c), () => { Meta.ToggleGuest(c.id); Save(); ShowHub("연회"); }, on).name = "Guest " + i;
            }

            // 오른쪽: 선물, 요리, 상점, 이야기
            Ui.Round(p, 1130, 115, 750, 940, Glass);
            for (int i = 0; i < BanquetViews.Length; i++)
            {
                int k = i; bool on = View("banquet") == i;
                Ui.Button(p, 1145 + i * 182, 128, 172, 64, BanquetViews[i], () => { views["banquet"] = k; ShowHub("연회"); }, on ? Ui.Primary : Glass, true, 25).name = "Banquet " + i;
            }
            switch (View("banquet"))
            {
                case 1: CookView(p); break;
                case 2: GiftShopView(p); break;
                case 3: StoryView(p, guests); break;
                default: GiftView(p, guests); break;
            }
        }

        void GiftView(Transform p, System.Collections.Generic.List<CharacterState> guests)
        {
            var own = Relations.Gifts.Where(g => Meta.GiftCount(g.id) > 0).ToList();
            Ui.Label(p, 1160, 205, 700, 44, guests.Count == 0 ? Ui.Tag(Ui.Bad, "먼저 캐릭터를 초대한다") : "누르면 초대한 " + guests.Count + "명에게 하나를 낸다", 22, null);
            var t = Scroll(p, "gifts", 1150, 255, 715, 790, (own.Count + 3) / 4 * 205 + 10);
            for (int i = 0; i < own.Count; i++)
            {
                var g = own[i]; float x = 8 + i % 4 * 176, y = 5 + i / 4 * 205; bool liked = guests.Any(c => Relations.Likes(c.id, g.id));
                Ui.Button(t, x, y, 166, 195, "", () =>
                {
                    var got = Meta.Give(Data, g.id); if (got.Count == 0) return; Save();
                    ShowHub("연회", g.name + ": " + string.Join(", ", got.Select(q => ShortName(Meta.Owned(q.who)) + " +" + q.gain)));
                }, liked ? Ui.Hex(0x5a3a4a) : Ui.Panel, guests.Count > 0, 20).name = "Give " + g.id;
                Item(t, x + 33, y + 10, 100, "g" + g.id, Meta.GiftCount(g.id));
                Ui.Label(t, x + 5, y + 115, 156, 40, g.name, 19, null, TextAnchor.MiddleCenter, true);
                Ui.Label(t, x + 5, y + 152, 156, 36, (liked ? Ui.Tag(Ui.Hex(0xe07a9a), "♥ ") : "") + "친밀도 +" + g.value, 18, Ui.Dim, TextAnchor.MiddleCenter);
            }
            if (own.Count == 0) Ui.Label(p, 1150, 300, 715, 200, "선물이 없다\n<size=22>요리를 하거나 상점에서 산다. 전투에서도 가끔 얻는다.</size>", 30, Ui.Dim, TextAnchor.MiddleCenter);
        }

        void CookView(Transform p)
        {
            var foods = Relations.Gifts.Where(g => g.food).ToList();
            Ui.Label(p, 1160, 205, 700, 44, "재료와 골드로 음식을 만든다. 음식은 선물이 된다.", 21, Ui.Dim);
            var t = Scroll(p, "recipes", 1150, 255, 715, 790, foods.Count * 150 + 10);
            for (int i = 0; i < foods.Count; i++)
            {
                var g = foods[i]; float y = 5 + i * 150; bool can = Meta.CanCook(g);
                Ui.Round(t, 5, y, 700, 140, Ui.Panel);
                Item(t, 18, y + 18, 104, "g" + g.id, Meta.GiftCount(g.id));
                Ui.Label(t, 138, y + 8, 380, 40, "<b>" + g.name + "</b>  " + Ui.Tag(Ui.Dim, "<size=18>친밀도 +" + g.value + "</size>"), 23, null);
                Ui.Label(t, 138, y + 48, 390, 86, MatText(g.mats) + "\n" + Ui.Tag(Ui.Gold, "골드 " + g.gold), 18, null, TextAnchor.UpperLeft);
                Ui.Button(t, 545, y + 35, 145, 70, "요리", () => { if (Meta.Cook(g)) { Save(); ShowHub("연회", g.name + "을(를) 만들었다"); } }, Ui.Hex(0xb05a7a), can, 25).name = "Cook " + g.id;
            }
        }

        void GiftShopView(Transform p)
        {
            var items = Relations.Gifts.Where(g => !g.food).ToList();
            Ui.Label(p, 1160, 205, 700, 44, "골드로 선물을 산다", 21, Ui.Dim);
            for (int i = 0; i < items.Count; i++)
            {
                var g = items[i]; float y = 260 + i * 130; bool can = Meta.gold >= g.price;
                Ui.Round(p, 1155, y, 700, 118, Ui.Panel);
                Item(p, 1170, y + 12, 94, "g" + g.id, Meta.GiftCount(g.id));
                Ui.Label(p, 1280, y + 8, 400, 40, "<b>" + g.name + "</b>  " + Ui.Tag(Ui.Dim, "<size=18>친밀도 +" + g.value + "</size>"), 23, null);
                Ui.Label(p, 1280, y + 50, 400, 60, g.text, 18, Ui.Dim, TextAnchor.UpperLeft);
                Ui.Button(p, 1690, y + 24, 150, 70, Ui.Tag(Ui.Gold, g.price.ToString()), () => { if (Meta.BuyGift(g)) { Save(); ShowHub("연회", g.name + " 구매"); } }, Glass, can, 24).name = "Buy " + g.id;
            }
        }

        void StoryView(Transform p, System.Collections.Generic.List<CharacterState> guests)
        {
            var t = Data.tuning.social; float y = 215;
            if (guests.Count == 0) { Ui.Label(p, 1150, 300, 715, 200, "초대한 캐릭터의 이야기가 여기에 나온다", 26, Ui.Dim, TextAnchor.MiddleCenter); return; }
            foreach (var c in guests)
            {
                Ui.Label(p, 1160, y, 700, 44, ShortName(c) + "의 이야기", 25, null, TextAnchor.MiddleLeft, true); y += 50;
                int lv = Relations.AffinityLevel(Data, c); var st = Relations.Personal.TryGetValue(c.id, out var l) ? l : new string[0];
                for (int i = 0; i < st.Length && i < t.storyLevels.Length; i++)
                {
                    bool open = lv >= t.storyLevels[i]; var parts = st[i].Split('|');
                    Ui.Button(p, 1155 + i * 235, y, 225, 80, open ? parts[0] : Ui.Tag(Ui.Dim, "친밀도 Lv." + t.storyLevels[i]), () => ShowStory(parts[0], parts[1]), Ui.Panel, open, 19).name = "Story " + c.id + " " + i;
                }
                y += 100;
            }
            if (guests.Count == 2 && Relations.IsPair(guests[0].id, guests[1].id))
            {
                var a = guests[0]; var b = guests[1]; int bl = Relations.BondLevel(Data, Meta.FindBond(a.id, b.id)); var st = Relations.PairStory(a.id, b.id);
                Ui.Label(p, 1160, y, 700, 44, ShortName(a) + Wa(ShortName(a)) + " " + ShortName(b) + "의 인연", 25, null, TextAnchor.MiddleLeft, true); y += 50;
                for (int i = 0; i < st.Length && i < t.bondStoryLevels.Length; i++)
                {
                    bool open = bl >= t.bondStoryLevels[i]; string body = st[i], title = ShortName(a) + Wa(ShortName(a)) + " " + ShortName(b) + " " + (i + 1);
                    Ui.Button(p, 1155 + i * 235, y, 225, 80, open ? "인연 이야기 " + (i + 1) : Ui.Tag(Ui.Dim, "인연 Lv." + t.bondStoryLevels[i]), () => ShowStory(title, body), Ui.Panel, open, 19).name = "Bond story " + i;
                }
            }
        }
    }
}
