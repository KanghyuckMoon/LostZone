using System;
using System.Collections.Generic;
using System.Linq;

namespace LostZone.Core
{
    /// <summary>세이브 데이터: 판이 끝났을 때의 덱. 면제는 이 덱으로 자동 전투한다.</summary>
    [Serializable]
    public class SaveDeck
    {
        public string name = "";
        public int stage;
        public List<string> cards = new List<string>();
        public List<int> ups = new List<int>();
        public int value;
    }

    /// <summary>두 캐릭터의 인연. a, b는 캐릭터 id.</summary>
    [Serializable]
    public class Bond { public string a = "", b = ""; public int exp; }

    [Serializable]
    public class SocialTuning
    {
        /// <summary>숙련도 레벨 1~10에 필요한 누적 경험. 전투 승리 +1, 보스 +5.</summary>
        public int[] masteryExp = { 5, 12, 22, 35, 50, 70, 95, 125, 160, 200 };
        public int masteryPerWin = 1, masteryPerBoss = 5;
        /// <summary>숙련도 레벨마다 고유 카드 내구도 +1, masteryPowerEvery 레벨마다 고유 카드 위력 +1</summary>
        public int masteryDurability = 1, masteryPowerEvery = 3;
        /// <summary>친밀도 레벨 1~10에 필요한 누적 경험. 연회에서 선물을 줄 때만 오른다.</summary>
        public int[] affinityExp = { 10, 25, 45, 70, 100, 140, 190, 250, 320, 400 };
        public int affinityHp = 2, affinityDurEvery = 5;
        public int[] storyLevels = { 2, 5, 8 };
        /// <summary>인연 레벨 1~5에 필요한 누적 경험. 인연 쌍을 함께 초대해 선물하면 선물 값만큼 오른다.</summary>
        public int[] bondExp = { 20, 50, 90, 140, 200 };
        public int[] bondStoryLevels = { 1, 3, 5 };
        /// <summary>시작 덱에 넣으려면 필요한 인연 레벨(카드 성급 4, 5, 6). 그 캐릭터의 인연 중 가장 높은 레벨로 본다.</summary>
        public int[] deckBondLevel = { 1, 3, 5 };
        /// <summary>인연 상대의 고유 카드를 쓰게 되는 인연 레벨</summary>
        public int shareBondLevel = 1;
        /// <summary>좋아하는 선물은 친밀도가 이만큼(%) 오른다</summary>
        public int likedPct = 150;
        /// <summary>전투에서 선물이 떨어질 확률(%): 일반, 위험, 절망</summary>
        public int[] giftDrop = { 3, 8, 15 };
    }

    /// <summary>선물. 음식은 연회에서 재료로 만들고, 물건은 전투에서 얻거나 연회 상점에서 산다.</summary>
    public class GiftDef
    {
        public string id, name, text;
        public bool food;
        public int star, value, price;
        /// <summary>음식 레시피: 재료 id와 개수, 골드</summary>
        public int[] mats = new int[Mats.Count];
        public int gold;
    }

    public static class Relations
    {
        public static int Level(int[] table, int exp) { int l = 0; while (l < table.Length && exp >= table[l]) l++; return l; }
        public static int MasteryLevel(GameData d, CharacterState c) { return Level(d.tuning.social.masteryExp, c.mastery); }
        public static int AffinityLevel(GameData d, CharacterState c) { return Level(d.tuning.social.affinityExp, c.affinity); }
        public static int BondLevel(GameData d, Bond b) { return b == null ? 0 : Level(d.tuning.social.bondExp, b.exp); }
        /// <summary>다음 레벨까지 (지금 레벨 안에서 쌓은 양, 필요한 양). 최고 레벨이면 (0, 0).</summary>
        public static (int have, int need) Progress(int[] table, int exp)
        {
            int l = Level(table, exp); if (l >= table.Length) return (0, 0);
            int from = l == 0 ? 0 : table[l - 1]; return (exp - from, table[l] - from);
        }

        // ---------- 숙련도: 고유 카드 수치 ----------
        public static int MasteryDurability(GameData d, CharacterState c) { return MasteryLevel(d, c) * d.tuning.social.masteryDurability; }
        public static int MasteryPower(GameData d, CharacterState c) { return MasteryLevel(d, c) / Math.Max(1, d.tuning.social.masteryPowerEvery); }

        // ---------- 친밀도 ----------
        public static int AffinityHp(GameData d, CharacterState c) { return d.tuning.social.affinityHp * AffinityLevel(d, c); }
        public static int AffinityDurability(GameData d, CharacterState c) { return AffinityLevel(d, c) / Math.Max(1, d.tuning.social.affinityDurEvery); }

        // ---------- 인연 ----------
        public static readonly (string a, string b)[] Pairs =
        {
            ("H1", "H3"), ("H1", "H5"), ("H3", "H7"), ("H5", "H8"), ("H7", "H8"), // 폭력
            ("H2", "H6"), ("H2", "H9"), ("H4", "H6"), ("H4", "H9"), // 신앙
        };
        /// <summary>인연 상대 중 고유 카드를 함께 쓸 수 있는 캐릭터: 같은 사상이고 인연 레벨이 shareBondLevel 이상.</summary>
        public static List<string> SharedPartners(GameData d, MetaState m, CharacterState c)
        {
            if (m == null) return new List<string>();
            return Partners(c.id).Where(o => BondLevel(d, m.FindBond(c.id, o)) >= d.tuning.social.shareBondLevel && d.CharacterOr(o).creed == d.CharacterOr(c.id).creed).ToList();
        }
        public static bool IsPair(string a, string b) { return Pairs.Any(p => (p.a == a && p.b == b) || (p.a == b && p.b == a)); }
        public static IEnumerable<string> Partners(string id) { return Pairs.Where(p => p.a == id || p.b == id).Select(p => p.a == id ? p.b : p.a); }
        public static int TopBond(GameData d, MetaState m, CharacterState c) { return Partners(c.id).Select(o => BondLevel(d, m.FindBond(c.id, o))).DefaultIfEmpty(0).Max(); }
        /// <summary>시작 덱에 넣는 데 필요한 인연 레벨. 0이면 조건 없음.</summary>
        public static int DeckBondNeed(GameData d, CardDef card)
        {
            var t = d.tuning.social.deckBondLevel; int i = card.star - 4;
            return i < 0 ? 0 : t[Math.Min(i, t.Length - 1)];
        }
        public static bool DeckUnlocked(GameData d, MetaState m, CharacterState c, CardDef card) { return TopBond(d, m, c) >= DeckBondNeed(d, card); }

        // ---------- 선물과 음식 ----------
        static GiftDef Item(string id, string name, int star, int value, int price, string text) { return new GiftDef { id = id, name = name, star = star, value = value, price = price, text = text }; }
        static GiftDef Food(string id, string name, int star, int value, int gold, string text, params (int mat, int n)[] cost)
        {
            var g = new GiftDef { id = id, name = name, star = star, value = value, gold = gold, text = text, food = true };
            foreach (var (m, n) in cost) g.mats[m] += n;
            return g;
        }
        static int Beast(int g) { return Mats.Id(MatLine.Beast, g); }
        static int Fabric(int g) { return Mats.Id(MatLine.Fabric, g); }
        public static readonly List<GiftDef> Gifts = new List<GiftDef>
        {
            Item("G01", "낡은 오르골", 1, 10, 60, "태엽을 감으면 끊어질 듯한 노래가 나온다"),
            Item("G02", "손질한 빗", 1, 10, 60, "야수의 털을 고르는 빗"),
            Item("G03", "야수 장난감", 2, 18, 140, "질긴 가죽을 꼬아 만든 공"),
            Item("G04", "은빛 목걸이", 2, 18, 140, "폐허에서 주운 작은 펜던트"),
            Item("G05", "오래된 지도", 3, 30, 300, "무너지기 전 도시의 지도"),
            Item("G06", "별빛 랜턴", 3, 30, 300, "꺼지지 않는 심층의 불빛"),
            Food("F01", "육포", 1, 10, 10, "질긴 가죽을 말려 만든 간식", (Beast(0), 3)),
            Food("F02", "힘줄 스튜", 2, 18, 20, "오래 끓여 부드러운 스튜", (Beast(1), 2), (Beast(0), 2)),
            Food("F03", "주먹밥 꾸러미", 1, 12, 15, "천에 싸서 들고 다니는 도시락", (Beast(0), 2), (Fabric(0), 1)),
            Food("F04", "송곳니 뼈 국물", 3, 26, 30, "뼈를 우려낸 진한 국물", (Beast(2), 2), (Beast(1), 1)),
            Food("F05", "모둠 꼬치", 3, 28, 30, "여러 고기를 번갈아 꿴 꼬치", (Beast(0), 2), (Beast(1), 1), (Beast(2), 1)),
            Food("F06", "변이 심장 구이", 4, 38, 40, "한 입이면 기운이 솟는다", (Beast(3), 1), (Beast(1), 2)),
            Food("F07", "심층 만찬", 5, 55, 60, "연회의 주인공이 되는 요리", (Beast(3), 2), (Mats.Core, 1)),
        };
        public static GiftDef Gift(string id) { return Gifts.Find(g => g.id == id); }
        public static int GiftIndex(string id) { return Gifts.FindIndex(g => g.id == id); }
        /// <summary>캐릭터마다 좋아하는 선물</summary>
        static readonly Dictionary<string, string[]> likes = new Dictionary<string, string[]>
        {
            { "H1", new[] { "G05", "F03" } }, { "H2", new[] { "F02", "G03" } }, { "H3", new[] { "F05", "G06" } },
            { "H4", new[] { "G01", "F04" } }, { "H5", new[] { "G05", "G04" } }, { "H6", new[] { "G04", "F01" } },
            { "H7", new[] { "F06", "G02" } }, { "H8", new[] { "G03", "G01" } }, { "H9", new[] { "G06", "F07" } },
        };
        public static bool Likes(string who, string gift) { return likes.TryGetValue(who, out var l) && l.Contains(gift); }
        public static IEnumerable<string> Liked(string who) { return likes.TryGetValue(who, out var l) ? l : new string[0]; }
        /// <summary>그 캐릭터가 이 선물로 얻는 친밀도</summary>
        public static int GiftValue(GameData d, string who, GiftDef g) { return Likes(who, g.id) ? g.value * d.tuning.social.likedPct / 100 : g.value; }

        // ---------- 스토리 ----------
        public static readonly Dictionary<string, string[]> Personal = new Dictionary<string, string[]>
        {
            { "H1", new[] {
                "첫 번째 야수|아린이 처음 길들인 것은 폐허 외곽에서 떨던 새끼 늑대였다. 그날 이후 아린은 어느 한쪽으로 치우치지 않는 법을 배웠다고 말한다.",
                "균형의 이유|공격만 하면 무리가 지치고, 버티기만 하면 길이 막힌다. 아린은 지도를 펼칠 때마다 그 둘 사이의 선을 다시 긋는다.",
                "돌아갈 곳|아린은 거점의 불빛을 볼 때마다 걸음을 늦춘다. 모두가 돌아왔는지 세어 보기 전에는 안으로 들어가지 않는다." } },
            { "H2", new[] {
                "벽이 되는 법|도윤은 어릴 적 무너진 방벽 아래에서 하룻밤을 버텼다. 그때 곁을 지킨 큰 개가 그의 첫 파트너였다.",
                "흉터 세기|도윤의 팔에는 흉터가 많다. 그는 흉터마다 지켜 낸 이름을 붙여 두었다.",
                "물러서지 않는 이유|도윤은 맨 앞에 서는 것이 용기라고 생각하지 않는다. 뒤에 선 사람이 앞을 보지 않아도 되게 하는 것이 자기 일이라고 말한다." } },
            { "H3", new[] {
                "바람을 쫓는 아이|세라는 시가지 지붕 위를 뛰어다니며 자랐다. 가장 빠른 야수를 고른 것도 그 시절의 버릇이다.",
                "멈추면 진다|세라는 쉬는 날에도 몸을 가만두지 못한다. 멈춰 있으면 어둠이 따라잡는다는 오래된 꿈 때문이다.",
                "한 번 더|세라는 상처가 나도 웃는다. 다음엔 더 빨리 끝내면 된다고, 그렇게 스스로에게 말한다." } },
            { "H4", new[] {
                "노래하는 조련사|하율의 함성은 원래 자장가였다. 아픈 야수를 재우려고 부르던 노래가 이제 무리를 일으켜 세운다.",
                "약초 주머니|하율의 허리에는 늘 낡은 주머니가 매달려 있다. 안에는 약초와, 떠난 이들의 이름을 적은 쪽지가 들어 있다.",
                "끝까지 곁에|하율은 회복이 늦는 야수를 두고 가지 않는다. 그 때문에 늘 가장 늦게 거점에 돌아온다." } },
            { "H5", new[] {
                "남는 것들|진우는 쓰러진 야수가 남긴 것을 모은다. 발톱, 털, 울음소리. 그는 그것들이 다음 싸움을 돕는다고 믿는다.",
                "기록하는 손|진우의 수첩에는 모든 전투의 끝이 적혀 있다. 이긴 싸움보다 잃은 것의 목록이 더 길다.",
                "메아리|진우는 조용한 밤이면 폐허에 대고 이름을 부른다. 돌아오는 메아리가 대답이라고 생각한다." } },
            { "H6", new[] {
                "첫 번째 방패|소희가 처음 든 방패는 냄비 뚜껑이었다. 그걸로 막아 낸 돌멩이 하나가 동생을 지켰다.",
                "먼저 맞는 사람|소희는 첫 공격을 막는 데에만 집중한다. 처음만 견디면 무리가 반드시 반격한다는 걸 알기 때문이다.",
                "두려움에 대하여|소희도 무섭다. 다만 방패를 드는 순간만큼은 손이 떨리지 않는다고 한다." } },
            { "H7", new[] {
                "사냥꾼의 아들|태오는 사냥꾼이던 아버지에게서 발자국 읽는 법을 배웠다. 폐허의 짐승들도 결국 흔적을 남긴다.",
                "무리의 열기|태오의 야수들은 적을 쓰러뜨릴 때마다 사나워진다. 태오는 그 흥분을 다루는 법을 오래 연습했다.",
                "놓친 사냥감|태오가 단 한 번 놓친 짐승이 있다. 그는 아직도 심층 어딘가에서 그 울음을 듣는다고 말한다." } },
            { "H8", new[] {
                "울음이 멈추지 않는 무리|이레의 야수들은 쉴 새 없이 운다. 처음엔 다들 꺼렸지만, 그 울음이 무리를 깨운다는 걸 곧 알게 되었다.",
                "부서지기 쉬운|이레의 무리는 오래 버티지 못한다. 그래서 이레는 짧고 크게 싸우는 법만 익혔다.",
                "조용한 밤|이레는 거점에서만큼은 야수들을 재운다. 아무도 울지 않는 밤이 이레에게는 가장 귀하다." } },
            { "H9", new[] {
                "다시 일어나는 것|라온의 야수들은 쓰러져도 다시 일어난다. 라온은 그것이 특별한 힘이 아니라 약속이라고 부른다.",
                "오래된 상처|라온은 심층에서 한 번 길을 잃은 적이 있다. 돌아왔을 때 곁에는 살아남은 야수 한 마리뿐이었다.",
                "불멸의 뜻|라온은 죽지 않는 것보다 포기하지 않는 것이 어렵다고 말한다. 그래서 끝까지 무리를 부른다." } },
        };

        public static readonly Dictionary<string, string[]> PairStories = new Dictionary<string, string[]>
        {
            { "H1H5", new[] { "진우는 쓰러진 야수의 마지막 울음을 수첩에 적는다. 아린은 처음에 그 수첩을 불길하다고 여겼다.", "아린이 이름 없이 잃은 늑대의 기록을 진우의 수첩에서 찾았다. 그날 아린은 수첩을 다시 보았다.", "이제 둘은 전투가 끝나면 함께 울음의 수를 센다. 하나도 빠뜨리지 않기 위해서다." } },
            { "H1H3", new[] { "세라는 아린의 신중함이 답답하다고 투덜댄다. 아린은 세라가 너무 빨리 달려 나간다고 걱정한다.", "둘은 내기를 했다. 세라가 먼저 출구를 찾으면 아린이 저녁을 산다. 아린은 아직 한 번도 이기지 못했다.", "세라가 길을 잃었을 때 세라를 찾은 것은 아린이 남긴 표식이었다. 그 뒤로 세라는 갈림길마다 아린의 표식을 찾는다." } },
            { "H2H6", new[] { "방패를 든 둘은 처음에 서로 앞에 서려고 했다. 결국 도윤이 몸을, 소희가 첫 공격을 맡기로 했다.", "소희는 도윤의 흉터 이야기를 모두 들었다. 그 가운데 몇 개는 소희를 지키다 생긴 것이다.", "이제 둘은 서로의 등 뒤를 맡긴다. 앞만 보는 방패가 둘이면 뒤가 빌 일이 없다." } },
            { "H3H7", new[] { "세라와 태오는 같은 사냥감을 두고 자주 부딪친다. 누가 먼저 잡았는지는 늘 애매하다.", "태오는 세라에게 발자국 읽는 법을, 세라는 태오에게 지붕 위의 길을 알려 주었다.", "둘이 함께 나서는 날이면 폐허의 짐승들이 먼저 숨는다는 소문이 돌았다." } },
            { "H4H6", new[] { "소희가 막고 하율이 치료한다. 둘이 함께면 무리가 쉽게 무너지지 않는다.", "하율은 소희의 방패에 작은 약초 주머니를 매어 주었다. 소희는 그것을 부적처럼 여긴다.", "소희가 처음으로 겁이 난다고 털어놓은 사람은 하율이었다. 하율은 노래로 대답했다." } },
            { "H4H9", new[] { "라온의 야수들은 다시 일어나지만 상처는 남는다. 하율은 그 상처를 돌보는 일을 자청했다.", "라온은 하율의 노래를 들으면 심층에서 길을 잃었던 밤이 덜 생각난다고 했다.", "하율은 라온에게 포기하지 않는 법을, 라온은 하율에게 놓아주는 법을 배웠다." } },
            { "H5H8", new[] { "이레의 야수들이 쓰러지면 진우가 그 흔적을 모은다. 이레는 처음에 그게 불쾌했다.", "진우의 수첩에 이레의 무리 이름이 하나씩 늘어 갔다. 이레는 그걸 보고 조금 울었다.", "이제 이레는 싸움이 끝나면 진우에게 먼저 간다. 오늘 잃은 이름을 함께 적기 위해서다." } },
            { "H2H9", new[] { "도윤은 앞에서 맞고 라온은 쓰러져도 일어난다. 둘은 누가 더 오래 버티는지 내기를 했다.", "내기는 끝나지 않았다. 라온이 일어날 때마다 도윤이 그 앞을 막아 섰기 때문이다.", "둘은 이제 같은 기도를 외운다. 먼저 쓰러지는 쪽이 없도록, 끝까지 서 있도록." } },
            { "H7H8", new[] { "태오의 사나운 무리와 이레의 시끄러운 무리는 처음 만났을 때 크게 싸웠다.", "이레의 울음이 태오의 무리를 깨우고, 태오의 사냥이 이레의 무리를 지킨다. 둘은 생각보다 잘 맞았다.", "태오는 놓친 사냥감 이야기를 이레에게만 했다. 이레는 그 울음을 함께 찾아 주겠다고 했다." } },
        };
        public static string[] PairStory(string a, string b) { return PairStories.TryGetValue(string.CompareOrdinal(a, b) < 0 ? a + b : b + a, out var s) ? s : new string[0]; }
    }
}
