using System;
using System.Collections;
using System.IO;
using System.Linq;
using LostZone.Core;
using LostZone.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

/// <summary>실제 버튼을 눌러 출전부터 결과 화면까지 진행한다. LOSTZONE_SHOTS가 있으면 화면을 PNG로 남긴다.</summary>
public class SmokeTest
{
    GameRoot g;
    string shots, dir;
    static RenderTexture shotRt;
    int altars, shops, bought, upgraded, rerolled, sold, ults;
    static long fake = 1_900_000_000;
    readonly System.Collections.Generic.HashSet<string> taken = new System.Collections.Generic.HashSet<string>();

    [UnitySetUp] public IEnumerator Setup()
    {
        shots = Environment.GetEnvironmentVariable("LOSTZONE_SHOTS");
        dir = Path.Combine(Application.temporaryCachePath, "LostZoneSmoke");
        if (Directory.Exists(dir)) Directory.Delete(dir, true);
        GameRoot.SaveDir = dir; MetaState.Clock = () => fake;
        Ui.Baking = Environment.GetEnvironmentVariable("LOSTZONE_BAKE") == "1";
        if (Ui.Baking) g = new GameObject("LostZone").AddComponent<GameRoot>(); // 굽기: 빈 화면에서 새로 그린다
        else
        {
            // 실제 게임처럼 Boot 씬에서 시작해 Hub, Battle 씬에 배치된 화면 틀을 다시 쓰며 진행한다.
            yield return BootScene();
        }
        yield return null;
    }
    IEnumerator BootScene()
    {
        yield return SceneManager.LoadSceneAsync(GameRoot.BootScene);
        g = UnityEngine.Object.FindAnyObjectByType<GameRoot>();
        for (float t = Time.realtimeSinceStartup; !g.Ready && Time.realtimeSinceStartup - t < 60;) yield return null;
        Assert.IsTrue(g.Ready, "Boot 씬이 Hub, Battle 씬을 불러 로비를 그려야 한다");
        Assert.AreEqual(GameRoot.HubScene, g.Canvas.gameObject.scene.name, "로비는 Hub 씬에 그린다");
    }
    /// <summary>LOSTZONE_BAKE=1이면 이 테스트가 그린 화면 틀을 Art/Screens 프리팹으로 굽는다.</summary>
    static void Bake(GameRoot root)
    {
        if (!Ui.Baking || root == null) return;
        var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("LostZone.EditorTools.ScreenBaker")).FirstOrDefault(x => x != null);
        Assert.IsNotNull(t, "ScreenBaker가 없다");
        t.GetMethod("Save").Invoke(null, new object[] { root });
    }
    [TearDown] public void Down() { Bake(g); Ui.Baking = false; MetaState.Clock = () => DateTimeOffset.UtcNow.ToUnixTimeSeconds(); GameRoot.SaveDir = null; GameRoot.ForcedSeed = null; Time.timeScale = 1; UnityEngine.Object.Destroy(g.gameObject); }

    Button Find(string text) { return g.Canvas.GetComponentsInChildren<Button>().FirstOrDefault(b => b.interactable && b.GetComponentsInChildren<Text>().Any(t => t.text.Contains(text))); }
    void Press(string text) { var b = Find(text); Assert.IsNotNull(b, g.Screen + " 화면에 버튼이 없음: " + text); b.onClick.Invoke(); }

    IEnumerator Shot(string name)
    {
        if (string.IsNullOrEmpty(shots) || !taken.Add(name)) yield break;
        var cam = g.Canvas.worldCamera;
        if (cam.targetTexture == null) cam.targetTexture = shotRt ?? (shotRt = new RenderTexture(1920, 1080, 24)); // Hub, Battle 씬은 카메라가 따로 있다
        var rt = cam.targetTexture; yield return null;
        cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply();
        RenderTexture.active = null;
        Directory.CreateDirectory(shots); File.WriteAllBytes(Path.Combine(shots, name + ".png"), t.EncodeToPNG());
    }

    [UnityTest] public IEnumerator 성소_로비를_다시_열어도_버튼과_장식이_유지된다()
    {
        if (Ui.Baking) Assert.Ignore("화면을 저장할 때는 실행하지 않는다");
        foreach (string key in new[] { "Hall", "Ruins", "Trainers", "Arin", "Departure", "Panel", "CardCommon", "CardUnique", "ButtonSelected" })
            Assert.IsNotNull(Ui.S.Find(key), key);
        for (int i = 0; i < 2; i++)
        {
            yield return null;
            var lobby = g.ScreenLayer.Find("Hub 로비");
            Assert.AreEqual(1, lobby.GetComponentsInChildren<Image>().Count(x => x.sprite == Ui.S.Find("Departure")));
            Assert.AreEqual(6, lobby.GetComponentsInChildren<Image>().Count(x => x.sprite == Ui.S.Find("Active")));
            var buttons = lobby.GetComponentsInChildren<Button>();
            Assert.AreEqual(7, buttons.Count(b => b.name.StartsWith("Dock ")));
            foreach (var b in buttons.Where(b => b.name.StartsWith("Dock ")))
            {
                if (b.name != "Dock 출전")
                {
                    Assert.AreEqual(0f, b.colors.normalColor.a, b.name);
                    Assert.AreEqual(0f, b.colors.selectedColor.a, b.name);
                    Assert.Greater(b.colors.highlightedColor.a, 0f, b.name);
                }
                var cam = g.Canvas.worldCamera;
                var point = RectTransformUtility.WorldToScreenPoint(cam, b.transform.position);
                var hits = new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
                Assert.IsNotEmpty(hits, b.name);
                Assert.AreEqual(b.gameObject, ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject), b.name);
            }
            Name("Shortcut 상점");
            Assert.AreEqual("상점", g.Tab);
            Name("Home");
        }
    }

    [UnityTest, Timeout(600000)] public IEnumerator 여러_판을_버튼만으로_끝까지_진행한다()
    {
        Time.timeScale = 20;
        if (!string.IsNullOrEmpty(shots)) { g.Canvas.worldCamera.targetTexture = shotRt = new RenderTexture(1920, 1080, 24);
            foreach (var f in UnityEngine.Object.FindObjectsByType<SceneFrame>(FindObjectsInactive.Include, FindObjectsSortMode.None)) f.cam.targetTexture = shotRt; /* Battle 씬 카메라도 같은 크기로 */ yield return null; yield return null; g.ShowHub(); }
        yield return Shot("hub");
        Go("캐릭터"); Name("Portrait 0"); yield return Shot("char_info"); Name("View 2");
        Name("Slot 1"); yield return Shot("gear_pick"); Name("Wear 0"); Name("Slot 3"); Name("Wear 0"); yield return Shot("char_gear"); Name("Lock 1"); Assert.AreEqual(2, g.Meta.characters[0].lockedSlot); yield return Shot("char_lock");
        Assert.AreEqual(2, g.Meta.characters[0].equipped.Count(e => e != ""));
        Name("Home"); Name("Menu"); yield return Shot("menu"); Name("Rules"); yield return Shot("rules"); Press("닫기");
        // 시작 크리스탈로 바로 10회 모집
        Go("모집"); yield return Shot("gacha"); Name("Rates"); yield return Shot("gacha_rates"); Name("Close"); Name("Pool"); yield return Shot("gacha_pool"); Name("Close");
        Name("Pull 10"); yield return null; yield return Shot("gacha_reveal"); Name("Reveal"); Name("Reveal"); Name("Skip reveal"); yield return Shot("gacha_result"); Name("Pulls ok"); Assert.Greater(g.Meta.characters.Count, 3); Assert.AreEqual(0, g.Meta.crystals);
        Go("퀘스트"); yield return Shot("quest_locked"); Go("거점"); yield return Shot("base_locked"); Go("캐릭터"); yield return Shot("roster");
        int escapes = 0, deaths = 0, emergency = 0; shops = bought = upgraded = rerolled = sold = 0;
        for (int run = 0; run < 12; run++)
        {
            GameRoot.ForcedSeed = run; fake += 2 * 3600; // 출전 사이에 현실 시간 두 시간
            int ready = g.Meta.characters.FindIndex(c => g.Meta.orbs > 0 && g.Meta.orbs >= g.Meta.OrbsToNext(g.Data, c));
            if (ready >= 0) { Go("캐릭터"); Name("Portrait " + ready); Name("View 1"); yield return Shot("char_level"); int lv = g.Meta.characters[ready].level; Name("Level up"); Assert.Greater(g.Meta.characters[ready].level, lv); }
            Go("출전"); yield return Shot("stages"); Name("Stage 0"); Name("Prepare");
            for (int i = 0; i < g.Meta.characters.Count && Find("출전 개시") == null; i++) Name("Portrait " + i);
            yield return Shot("squad"); Press("출전 개시");
            if (run == 8)
            {
                // AUTO: 버튼 하나로 지도와 전투를 끝까지 진행한다.
                Name("Auto"); yield return Shot("auto_map");
                for (float t = 0; g.Screen != "Result" && t < 3000; t += Time.deltaTime) { if (g.Screen == "Battle" && !taken.Contains("auto_battle")) yield return Shot("auto_battle"); yield return null; }
                Assert.AreEqual("Result", g.Screen, "AUTO가 끝나지 않음");
                yield return Shot("result_auto"); if (g.Run.Hp > 0) escapes++; else deaths++; Press("거점으로"); yield return null; continue;
            }
            // 3판 중 1판은 개구멍을 노리고, 1판은 덱을 키워 보스까지 가고, 나머지는 그대로 싸운다.
            for (int step = 0; g.Screen != "Result"; step += g.Screen == "Battle" ? 0 : 1)
            {
                if (run % 3 == 1 && g.Screen == "Map") foreach (var c in g.Run.AllCards.Where(c => c.permPower < 30)) { c.permPower += 30; c.permDurability += 60; }
                Assert.Less(step, 2000, "진행이 멈춤: " + g.Screen);
                yield return Step(run, step);
            }
            bool em = g.Canvas.GetComponentsInChildren<Text>().Any(t => t.text == "긴급 탈출했다"); if (em) emergency++;
            yield return Shot(em ? "result_emergency" : g.Run.Hp > 0 ? (run % 3 == 1 ? "result_boss" : "result_escape") : "result_death");
            if (em) { } else if (g.Run.Hp > 0) escapes++; else deaths++;
            if (Has("Store save") && g.Meta.SaveOf(g.Run.character, g.Run.stage) == null) { var who = g.Run.character; Name("Store save"); yield return Shot("store_save"); Assert.IsNotNull(g.Meta.SaveOf(who, 0)); }
            else Assert.IsTrue(!Has("Store save") || g.Meta.Cleared(g.Run.stage), "보스를 잡지 않았는데 세이브 데이터 저장이 보임");
            Press("거점으로");
            yield return null;
            
            if (run == 6)
            {
                Go("거점", "제작"); yield return Shot("craft_early"); Go("거점", "연구소"); yield return Shot("lab_early");
                Debugs(0); Press("모든 재료"); Press("연구 자료 +30"); Press("낮은 랭크"); Debugs(1); if (g.Meta.Researching) Press("연구 바로");
                var b = g.Meta.blueprints.OrderBy(x => g.Data.Equip(x).star).First(x => g.Meta.CanResearch(g.Data, x));
                Go("거점", "연구소"); yield return Shot("lab"); Name("Research " + b); yield return Shot("lab_study"); Name("Study"); Assert.IsTrue(g.Meta.Researching); yield return Shot("lab_busy");
                Debugs(1); yield return Shot("debug_time"); Press("연구 바로"); Assert.Contains(b, g.Meta.known);
                Go("거점", "제작"); Name("Side " + (g.Data.Equip(b).star - 1)); Name("Recipe " + b); yield return Shot("craft");
                int have = g.Meta.stash.Count; Name("Craft"); Assert.AreEqual(have, g.Meta.stash.Count); Assert.AreEqual(1, g.Meta.craftJobs.Count); yield return Shot("craft_busy");
                Name("Skip craft 0"); Assert.AreEqual(have + 1, g.Meta.stash.Count);
                Go("거점", "창고"); yield return Shot("store"); Name("Mat 2"); yield return Shot("store_mat"); int low = g.Meta.mats[1]; Name("Recycle"); Assert.AreEqual(low + 3, g.Meta.mats[1]);
                // 거점 본부: 거점을 올려야 다른 시설을 올린다
                g.Meta.accountLevel = Mathf.Max(g.Meta.accountLevel, 6); g.Meta.gold += 3000; Debugs(0); Press("모든 재료");
                Go("거점", "본부"); yield return Shot("hq"); Name("Facility 1"); Assert.IsFalse(g.Meta.CanBuild(g.Data, Facility.Lab)); Name("Close");
                Name("Facility 0"); yield return Shot("build"); Name("Build"); Assert.AreEqual(2, g.Meta.Level(Facility.Base));
                Go("거점", "연구소"); Name("Upgrade"); Name("Build"); Assert.AreEqual(2, g.Meta.Level(Facility.Lab)); yield return Shot("lab_facility");
                yield return Growth();
            }
        }
        // 면제: 보스를 잡은 1-1을 들어가지 않고 끝낸다. 노력이 없으면 출전도 면제도 못 한다.
        Assert.IsTrue(g.Meta.Cleared(0)); fake += 24 * 3600;
        Assert.IsTrue(g.Meta.characters.Any(c => g.Meta.SaveOf(c, 0) != null), "세이브 데이터가 저장되지 않음");
        Go("출전"); Name("Stage 0"); yield return Shot("stage_select"); int before = g.Meta.stageBoss[0], effort = g.Meta.effort;
        Name("Sweep"); yield return Shot("sweep_pick"); Name("Sweep 0"); Assert.AreEqual("Result", g.Screen); yield return Shot("result_sweep"); Assert.AreEqual(before + 1, g.Meta.stageBoss[0]); Assert.AreEqual(effort - 1, g.Meta.effort); Assert.IsFalse(Has("Store save")); Press("거점으로");
        g.Meta.effort = 0; g.Meta.crystals += 100; Go("출전"); Name("Stage 0"); Name("Prepare"); yield return Shot("squad_no_effort"); Assert.IsNull(Find("출전 개시"));
        Name("Refill common"); Assert.AreEqual(g.Data.tuning.growth.commonEffortMax, g.Meta.effort); Assert.IsNotNull(Find("출전 개시"));
        Go("출전"); Name("Chapter 1"); yield return Shot("stage_chapter2"); Name("Home");
        Debug.Log("스모크 결과: 탈출 " + escapes + ", 사망 " + deaths);
        Assert.Greater(altars, 0); Assert.AreEqual(12 - emergency + 1, g.Meta.escapes + g.Meta.deaths); // 면제 1번은 탈출로 센다 Assert.AreEqual(1, emergency);
        Debug.Log("필살기 " + ults + "번, 카드 상점 " + shops + "번, 구매 " + bought + ", 등급 올림 " + upgraded + ", 다시 뽑기 " + rerolled + ", 판매 " + sold);
        Assert.Greater(shops, 3); Assert.Greater(ults, 0); Assert.Greater(bought, 0); Assert.Greater(upgraded, 0); Assert.Greater(rerolled, 0); Assert.Greater(sold, 0);
        Assert.Greater(escapes, 0); Assert.Greater(g.Meta.bossKills, 0); Assert.Greater(g.Meta.unlockedStage, 0);
        Debug.Log("보스 처치 " + g.Meta.bossKills + ", 개구멍 " + (g.Meta.escapes - g.Meta.bossKills));
        Assert.Greater(g.Meta.gold, 0); Assert.IsTrue(File.ReadAllText(Path.Combine(dir, "lostzone_hublog.csv")).Contains("test_payment"));
        Assert.IsTrue(File.Exists(Path.Combine(dir, "lostzone_save.json")));
        Assert.Greater(File.ReadAllLines(Path.Combine(dir, "lostzone_playlog.csv")).Length, 12);
    }

    /// <summary>상점, 충전, 모집, 승급, 시작 덱, 개조, 퀘스트를 버튼으로 한 번씩 쓴다.</summary>
    IEnumerator Growth()
    {
        // 장비 랭크업: 1랭크 6칸을 채우면 2랭크로 올라가고 낀 장비는 사라진다.
        Go("캐릭터"); Name("Portrait 0"); Debugs(0); Press("지금 랭크 장비 한 벌"); Go("캐릭터"); Name("Portrait 0"); Name("View 2");
        for (int i = 0; i < 6; i++) { Name("Slot " + i); Name("Wear 0"); }
        yield return Shot("gear_full"); Name("Gear up"); yield return Shot("gear_up"); Name("Gear up go"); Assert.AreEqual(2, g.Meta.characters[0].gearRank); Assert.IsTrue(g.Meta.characters[0].equipped.All(e => e == ""));
        yield return Shot("gear_rank2");
        Debugs(0); yield return Shot("debug"); while (g.Meta.accountLevel < 6) Press("계정 레벨 +1"); Press("골드 +300"); Press("승급 코인 +5"); Press("모든 카드 수집");
        Go("상점"); yield return Shot("shop_gold"); int total = Mats.Total(g.Meta.mats); Name("Goods 0"); Name("Buy"); Assert.AreEqual(total + 1, Mats.Total(g.Meta.mats)); Name("Goods 0"); Name("Max"); yield return Shot("shop_buy"); Name("Buy"); Assert.AreEqual(0, g.Meta.shop[0].left);
        Name("Side 1"); Name("Pack grade 1"); yield return Shot("shop_pack"); Name("Pack grade 0");
        int cr = g.Meta.crystals; Name("Side 2"); yield return Shot("shop_charge"); Name("Pay 2"); yield return Shot("pay"); Assert.AreEqual(cr, g.Meta.crystals); Name("Pay confirm"); Assert.AreEqual(cr + 5000, g.Meta.crystals);
        Name("Side 1"); total = Mats.Total(g.Meta.mats); Name("Pack 0"); Name("Buy"); Assert.AreEqual(total + 10, Mats.Total(g.Meta.mats));
        Go("모집"); for (int i = 0; i < 3; i++) { Name("Pull 10"); Name("Skip reveal"); Name("Pulls ok"); } Name("Pull 1"); Name("Reveal"); Name("Banner next"); yield return Shot("gacha_later");
        // 아홉 명이 모두 있을 때의 화면
        foreach (var w in g.Data.characters) if (!g.Meta.characters.Exists(c => c.id == w.id)) g.Meta.characters.Add(new CharacterState { id = w.id, name = w.name });
        Go("캐릭터"); yield return Shot("roster_full"); Name("Portrait 1"); Name("View 4"); yield return Shot("char_cards"); g.Meta.characters[1].rank = 9; Name("View 5"); yield return Shot("char_rank"); Name("Rank up"); Assert.AreEqual(10, g.Meta.characters[1].rank); Name("View 6"); yield return Shot("char_awaken");
        var c1 = g.Meta.characters[1]; c1.mastery = 70; Name("View 7"); yield return Shot("char_mastery");
        // 연회: 같은 사상의 인연 쌍(아린, 세라)을 초대해 선물을 주고, 요리하고, 산다.
        int pi = g.Meta.characters.FindIndex(c => c.id == "H3"); c1 = g.Meta.characters[pi];
        Debugs(0); Press("선물 모두 +2"); Press("모든 재료 +10"); Press("골드 +300"); Go("연회");
        string a0 = g.Meta.characters[0].id, a1 = c1.id; Assert.IsTrue(Relations.IsPair(a0, a1));
        Name("Guest 0"); Name("Guest " + pi); int aff = c1.affinity; Name("Give G05"); Assert.Greater(c1.affinity, aff); Assert.Greater(g.Meta.FindBond(a0, a1).exp, 0); yield return Shot("banquet");
        Name("Banquet 1"); int food = g.Meta.GiftCount("F01"); Name("Cook F01"); Assert.AreEqual(food + 1, g.Meta.GiftCount("F01")); yield return Shot("banquet_cook");
        Name("Banquet 2"); int item = g.Meta.GiftCount("G01"); Name("Buy G01"); Assert.AreEqual(item + 1, g.Meta.GiftCount("G01")); yield return Shot("banquet_shop");
        c1.affinity = 30; g.Meta.GetBond(a0, a1).exp = 25; Name("Banquet 3"); yield return Shot("banquet_story"); Name("Bond story 0"); yield return Shot("story"); Press("닫기");
        Go("캐릭터"); Name("Portrait " + pi); Name("View 8"); yield return Shot("char_affinity");
        Assert.Contains("H3", Relations.SharedPartners(g.Data, g.Meta, g.Meta.characters[0])); Go("캐릭터"); Name("Portrait 0"); Name("View 4"); yield return Shot("char_cards_shared"); Name("View 0"); yield return Shot("char_info");
        Go("캐릭터"); Name("Portrait 0"); Name("View 9"); yield return Shot("char_save"); Go("캐릭터"); Name("Portrait 1"); Name("View 3");
        yield return Shot("char_deck"); Name("Deck 0"); yield return Shot("deck_pick"); Name("Pool C05"); Assert.AreEqual("C05", g.Meta.characters[1].startDeck[0]);
        // 탐사소: 5시간 보내고 돌아오면 보상을 받는다
        var ex = g.Meta.characters[0]; Go("거점", "탐사"); yield return Shot("explore"); Name("Explorer 0"); yield return Shot("explore_send"); Name("Send 5");
        Assert.IsTrue(g.Meta.Exploring(ex)); yield return Shot("explore_busy"); int xh = ex.exploreHours;
        Debugs(1); Press("연구 바로"); Go("거점", "탐사"); Name("Collect 0"); Assert.IsFalse(g.Meta.Exploring(ex)); Assert.AreEqual(xh + 5, ex.exploreHours); yield return Shot("explore_loot"); Name("OK");
        Go("거점", "개조"); Name("Upgrade"); yield return Shot("mod_upgrade"); Name("Close");
        Go("거점"); yield return Shot("base"); Name("Base 개조"); yield return Shot("mod"); Name("Mod item 0"); Name("Mod H"); yield return Shot("mod_after");
        Name("Mod tab 2"); yield return Shot("mod_prefix"); int g0 = g.Meta.gold; Name("Reforge"); Assert.Less(g.Meta.gold, g0);
        Debugs(0); Press("모듈 종류별 +1"); Go("거점", "개조"); var sk = g.Meta.stash.FirstOrDefault(k => Gear.Sockets(g.Data.Equip(k)) > 0);
        if (sk != null) { Name("Mod item " + ModIndex(sk)); Name("Mod tab 1"); int mc = g.Meta.modules.Count; Name("Socket MH1"); Assert.AreEqual(mc - 1, g.Meta.modules.Count); yield return Shot("mod_socket"); Name("Unsocket 0"); Assert.AreEqual(mc, g.Meta.modules.Count); }
        Go("거점", "개조"); Name("Mod item 0"); Assert.IsTrue(g.Meta.stash.Concat(g.Meta.characters.SelectMany(c => c.equipped)).Any(k => Mods.Of(k).Contains("H"))); Name("Close");
                Go("퀘스트"); yield return Shot("quest"); Name("Side 1"); yield return Shot("quest_week"); Name("Side 2"); yield return Shot("quest_ach"); cr = g.Meta.crystals; Name("Achievement escape"); Assert.AreEqual(cr + 50, g.Meta.crystals);
        Debugs(1); Press("일간 퀘스트 초기화"); Press("주간 퀘스트 초기화"); Press("상점 물건 바꾸기"); Go("상점"); Assert.Greater(g.Meta.shop[0].left, 0);
        Name("Home"); yield return Shot("lobby_later"); Go("출전"); Name("Stage 0"); Name("Prepare"); yield return Shot("squad_full"); Name("Back"); Name("Back"); Assert.AreEqual("로비", g.Tab);
    }

    /// <summary>개조소 목록에서 그 장비 키의 순서. 화면과 같은 묶음과 정렬을 쓴다.</summary>
    int ModIndex(string key)
    {
        var all = g.Meta.stash.Select(k => (owner: (CharacterState)null, key: k)).Concat(g.Meta.characters.SelectMany(c => c.equipped.Where(k => k != "").Select(k => (owner: c, key: k)))).GroupBy(x => x).OrderByDescending(x => g.Data.Equip(x.Key.key).star).ToList();
        return all.FindIndex(x => x.Key.owner == null && x.Key.key == key);
    }
    static IEnumerator Wait(float gameSeconds) { for (float t = 0; t < gameSeconds; t += Time.deltaTime) yield return null; }

    IEnumerator Step(int run, int step)
    {
        switch (g.Screen)
        {
            case "Map":
                if (step > 12) yield return Shot("map");
                if (step > 12 && Mats.Total(g.Run.mats) > 0) { Press("소지품"); yield return Shot("gear"); Press("닫기"); }
                var m = g.Run.map;
                if (m.Current.row >= 5 && !taken.Contains("map_back") && !string.IsNullOrEmpty(shots))
                {
                    // 휠로 지도를 뒤로 넘긴 뒤 "내 위치로" 돌아온다.
                    Time.timeScale = 1; for (int i = 0; i < 40; i++) yield return null; Time.timeScale = 20; yield return Wait(1);
                    var sr = g.Canvas.GetComponentsInChildren<ScrollRect>().First(x => x.name == "Scroll map"); float at = sr.content.anchoredPosition.x; Assert.Less(at, -10);
                    for (int i = 0; i < 30; i++) ExecuteEvents.Execute(sr.gameObject, new PointerEventData(EventSystem.current) { scrollDelta = new Vector2(0, 3) }, ExecuteEvents.scrollHandler);
                    yield return null; Assert.Greater(sr.content.anchoredPosition.x, at + 5); yield return Shot("map_back"); Name("Find me"); yield return Wait(1); Assert.AreEqual(at, sr.content.anchoredPosition.x, 2);
                }
                if (m.Current.row == 3) { yield return Wait(1); yield return Shot("map_early"); }
                if (m.Current.row >= 5) yield return Wait(1);
                if (m.Current.row == 5) yield return Shot("map_mid");
                if (m.Current.row == 7) yield return Shot("map_deep");
                if (run == 5 && m.Current.row >= 3) { Name("Emergency"); yield return Shot("emergency"); Name("Emergency go"); yield break; }
                if (m.Current.type == NodeType.Burrow) { yield return Shot("burrow"); if (run % 3 == 0) { Press("개구멍으로 탈출"); yield break; } }
                var fresh = m.nodes.Where(n => n.visited).SelectMany(n => n.next).Select(i => m.nodes[i]).Where(n => !n.visited)
                    .OrderBy(n => n.type == NodeType.Burrow && run % 3 == 0 ? -1 : n.type == NodeType.Camp || n.type == NodeType.Altar ? 0 : n.type == NodeType.Event || n.type == NodeType.Shop ? 1 : n.type == NodeType.Battle ? 2 : n.type == NodeType.Burrow ? 3 : 4).ToList();
                Assert.IsNotEmpty(fresh);
                PressNode(fresh[0].id);
                break;
            case "Prep":
                yield return Shot("prep");
                if (g.Fight.mulliganAvailable) { g.ToggleMulligan(0); g.ToggleMulligan(1); yield return Shot("prep_mulligan"); Press("고른 카드 교체"); }
                if (g.Fight.CanUltimate && (g.Run.map.Current.type == NodeType.Boss || g.Run.Stack >= 6)) { int st = g.Run.Stack; Name("Ultimate"); Assert.IsTrue(g.Fight.ultimate); Assert.AreEqual(0, g.Run.Stack); Assert.AreEqual(0, g.Run.gauge); Assert.Greater(st, 0); yield return Shot(ults == 0 ? "prep_ultimate" : "prep_ultimate_later"); ults++; }
                Press("전투 시작");
                yield return null;
                if (!string.IsNullOrEmpty(shots) && !taken.Contains("battle"))
                {
                    Time.timeScale = 1;
                    // 연출 확인용: 0.15초마다 화면을 남긴다.
                    for (int k = 0; k < 24; k++) { for (float t = 0; t < 0.15f; t += Time.deltaTime) yield return null; yield return Shot("motion_" + k.ToString("00")); }
                    yield return Shot("battle"); Time.timeScale = 20;
                }
                Assert.IsNull(Find("결과 보기")); if (Has("Speed 4")) Name("Speed 4");
                break;
            case "Battle": if (!g.Replaying && Find("계속") != null) { yield return Shot("battle_end"); Press("계속"); } break;
            case "Reward":
                yield return Shot("reward");
                int gold = g.Run.gold, orbs = g.Run.orbs;
                if (Has("Loot gold")) { Name("Loot gold"); Assert.Greater(g.Run.gold, gold); Assert.IsFalse(Has("Loot gold")); }
                if (Has("Loot orb")) { Name("Loot orb"); Assert.Greater(g.Run.orbs, orbs); }
                if (Has("Loot mats")) { int had = Mats.Total(g.Run.mats); Name("Loot mats"); Assert.Greater(Mats.Total(g.Run.mats), had); Assert.IsFalse(Has("Loot mats")); }
                if (Has("Loot blueprint")) yield return Shot("reward_blueprint");
                if (Has("Take all")) { int n = g.Run.notes; bool notes = Has("Loot notes"); Name("Take all"); Assert.IsFalse(Has("Take all") || Has("Loot notes") || Has("Loot equip") || Has("Loot blueprint")); if (notes) Assert.Greater(g.Run.notes, n); }
                Assert.IsFalse(Has("Loot card"), "전투 보상에 카드 선택이 남아 있음");
                bool boss = g.Run.map.Current.type == NodeType.Boss;
                Name("Proceed"); if (!boss) Assert.AreEqual("CardShop", g.Screen); break;
            case "CardShop":
            {
                yield return Shot(shops == 0 ? "card_shop" : "card_shop_later"); shops++;
                // 판 골드로 사고, 한 번은 등급을 올리고, 한 번은 다시 뽑고 동결하고, 한 번은 판다.
                if (rerolled == 0 && Can("Shop reroll")) { var before = g.Run.offers.Select(o => o.card).ToList(); Name("Shop reroll"); Assert.AreEqual(g.Run.OfferCount, g.Run.offers.Count); rerolled++; }
                if (Can("Shop upgrade")) { int tier = g.Run.shopTier; Name("Shop upgrade"); Assert.AreEqual(tier + 1, g.Run.shopTier); upgraded++; }
                if (shops == 2 && Can("Shop freeze")) { Name("Shop freeze"); Assert.IsTrue(g.Run.offers.Any(o => o.frozen)); yield return Shot("card_shop_freeze"); }
                if (Can("Shop buy")) { int had = g.Run.AllCards.Count(), g0 = g.Run.gold; Name("Shop buy"); Assert.AreEqual(had + 1, g.Run.AllCards.Count()); Assert.AreEqual(g0 - g.Data.tuning.shop.buy, g.Run.gold); bought++; }
                if (shops == 3 && g.Run.AllCards.Count() > 1) { int had = g.Run.AllCards.Count(), g0 = g.Run.gold; Name("shopdeck 0"); yield return Shot("card_shop_sell"); Name("Shop sell"); Assert.AreEqual(had - 1, g.Run.AllCards.Count()); Assert.AreEqual(g0 + g.Data.tuning.shop.sell, g.Run.gold); sold++; }
                Name("Shop leave"); Assert.AreEqual("Map", g.Screen); break;
            }
            case "Camp":
                if (g.Run.Usable.Count() < g.Run.deck.Count) yield return Shot("camp");
                Name("Camp rest"); Assert.IsFalse(g.Run.AllCards.Any(c => c.destroyed || c.missing > 0)); Assert.IsFalse(Has("Camp rest") && Find("휴식") != null); Assert.IsNull(Find("강화"));
                yield return Shot("camp_done");
                Press("떠난다"); break;
            case "Altar":
                yield return Shot("altar"); altars++;
                int ups = g.Run.AllCards.Sum(c => c.upgrade); Press("<color"); Assert.AreEqual(ups + 1, g.Run.AllCards.Sum(c => c.upgrade)); Assert.AreEqual("Map", g.Screen); break;
            case "Shop":
                yield return Shot("shop");
                if (Find("골드 ") != null && Find("완전 수리") == null) Press("골드 ");
                Press("떠난다"); break;
            case "Event": yield return Shot("event"); g.Canvas.GetComponentsInChildren<Button>().First(b => b.interactable && b.transform.position.y < g.Canvas.transform.position.y + 1).onClick.Invoke(); break;
            case "EventResult": Press("계속"); break;
        }
        yield return null;
    }
    [UnityTest] public IEnumerator 저장된_씬에서_마우스_이벤트로_카드를_끌어_바꾸고_고른다()
    {
        if (Ui.Baking) { Assert.Ignore("굽는 중에는 씬 확인을 건너뛴다"); yield break; }
        UnityEngine.Object.Destroy(g.gameObject); yield return null;
        GameRoot.ForcedSeed = 3;
        yield return BootScene();
        Assert.IsNotNull(g.config, "씬에 수치 에셋이 연결되어야 한다"); Assert.AreEqual(66, g.Data.cards.Count);
        // 로비는 씬에 배치된 요소를 다시 쓰고 새로 만들지 않는다.
        var lobby = g.ScreenLayer.Find("Hub 로비");
        Assert.IsNotNull(lobby, "씬에 로비 화면 틀이 있어야 한다");
        var shown = lobby.GetComponentsInChildren<UiNode>().Where(n => !n.transient).ToList();
        Assert.IsNotEmpty(shown);
        Debug.Log("로비 요소 " + shown.Count + "개 중 씬에 배치된 것 " + shown.Count(n => n.baked));
        // 굽던 때와 상태가 다른 요소(알림 표시 등)만 새로 만든다.
        Assert.GreaterOrEqual(shown.Count(n => n.baked), shown.Count * 9 / 10, "로비에 실행 중 새로 만든 요소: " + string.Join(", ", shown.Where(n => !n.baked).Select(n => n.name)));
        Go("출전"); Name("Stage 0"); Name("Prepare"); Press("출전 개시"); yield return null;
        var map = g.ScreenLayer.Find("Map").GetComponentsInChildren<UiNode>().Where(n => !n.transient).ToList();
        Debug.Log("지도 요소 " + map.Count + "개 중 씬에 배치된 것 " + map.Count(n => n.baked));
        PressNode(g.Run.map.Current.next[0]); yield return null;
        Assert.AreEqual("Prep", g.Screen);
        Assert.AreEqual(GameRoot.BattleScene, g.Canvas.gameObject.scene.name, "전투 준비는 Battle 씬에 그린다");
        var first = g.Fight.Mine[0]; var third = g.Fight.Mine[2];
        var es = EventSystem.current; var cam = g.Canvas.worldCamera;
        var views = g.Canvas.GetComponentsInChildren<SlotCard>().OrderBy(c => c.transform.position.x).ToArray();
        Vector2 a = RectTransformUtility.WorldToScreenPoint(cam, views[0].transform.position), b = RectTransformUtility.WorldToScreenPoint(cam, views[2].transform.position);
        var e = new PointerEventData(es) { position = a };
        var hits = new System.Collections.Generic.List<RaycastResult>(); es.RaycastAll(e, hits);
        Assert.IsNotEmpty(hits);
        var target = ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject);
        Assert.AreEqual(views[0].gameObject, target);
        e.pointerPressRaycast = hits[0]; e.dragging = true;
        ExecuteEvents.Execute(target, e, ExecuteEvents.beginDragHandler);
        e.position = b; e.delta = b - a;
        ExecuteEvents.Execute(target, e, ExecuteEvents.dragHandler);
        ExecuteEvents.Execute(target, e, ExecuteEvents.endDragHandler);
        Assert.AreSame(first, g.Fight.Mine[2]); Assert.AreSame(third, g.Fight.Mine[0]);
    }

    [UnityTest] public IEnumerator Battle_씬만_열고_실행해도_Boot부터_시작한다()
    {
        if (Ui.Baking) { Assert.Ignore("굽는 중에는 씬 확인을 건너뛴다"); yield break; }
        UnityEngine.Object.Destroy(g.gameObject); yield return null;
        yield return SceneManager.LoadSceneAsync(GameRoot.BattleScene);
        for (float t = Time.realtimeSinceStartup; (g = UnityEngine.Object.FindAnyObjectByType<GameRoot>()) == null || !g.Ready; )
        {
            Assert.Less(Time.realtimeSinceStartup - t, 60, "Boot 씬이 불려 오지 않음");
            yield return null;
        }
        Assert.AreEqual("Hub", g.Screen);
        Assert.AreEqual(GameRoot.HubScene, g.Canvas.gameObject.scene.name);
        Assert.IsTrue(SceneManager.GetSceneByName(GameRoot.BattleScene).isLoaded);
    }

    /// <summary>홈으로 돌아간 뒤 로비의 버튼을, 이어서 거점의 시설을 누른다.</summary>
    void Go(string dock, string room = null) { if (Has("Home")) Name("Home"); Name("Dock " + dock); if (room != null) Name("Base " + room); }
    void Debugs(int side) { if (Has("Home")) Name("Home"); Name("Menu"); Name("Debug"); Name("Side " + side); }
    void PressNode(int id) { Name("Node " + id); }
    bool Can(string name) { return g.Canvas.GetComponentsInChildren<Button>().Any(b => b.name == name && b.interactable); }
    bool Has(string name) { return g.Canvas.GetComponentsInChildren<Button>().Any(b => b.name == name); }
    void Name(string name) { var b = g.Canvas.GetComponentsInChildren<Button>().FirstOrDefault(x => x.name == name && x.interactable); Assert.IsNotNull(b, g.Screen + " 화면에 버튼이 없음: " + name); b.onClick.Invoke(); }
}
