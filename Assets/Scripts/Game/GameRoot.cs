using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LostZone.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// Boot 씬에 하나만 두는 진입점. 화면은 partial 파일별로 나뉜다.
    /// loadScenes가 켜져 있으면 Hub, Battle 씬을 불러 두고 로비 화면은 Hub 씬에, 스테이지와 전투 화면은 Battle 씬에 그린다.
    /// </summary>
    public partial class GameRoot : MonoBehaviour
    {
        public LostZoneConfig config;
        [Header("그래픽 (비우면 Resources/LostZoneSkin)")]
        public UiSkin skin;
        [Header("씬 나누기")]
        [Tooltip("켜면 Hub, Battle 씬을 불러 화면을 그 씬들에 그린다(Boot 씬). 끄면 아래 틀이나 실행 중 만든 캔버스 하나에 모두 그린다")]
        public bool loadScenes;
        public const string BootScene = "Boot", HubScene = "Hub", BattleScene = "Battle";
        [Header("씬 하나로 쓸 때의 화면 틀 (비우면 실행할 때 만든다)")]
        public Canvas canvas;
        [Tooltip("화면 내용이 그려지는 층")] public RectTransform screenLayer;
        [Tooltip("팝업이 그려지는 층")] public RectTransform overlayLayer;
        [Tooltip("전투 화면에서만 켜는 무대(바닥, 빈 슬롯)")] public GameObject battleStage;
        /// <summary>테스트가 실제 세이브를 건드리지 않도록 바꿀 수 있다.</summary>
        public static string SaveDir;
        public static int? ForcedSeed;

        public GameData Data { get; private set; }
        public MetaState Meta { get; private set; }
        public RunState Run { get; private set; }
        public Battle Fight { get; private set; }
        public string Screen { get; private set; } = "";
        public Canvas Canvas { get; private set; }
        /// <summary>시작이 끝났다(씬을 다 불러 로비를 그렸다).</summary>
        public bool Ready { get; private set; }
        SceneFrame hubFrame, battleFrame, frame;

        /// <summary>화면 층과 팝업 층. 그 아래에 화면마다 틀(컨테이너)이 하나씩 있다.</summary>
        Transform layer, overlayRoot;
        /// <summary>지금 그리는 화면 틀과 팝업 틀</summary>
        Transform root, overlay;
        public Transform ScreenLayer { get { return layer; } }
        public Transform OverlayLayer { get { return overlayRoot; } }
        float runStart;

        static string Dir { get { return SaveDir ?? Application.persistentDataPath; } }
        static string SavePath { get { return Path.Combine(Dir, "lostzone_save.json"); } }
        static string LogPath { get { return Path.Combine(Dir, "lostzone_playlog.csv"); } }

        void Awake()
        {
            if (config == null) config = Resources.Load<LostZoneConfig>("LostZoneConfig");
            Data = config != null ? config.data : DefaultContent.Create();
            Data.Migrate();
            if (skin == null) skin = Resources.Load<UiSkin>("LostZoneSkin");
            Ui.Skin = skin;
            Figure.CharacterIds = Data.characters.Select(x => x.id).ToList();
            if (loadScenes) { EnsureEventSystem(); StartCoroutine(Boot()); return; }
            BuildCanvas();
            Load();
            ShowHub();
            Ready = true;
        }

        /// <summary>Hub, Battle 씬을 함께 불러 둔다(이미 열려 있으면 그대로 쓴다). 화면을 바꿀 때 씬을 켜고 끄기만 하므로 화면 전환이 즉시 된다.</summary>
        System.Collections.IEnumerator Boot()
        {
            foreach (var name in new[] { HubScene, BattleScene })
                if (!SceneManager.GetSceneByName(name).isLoaded) yield return SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
            foreach (var f in FindObjectsByType<SceneFrame>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (f.kind == HubScene) hubFrame = f; else if (f.kind == BattleScene) battleFrame = f;
                f.gameObject.SetActive(false);
            }
            if (hubFrame == null || battleFrame == null) throw new Exception("Hub, Battle 씬에 SceneFrame이 있어야 한다");
            if (Camera.main != null && Camera.main.gameObject.scene == gameObject.scene) Camera.main.enabled = false; // Boot 카메라는 불러오는 동안만
            Load();
            ShowHub();
            Ready = true;
        }

        /// <summary>화면이 그려질 씬을 켠다. 로비는 Hub 씬, 나머지는 Battle 씬.</summary>
        void UseScene(string screen)
        {
            if (hubFrame == null) return;
            var f = screen == "Hub" ? hubFrame : battleFrame;
            if (f == frame) return;
            CloseOverlay();
            if (frame != null) frame.gameObject.SetActive(false);
            frame = f;
            f.gameObject.SetActive(true);
            SceneManager.SetActiveScene(f.gameObject.scene);
            Canvas = f.canvas; layer = f.screenLayer; overlayRoot = f.overlayLayer; battleStage = f.battleStage;
            if (battleStage != null)
            {
                // 전투 무대는 화면 층 뒤에 그린다(카드와 캐릭터가 무대 위에 보이도록).
                if (battleStage.transform.parent == layer.parent && battleStage.transform.GetSiblingIndex() > layer.GetSiblingIndex())
                    battleStage.transform.SetSiblingIndex(layer.GetSiblingIndex());
                battleStage.SetActive(false);
            }
        }

        void BuildCanvas()
        {
            if (canvas != null && screenLayer != null && overlayLayer != null)
            {
                // 씬에 배치해 둔 틀을 그대로 쓴다.
                Canvas = canvas; layer = screenLayer; overlayRoot = overlayLayer;
                EnsureEventSystem();
            }
            else CreateCanvas();
            if (battleStage == null && Ui.S.battleStage != null)
            {
                battleStage = Instantiate(Ui.S.battleStage, layer.parent, false);
                battleStage.name = "BattleStage"; Ui.ApplyFont(battleStage);
                battleStage.transform.SetSiblingIndex(layer.GetSiblingIndex());
            }
            if (battleStage != null)
            {
                // 전투 무대는 화면 층 바로 뒤에 그린다(카드와 캐릭터가 무대 위에 보이도록).
                if (battleStage.transform.parent == layer.parent && battleStage.transform.GetSiblingIndex() > layer.GetSiblingIndex())
                    battleStage.transform.SetSiblingIndex(layer.GetSiblingIndex());
                battleStage.SetActive(false);
            }
        }

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            es.transform.SetParent(transform);
            es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        }

        void CreateCanvas()
        {
            var cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
                cam.transform.SetParent(transform);
            }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Ui.Bg; cam.orthographic = true;
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform);
            Canvas = go.GetComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera; Canvas.worldCamera = cam; Canvas.planeDistance = 10;
            var sc = go.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EnsureEventSystem();
            layer = Layer("Screen"); overlayRoot = Layer("Overlay");
        }

        // 화면비가 16:9가 아니어도 1920x1080 영역을 가운데에 둔다.
        Transform Layer(string n) { return Layer(Canvas.transform, n); }
        public static RectTransform Layer(Transform parent, string n)
        {
            var rt = Ui.Raw(parent, n);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f); rt.sizeDelta = new Vector2(1920, 1080); rt.anchoredPosition = Vector2.zero;
            return rt;
        }

        /// <summary>t 아래를 다시 그린다. 씬에 배치된 요소는 숨겼다가 다시 쓰고, 실행 중에 만든 것만 지운다.</summary>
        static void Wipe(Transform t) { Ui.Begin(t); }

        /// <summary>층 아래의 화면 틀. 씬에 있으면 그것, 없으면 빈 틀을 만든다.</summary>
        static Transform Container(Transform parent, string name)
        {
            var c = parent.Find(name);
            return c != null ? c : Layer(parent, name);
        }

        /// <summary>
        /// 화면 하나를 연다. 씬의 Screen 층 아래 같은 이름의 틀(예: "Hub 캐릭터", "Map", "Battle")을 켜고 나머지는 끈다.
        /// 틀 안의 요소는 코드가 다시 요구할 때 켜진다.
        /// </summary>
        Transform NewScreen(string n, string variant = null)
        {
            StopAllCoroutines();
            UseScene(n);
            CloseOverlay();
            string key = variant == null ? n : n + " " + variant;
            for (int i = 0; i < layer.childCount; i++) layer.GetChild(i).gameObject.SetActive(false);
            root = Container(layer, key);
            root.gameObject.SetActive(true);
            Ui.Lobby = n == "Hub" && variant == "로비" ? root : null;
            Ui.Begin(root);
            if (battleStage != null) battleStage.SetActive(false);
            if (frame != null && frame.stage3D != null) frame.stage3D.Hide();
            bool stage3D = (n == "Battle" || n == "Prep") && frame != null && frame.stage3D != null; // 3D 무대가 배경을 맡는다
            if (n != "Hub" && n != "Result" && !stage3D)
            {
                Ui.Art(root, "Ruins", 0, 0, 1920, 1080);
                Ui.Box(root, 0, 0, 1920, 1080, new Color(.055f, .056f, .062f, n == "Battle" || n == "Prep" ? .62f : n == "Map" ? .84f : .94f));
            }
            Screen = n;
            return root;
        }

        /// <summary>팝업 하나를 연다. 씬의 Overlay 층 아래 같은 이름의 틀을 쓴다.</summary>
        Transform OverlayPanel(string name)
        {
            for (int i = 0; i < overlayRoot.childCount; i++) overlayRoot.GetChild(i).gameObject.SetActive(false);
            overlay = Container(overlayRoot, name);
            overlay.gameObject.SetActive(true);
            Ui.Begin(overlay);
            return overlay;
        }
        bool OverlayOpen { get { if (overlayRoot == null) return false; for (int i = 0; i < overlayRoot.childCount; i++) if (overlayRoot.GetChild(i).gameObject.activeSelf) return true; return false; } }

        // ---------- 저장 ----------
        void Load()
        {
            try { if (File.Exists(SavePath)) Meta = JsonUtility.FromJson<MetaState>(File.ReadAllText(SavePath)); }
            catch (Exception e) { Debug.LogWarning("세이브를 읽지 못해 새로 시작합니다: " + e.Message); }
            if (Meta == null || Meta.characters.Count == 0) Meta = MetaState.New(Data);
            Meta.Normalize(Data); Meta.Refresh(Data, DateTime.Now, hubRng);
        }
        void Save() { Directory.CreateDirectory(Dir); File.WriteAllText(SavePath, JsonUtility.ToJson(Meta, true)); }

        /// <summary>재미 테스트 분석용 기록. 전투와 출전이 끝날 때마다 한 줄.</summary>
        void PlayLog(string kind, string detail, string result)
        {
            try
            {
                Directory.CreateDirectory(Dir);
                if (!File.Exists(LogPath)) File.WriteAllText(LogPath, "time,kind,stage,row,detail,result,hp,max_hp,cards_alive,howls,gold,run_seconds\n", new System.Text.UTF8Encoding(true));
                File.AppendAllText(LogPath, string.Join(",", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), kind, Run.stage + 1, Run.map.Current.row, detail, result,
                    Mathf.Max(0, Run.Hp), Run.MaxHp, Run.Usable.Count(), Run.Stack, Run.gold, (int)(Time.realtimeSinceStartup - runStart)) + "\n");
            }
            catch (IOException e) { Debug.LogWarning("플레이 로그를 쓰지 못했습니다: " + e.Message); }
        }

        // ---------- 공통 ----------
        /// <summary>exit가 false면 긴급 탈출 버튼을 두지 않는다(전투 직후의 전리품, 카드 선택).</summary>
        void TopBar(Transform p, string title, bool exit = true)
        {
            // 모양과 자리는 RunTopBar 프리팹에서 고친다. 여기서는 글자, 숫자, 버튼 동작만 정한다.
            var bar = Ui.S.runTopBar != null ? Ui.Place(Ui.S.runTopBar, p, "RunTopBar", 0, -3, 1920, 79).GetComponent<RunTopBarView>() : RunTopBarView.Build(p);
            if (bar.title != null) bar.title.text = title;
            if (bar.hp != null) bar.hp.Set("", Run.Hp, Run.MaxHp);
            if (bar.resources != null) bar.resources.text = Ui.Tag(Ui.Gold, "골드 " + Run.gold) + "  " + Ui.Tag(Ui.Orb, "구슬 " + Run.orbs) + "  덱 " + Run.Usable.Count() + "/" + Run.T.deckMax
                + (Run.waiting.Count > 0 ? "  대기 " + Run.waiting.Count : "") + "  " + Ui.Tag(Ui.Good, Run.StackName + " " + Run.Stack) + "  필살 " + Run.gauge + "/" + Run.T.ultGauge;
            WireAuto(bar.auto);
            RunTopBarView.Wire(bar.deck, () => ShowDeckOverlay());
            RunTopBarView.Wire(bar.gear, () => ShowGearOverlay());
            RunTopBarView.Wire(bar.rules, ShowRules);
            RunTopBarView.Wire(bar.emergency, ShowEmergency);
            if (bar.emergency != null) bar.emergency.gameObject.SetActive(exit);
        }

        Transform OpenOverlay(string title, [CallerMemberName] string caller = "")
        {
            OverlayPanel("Overlay " + caller);
            Ui.Box(overlay, -400, -400, 2720, 1880, new Color(0, 0, 0, 0.75f), "Shade", true);
            Ui.Round(overlay, 60, 60, 1800, 960, Ui.Panel, true);
            Ui.Label(overlay, 100, 80, 1300, 60, title, 34, null, TextAnchor.MiddleLeft, true);
            return overlay;
        }
        void CloseOverlay() { if (overlayRoot == null) return; for (int i = 0; i < overlayRoot.childCount; i++) overlayRoot.GetChild(i).gameObject.SetActive(false); }

        static string CardLine(CardInstance c)
        {
            var s = Battle.Snap(c);
            string d = s.durability < s.maxDurability ? Ui.Tag(Ui.Bad, s.durability.ToString()) : s.durability.ToString();
            return Ui.Stars(c.def.star) + " " + (c.def.unique ? Ui.Tag(Ui.UniqueEdge, "◆ ") : "") + c.def.name + (c.upgrade > 0 ? "+" + c.upgrade : "") + "   " + Ui.Tag(Ui.Accent, s.power + "/" + d + "(" + s.maxDurability + ")")
                + "\n<size=18>" + Ui.Tag(Ui.Dim, c.def.Kind + "  " + (c.howlBonus > 0 ? "울음 횟수+" + c.howlBonus + "  " : "") + c.def.Describe(c.upgrade)) + "</size>";
        }

        /// <summary>카드 목록(2열). 누르면 onPick. h를 넘으면 스크롤한다.</summary>
        void CardList(Transform p, float x, float y, IEnumerable<CardInstance> cards, Action<CardInstance> onPick, float w = 420, float h = 700, string key = "cardlist")
        {
            var l = cards.ToList(); int i = 0; var t = Scroll(p, key, x, y, w * 2 + 10, h, (l.Count + 1) / 2 * 68);
            foreach (var c in l)
            {
                var card = c;
                Ui.Button(t, i % 2 * (w + 10), i / 2 * 68, w, 62, CardLine(c), onPick == null ? (Action)null : () => onPick(card),
                    Ui.KindColor(c.def), true, 22, TextAnchor.MiddleLeft).name = key + " " + i;
                i++;
            }
            if (i == 0) Ui.Label(p, x, y, w, 60, "없음", 22, Ui.Dim);
        }

        void ShowDeckOverlay()
        {
            var p = OpenOverlay("덱");
            int dead = Run.deck.Count(c => c.destroyed);
            Ui.Label(p, 100, 145, 860, 40, "덱 " + Run.Usable.Count() + "장" + (dead > 0 ? Ui.Tag(Ui.Bad, "   파괴됨 " + dead + "장: " + string.Join(", ", Run.deck.Where(c => c.destroyed).Select(c => c.def.name).Take(8))) : ""), 20);
            CardList(p, 100, 195, Run.Usable.OrderByDescending(c => c.def.star), null, 420, 800, "deck");
            if (Run.waiting.Count > 0)
            {
                Ui.Label(p, 980, 145, 860, 40, "대기 " + Run.waiting.Count + "장" + Ui.Tag(Ui.Dim, "   (덱이 가득 찼다. 자리가 나면 자동으로 들어간다)"), 20);
                CardList(p, 980, 195, Run.waiting, null, 405, 800, "waiting");
            }
            Ui.Button(p, 1600, 85, 220, 50, "닫기", CloseOverlay, Ui.Primary);
        }

        void ShowGearOverlay()
        {
            var p = OpenOverlay("소지품 (사망하면 모두 잃는다)   " + Ui.Rank(Run.character.gearRank) + " 장비만 낄 수 있다");
            for (int i = 0; i < 6; i++)
            {
                var e = Run.equipped[i];
                bool blocked = false;
                Ui.Box(p, 100, 170 + i * 130, 820, 118, blocked ? Ui.Enemy : Ui.Panel);
                Ui.Label(p, 120, 170 + i * 130, 780, 118, Ui.Tag(Ui.Dim, Names.Slots[i]) + "   " + (blocked ? Ui.Tag(Ui.Bad, "결손: 사용 불가") : e == null ? "비어 있음" : EquipText(e)), 21);
            }
            Ui.Label(p, 980, 130, 800, 40, "이번 스테이지에서 얻은 장비 (누르면 장착)", 20, Ui.Dim);
            int n = 0; var t = Scroll(p, "loot gear", 975, 168, 850, 455, Run.loot.Count * 112);
            foreach (var e in Run.loot.OrderByDescending(q => q.star))
            {
                var eq = e;
                Ui.Button(t, 5, 2 + n * 112, 840, 104, Ui.Tag(Ui.Dim, Names.Slots[(int)e.slot]) + "   " + EquipText(e), () => { Run.EquipFromLoot(eq); RefreshScreen(); ShowGearOverlay(); },
                    Ui.PanelHi, e.star == Run.character.gearRank, 20, TextAnchor.MiddleLeft);
                n++;
            }
            if (n == 0) Ui.Label(p, 980, 170, 800, 60, "없음", 22, Ui.Dim);
            Ui.Round(p, 980, 640, 840, 350, Ui.Panel);
            Ui.Label(p, 1005, 650, 790, 330, "<b>재료</b>\n" + (Mats.Total(Run.mats) > 0 ? MatText(Run.mats) : Ui.Tag(Ui.Dim, "없음")) + "\n\n<b>연구 자료</b>   " + Run.notes
                + "\n\n<b>설계도</b>   " + (Run.blueprints.Count > 0 ? string.Join(", ", Run.blueprints.Select(b => Data.Equip(b).name)) : Ui.Tag(Ui.Dim, "없음")), 21, null, TextAnchor.UpperLeft);
            Ui.Button(p, 1600, 75, 220, 50, "닫기", CloseOverlay, Ui.Primary);
        }

        static string EquipText(EquipDef e) { return Ui.Rank(e.star) + " <b>" + e.name + "</b>" + (e.unique ? Ui.Tag(Ui.Good, " 조련사 고유") : "") + "\n" + e.Describe(); }

        // 장비를 바꾸면 뒤 화면의 수치도 갱신한다. 맵 외 화면은 상단 바만 낡으므로 다시 그릴 필요가 없다.
        void RefreshScreen() { if (Screen == "Map") ShowMap(""); }

        void ShowRules()
        {
            var p = OpenOverlay("규칙");
            Ui.Button(p, 1600, 85, 220, 50, "닫기", CloseOverlay, Ui.Primary);
            Ui.Label(p, 100, 160, 1700, 840,
                "<b>목표</b>  개구멍을 찾아 탈출하거나 보스를 처치한다. 탈출하면 얻은 것을 모두 가지고 나가고, 사망하면 얻은 것과 장착한 장비를 잃는다(캐릭터마다 잠근 장비 1개는 남는다). 적과 마주친 때가 아니면 위쪽의 긴급 탈출로 나갈 수 있지만 골드와 재료는 절반만, 장비와 설계도는 하나씩 50% 확률로만 챙긴다.\n\n" +
                "<b>화톳불과 강화제단</b>  화톳불에서 쉬면 모든 카드가 최대 내구도로 돌아온다. <b>본체는 스테이지 안에서 회복할 수 없다.</b> 강화제단에서는 카드 한 장을 무료로 강화한다.\n\n" +
                "<b>제작</b>  장비는 거의 나오지 않는다. 설계도를 찾아 거점으로 가져와 연구하고, 재료를 모아 만든다. 전투 노드 아래의 글자가 나올 재료 계열이다.\n머리는 전자, 몸은 금속, 팔은 섬유, 다리는 야수 재료로 만든다. 탈출하면 남은 골드로 거점 상점에서 재료를 살 수 있다.\n\n" +
                "<b>맵</b>  현재 위치와 연결된 노드의 종류만 보인다. 중반에는 길이 세 갈래 이상이고 전투가 아닌 길이 섞여 있다. 깊이 들어갈수록 적이 강해진다. 첫 스테이지는 완만하다. 지도는 끌거나 휠을 굴려 넘겨 본다. 되돌아가는 것은 공짜지만 같은 일이 다시 일어나지는 않는다.\n\n" +
                "<b>전투 준비</b>  6장을 뽑는다. 카드를 눌러 최대 4장까지 고른 뒤 한 번 교체할 수 있고, 카드를 끌어서 자리를 바꾼다. 시작하면 도주도 개입도 없다.\n\n" +
                "<b>자동 전투</b>  카드는 캐릭터가 쓰는 기술이다. 양쪽이 번갈아 왼쪽 카드부터 기술을 쓴다. 대상은 상대의 6칸 중 무작위이고, 빈칸을 맞히면 본체가 피해를 입는다. 반격 피해는 없다.\n\n" +
                "<b>손상은 남는다</b>  카드의 내구도, 위력, 파괴 여부는 스테이지가 끝날 때까지 유지된다. 파괴된 카드는 화톳불에서 휴식해야 돌아온다.\n\n" +
                Ui.Tag(Ui.Gold, "도발") + " 적의 공격을 자신에게 끈다     " + Ui.Tag(Ui.Gold, "보호막") + " 피해를 한 번 막는다. 전투마다 충전     " + Ui.Tag(Ui.Gold, "튼튼함") + " 공격 피해 절반(올림)\n" +
                Ui.Tag(Ui.Gold, "질풍") + " 한 차례에 두 번 공격     " + Ui.Tag(Ui.Gold, "환생") + " 파괴되면 내구도 1로 한 번 부활(스테이지당 1회)     " + Ui.Tag(Ui.Gold, "집결") + " 공격할 때 발동\n" +
                Ui.Tag(Ui.Gold, "함성") + " 전투에 처음 투입될 때     " + Ui.Tag(Ui.Gold, "메아리") + " 파괴될 때     " + Ui.Tag(Ui.Gold, "임무") + " 조건을 채우면 한 번 보상\n\n" +
                Ui.Tag(Ui.Good, "울음(폭력)") + "  울음을 낸 그 카드의 위력 +1. 스테이지 동안 남는다(내구도는 그대로). 울 때마다 누적 울음 +1.\n" +
                Ui.Tag(Ui.Gold, "기도(신앙)") + "  지킬 때(도발 카드가 공격받음, 보호막이 깨짐, 회복) 난다. 적 6자리 중 무작위 한 곳에 피해 1, 빈 자리면 적 본체.\n" +
                Ui.Tag(Ui.Hex(0xc08cff), "필살기") + "  전투를 이길 때마다 게이지 +1(최대 3, 스테이지 시작은 3). 찼으면 전투 준비 화면에서 누적 울음/기도를 모두 소비해 쓴다. 효과는 그 전투에만.", 24, null, TextAnchor.UpperLeft);
        }
    }
}
