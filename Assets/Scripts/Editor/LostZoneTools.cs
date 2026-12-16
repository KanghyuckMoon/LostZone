using System.IO;
using System.Linq;
using LostZone.Core;
using LostZone.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace LostZone.EditorTools
{
    public static class LostZoneTools
    {
        const string ConfigPath = "Assets/Resources/LostZoneConfig.asset", SceneDir = "Assets/Scenes";
        const string BootPath = SceneDir + "/Boot.unity", HubPath = SceneDir + "/Hub.unity", BattlePath = SceneDir + "/Battle.unity", OldScenePath = "Assets/LostZone/Scenes/LostZone.unity";
        static readonly string[] ScenePaths = { BootPath, HubPath, BattlePath };

        /// <summary>Boot, Hub, Battle 세 씬을 함께 연다. 실행은 어느 씬에서 해도 Boot부터 시작한다.</summary>
        [MenuItem("LostZone/게임 씬 열기 (Boot, Hub, Battle)")]
        static void OpenScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(BootPath);
            EditorSceneManager.OpenScene(HubPath, OpenSceneMode.Additive);
            EditorSceneManager.OpenScene(BattlePath, OpenSceneMode.Additive);
        }

        [MenuItem("LostZone/수치 에셋 선택")]
        static void SelectConfig() { Selection.activeObject = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath); EditorGUIUtility.PingObject(Selection.activeObject); }

        [MenuItem("LostZone/세이브와 플레이 로그 폴더 열기")]
        static void OpenData() { EditorUtility.RevealInFinder(Application.persistentDataPath + "/"); }

        [MenuItem("LostZone/수치를 도감 기본값으로 되돌리기")]
        static void ResetConfig()
        {
            if (!EditorUtility.DisplayDialog("LostZone", "수치 에셋의 변경을 모두 버리고 기본값으로 되돌릴까요?", "되돌리기", "취소")) return;
            var c = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath);
            Undo.RecordObject(c, "Reset LostZone config");
            c.data = DefaultContent.Create();
            EditorUtility.SetDirty(c); AssetDatabase.SaveAssets();
        }

        [MenuItem("LostZone/밸런스 시뮬레이션 (봇 300판씩)")]
        static void Simulate()
        {
            var d = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath).data;
            for (int stage = 0; stage < d.tuning.stages.Count; stage++)
                foreach (bool boss in new[] { false, true })
                {
                    var runs = Enumerable.Range(0, 300).Select(i =>
                    {
                        var c = new CharacterState();
                        foreach (var id in d.tuning.startingEquips) c.equipped[(int)d.Equip(id).slot] = id;
                        return Autoplayer.PlayRun(d, c, stage, i, boss);
                    }).ToList();
                    var fights = runs.SelectMany(r => r.fights).GroupBy(f => f.enemy).OrderBy(g => g.First().tier)
                        .Select(g => Names.Tier(g.First().tier) + " " + g.Key + ": 승률 " + (100 * g.Count(f => f.win) / g.Count()) + "%, 체력 손실 " + g.Average(f => f.hpLost).ToString("0.0") + ", 카드 손실 " + g.Average(f => f.cardsLost).ToString("0.0"));
                    Debug.Log(d.tuning.stages[stage].name + (boss ? " / 보스 목표" : " / 개구멍 목표") + " : 생존 " + (100 * runs.Count(r => r.outcome != "사망") / runs.Count) + "%, 평균 전투 "
                        + runs.Average(r => r.battles).ToString("0.0") + ", 울음 " + runs.Average(r => r.howls).ToString("0.0") + "\n" + string.Join("\n", fights));
                }
        }

        /// <summary>Builds/LostZone에 공유용 Windows 빌드를 만든다. 창 모드로 실행되며 프로젝트 설정은 원래대로 되돌린다.</summary>
        [MenuItem("LostZone/Windows 빌드")]
        public static void BuildWindows()
        {
            var mode = PlayerSettings.fullScreenMode; int w = PlayerSettings.defaultScreenWidth, h = PlayerSettings.defaultScreenHeight; bool resizable = PlayerSettings.resizableWindow;
            try
            {
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.resizableWindow = true;
                var r = BuildPipeline.BuildPlayer(ScenePaths, "Builds/LostZone/LostZone.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
                if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("빌드 실패: " + r.summary.result);
                Debug.Log("빌드 완료: " + r.summary.outputPath);
            }
            finally { PlayerSettings.fullScreenMode = mode; PlayerSettings.defaultScreenWidth = w; PlayerSettings.defaultScreenHeight = h; PlayerSettings.resizableWindow = resizable; }
        }

        /// <summary>배치 모드용: 수치 에셋과 씬이 없으면 만든다. 이미 있는 에셋은 덮어쓰지 않는다.</summary>
        public static void Setup()
        {
            if (!File.Exists(ConfigPath))
            {
                var c = ScriptableObject.CreateInstance<LostZoneConfig>();
                c.data = DefaultContent.Create();
                AssetDatabase.CreateAsset(c, ConfigPath);
            }
            else
            {
                var c = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath);
                if (c.data.Migrate()) EditorUtility.SetDirty(c);
            }
            AssetDatabase.SaveAssets();
        }

        // ---------- 그래픽: 프리팹, 스킨, 씬 틀 ----------
        const string ScreensDir = "Assets/Art/Prefabs/Screens";

        /// <summary>그래픽 에셋 폴더(부모가 먼저). 쓰임새는 Assets/Art/README.md에 있다.</summary>
        static readonly string[] ArtFolders =
        {
            "", "Fonts",
            "Sprites", "Sprites/UI", "Sprites/Icons", "Sprites/Cards", "Sprites/Portraits", "Sprites/Backgrounds", "Sprites/Effects",
            "Textures", "Textures/Characters", "Textures/Enemies", "Textures/Environment", "Textures/UI",
            "Materials", "Materials/Characters", "Materials/Enemies", "Materials/Environment", "Materials/Effects",
            "Models", "Models/Characters", "Models/Characters/Mannequin", "Models/Enemies", "Models/Props", "Models/Environment",
            "Animations", "Animations/Characters", "Animations/Enemies", "Animations/UI",
            "Shaders", "VFX",
            "Prefabs", "Prefabs/UI", "Prefabs/Screens", "Prefabs/Characters", "Prefabs/Enemies", "Prefabs/Effects", "Prefabs/Props", "Prefabs/Environment",
        };
        const string ArtDir = "Assets/Art", SkinPath = "Assets/Resources/LostZoneSkin.asset";

        /// <summary>
        /// 코드가 그리던 기본 모양을 프리팹으로 굽고, 스킨 에셋에 연결하고, 씬에 화면 틀을 배치한다.
        /// 이미 있는 스프라이트, 프리팹, 씬 오브젝트는 덮어쓰지 않으므로 고친 그래픽은 그대로 남는다.
        /// 새 캐릭터나 적을 추가했을 때 다시 실행하면 빠진 것만 만든다.
        /// </summary>
        [MenuItem("LostZone/그래픽 프리팹과 씬 틀 만들기 (빠진 것만)")]
        public static void BuildGraphics()
        {
            foreach (var d in ArtFolders.Select(f => f == "" ? ArtDir : ArtDir + "/" + f))
                if (!AssetDatabase.IsValidFolder(d)) AssetDatabase.CreateFolder(Path.GetDirectoryName(d).Replace('\\', '/'), Path.GetFileName(d));

            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
            if (skin == null) { skin = ScriptableObject.CreateInstance<UiSkin>(); AssetDatabase.CreateAsset(skin, SkinPath); }
            if (skin.rounded == null) skin.rounded = SpriteFile("Rounded", 48, 14, 16);
            if (skin.circle == null) skin.circle = SpriteFile("Circle", 512, 256, 0);
            if (skin.font == null) skin.font = AssetDatabase.LoadAssetAtPath<Font>(ArtDir + "/Fonts/NotoSansKR-Regular.ttf");
            Ui.Skin = skin; // 아래에서 굽는 모양이 스킨의 스프라이트를 쓰게 한다

            var data = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath).data;
            var characters = DefaultContent.Create().characters; // 캐릭터 도감은 게임이 실행될 때 기본값으로 채운다(Migrate)
            var bake = new GameObject("Bake", typeof(RectTransform)).transform;
            try
            {
                if (skin.button == null) skin.button = Bake(ArtDir + "/Prefabs/UI/Button.prefab", () => { var g = Ui.Rect(bake, "Button", 0, 0, 240, 70).gameObject; Ui.BuildButton(g); return g; });
                if (skin.card == null) skin.card = Bake(ArtDir + "/Prefabs/UI/Card.prefab", () => CardView.Build(Ui.Rect(bake, "Card", 0, 0, Ui.CardW, Ui.CardH).gameObject).gameObject);
                if (skin.card != null && skin.card.GetComponent<CardView>().lookVersion == 0) ResetCardLook(skin); // 예전 카드 프리팹을 한 번만 옮겨 온다
                if (skin.emptySlot == null) skin.emptySlot = Bake(ArtDir + "/Prefabs/UI/EmptySlot.prefab", () => BattleHudView.BuildEmptySlot(bake));
                if (skin.battleHud == null) skin.battleHud = Bake(ArtDir + "/Prefabs/UI/BattleHud.prefab", () => BattleHudView.Build(bake).gameObject);
                LinkHudSlots(skin);
                if (skin.runTopBar == null) skin.runTopBar = Bake(ArtDir + "/Prefabs/UI/RunTopBar.prefab", () => RunTopBarView.Build(bake).gameObject);
                if (skin.floatText == null) skin.floatText = Bake(ArtDir + "/Prefabs/Effects/FloatText.prefab", () =>
                {
                    var t = Ui.Label(bake, 0, 0, 260, 90, "-3", 46, Ui.Bad, TextAnchor.MiddleCenter, true); t.name = "FloatText";
                    t.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3); return t.gameObject;
                });
                if (skin.slash == null) skin.slash = Bake(ArtDir + "/Prefabs/Effects/Slash.prefab", () => { var g = Ui.Rect(bake, "Slash", 0, 0, 0, 0); GameRoot.BuildSlash(g); return g.gameObject; });
                if (skin.guardPiece == null) skin.guardPiece = Bake(ArtDir + "/Prefabs/Effects/GuardPiece.prefab", () => { var i = Ui.Round(bake, 0, 0, 40, 60, new Color(0.62f, 0.86f, 1f, 0.8f)); i.name = "GuardPiece"; return i.gameObject; });
                if (skin.battleStage == null) skin.battleStage = Bake(ArtDir + "/Prefabs/UI/BattleStage.prefab", () => GameRoot.BuildBattleStage(bake));
                MannequinPrefab();

                for (int i = 0; i < characters.Count; i++)
                {
                    var w = characters[i]; int index = i;
                    if (skin.Character(w.id) != null) continue;
                    var prefab = Bake(ArtDir + "/Prefabs/Characters/" + w.id + "_" + w.name + ".prefab", () => Figure.BuildTrainer(bake, 0, 0, 200, index).gameObject);
                    skin.characters.RemoveAll(a => a.id == w.id); skin.characters.Add(new UiSkin.Art { id = w.id, prefab = prefab });
                }
                foreach (var e in data.enemies)
                {
                    if (skin.Enemy(e.id) != null) continue;
                    var en = e;
                    var prefab = Bake(ArtDir + "/Prefabs/Enemies/" + e.id + "_" + e.name + ".prefab", () => Figure.BuildEnemy(bake, 0, 0, 200, en).gameObject);
                    skin.enemies.RemoveAll(a => a.id == e.id); skin.enemies.Add(new UiSkin.Art { id = e.id, prefab = prefab });
                }
            }
            finally { Object.DestroyImmediate(bake.gameObject); }
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssets();
            BuildSceneFrame(skin);
            Debug.Log("그래픽 프리팹과 씬 틀 준비 완료: " + ArtDir);
        }

        /// <summary>파일이 이미 있으면 그것을 쓰고, 없을 때만 make로 만들어 저장한다.</summary>
        static GameObject Bake(string path, System.Func<GameObject> make)
        {
            var old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null) return old;
            var g = make();
            g.transform.SetParent(null, false);
            foreach (var n in g.GetComponentsInChildren<UiNode>(true)) Object.DestroyImmediate(n); // 프리팹 안쪽은 프리팹이 책임진다
            var prefab = PrefabUtility.SaveAsPrefabAsset(g, path);
            Object.DestroyImmediate(g);
            return prefab;
        }

        /// <summary>BattleHud의 빈 슬롯 12칸을 EmptySlot 프리팹 인스턴스로 바꾼다(아직 아닐 때만). 자리와 이름은 그대로 둔다.</summary>
        static void LinkHudSlots(UiSkin skin)
        {
            if (skin.battleHud == null || skin.emptySlot == null) return;
            string path = AssetDatabase.GetAssetPath(skin.battleHud);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var hud = root.GetComponent<BattleHudView>(); bool changed = false;
                for (int i = 0; i < hud.slots.Length; i++)
                {
                    var old = hud.slots[i];
                    if (old == null || PrefabUtility.GetCorrespondingObjectFromSource(old) == skin.emptySlot) continue;
                    var inst = (GameObject)PrefabUtility.InstantiatePrefab(skin.emptySlot, old.transform.parent);
                    var a = (RectTransform)old.transform; var b = (RectTransform)inst.transform;
                    b.anchorMin = a.anchorMin; b.anchorMax = a.anchorMax; b.pivot = a.pivot; b.sizeDelta = a.sizeDelta; b.anchoredPosition = a.anchoredPosition;
                    b.SetSiblingIndex(a.GetSiblingIndex()); inst.name = old.name;
                    Object.DestroyImmediate(old); hud.slots[i] = inst; changed = true;
                }
                if (changed) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("LostZone/카드 프리팹을 기본 모양으로 되돌리기")]
        static void ResetCardLookMenu()
        {
            var skin = AssetDatabase.LoadAssetAtPath<UiSkin>(SkinPath);
            if (skin == null || skin.card == null) { Debug.LogWarning("스킨이나 카드 프리팹이 없다"); return; }
            if (!EditorUtility.DisplayDialog("카드 프리팹", "Card 프리팹의 글꼴, 크기, 색, 종류별 바탕 스프라이트를 기본값으로 되돌립니다. 자리와 구조는 그대로입니다.", "되돌리기", "취소")) return;
            Ui.Skin = skin; ResetCardLook(skin);
        }

        /// <summary>Card 프리팹 안의 CardView에 기본 모양을 써 넣는다(구조와 자리는 그대로).</summary>
        static void ResetCardLook(UiSkin skin)
        {
            string path = AssetDatabase.GetAssetPath(skin.card);
            var root = PrefabUtility.LoadPrefabContents(path);
            try { root.GetComponent<CardView>().ApplyDefaultLook(); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>마네킹 모델을 씬에 바로 놓을 수 있는 프리팹으로 만든다(없을 때만).</summary>
        static void MannequinPrefab()
        {
            const string model = ArtDir + "/Models/Characters/Mannequin/Mannequin.fbx", prefab = ArtDir + "/Prefabs/Characters/Mannequin.prefab";
            if (File.Exists(prefab)) return;
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(model);
            if (fbx == null) { Debug.LogWarning("마네킹 모델이 없다: " + model); return; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            go.name = "Mannequin";
            var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            PrefabUtility.SaveAsPrefabAsset(go, prefab);
            Object.DestroyImmediate(go);
        }

        static Sprite SpriteFile(string name, int size, float radius, int border)
        {
            string path = ArtDir + "/Sprites/UI/" + name + ".png";
            if (!File.Exists(path))
            {
                File.WriteAllBytes(path, Ui.ShapeTexture(size, radius).EncodeToPNG());
                AssetDatabase.ImportAsset(path);
                var im = (TextureImporter)AssetImporter.GetAtPath(path);
                im.textureType = TextureImporterType.Sprite; im.spriteImportMode = SpriteImportMode.Single; im.alphaIsTransparency = true;
                im.mipmapEnabled = false; im.spriteBorder = Vector4.one * border; im.spritePixelsPerUnit = 100;
                im.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>전투 씬에 놓을 팝업(스테이지 안에서 여는 것). 규칙은 로비 메뉴에서도 열어 양쪽에 둔다.</summary>
        static readonly string[] BattlePopups = { "Overlay ShowGearOverlay", "Overlay ShowRules", "Overlay ShowDeck", "Popup ShowEmergency" };
        static readonly string[] SharedPopups = { "Overlay ShowRules" };

        static bool IsPopup(GameObject p) { return p.name.StartsWith("Popup ") || p.name.StartsWith("Overlay "); }

        /// <summary>
        /// Boot(시작, GameRoot), Hub(로비 화면들), Battle(지도, 전투, 상점 등 스테이지 화면들) 세 씬을 만든다.
        /// 이미 있는 씬과 오브젝트는 건드리지 않고, 빠진 화면 틀만 더 놓는다.
        /// </summary>
        static void BuildSceneFrame(UiSkin skin)
        {
            if (!AssetDatabase.IsValidFolder(SceneDir)) AssetDatabase.CreateFolder("Assets", "Scenes");
            var screens = AssetDatabase.FindAssets("t:Prefab", new[] { ScreensDir }).Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToList();

            // Boot: GameRoot와 불러오는 동안 보이는 카메라
            var boot = OpenOrNew(BootPath);
            var gr = Object.FindAnyObjectByType<GameRoot>();
            if (gr == null) gr = new GameObject("LostZone").AddComponent<GameRoot>();
            if (gr.config == null) gr.config = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath);
            gr.skin = skin; gr.loadScenes = true;
            gr.canvas = null; gr.screenLayer = null; gr.overlayLayer = null; gr.battleStage = null;
            if (Object.FindAnyObjectByType<Camera>() == null)
            {
                var c = new GameObject("Boot Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
                c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = skin.background; c.orthographic = true; c.depth = -10;
            }
            EditorUtility.SetDirty(gr);
            EditorSceneManager.MarkSceneDirty(boot);
            EditorSceneManager.SaveScene(boot);

            Frame(HubPath, GameRoot.HubScene, skin, false, screens.Where(p => IsPopup(p) ? !BattlePopups.Contains(p.name) || SharedPopups.Contains(p.name) : p.name.StartsWith("Hub ")));
            Frame(BattlePath, GameRoot.BattleScene, skin, true, screens.Where(p => IsPopup(p) ? BattlePopups.Contains(p.name) : !p.name.StartsWith("Hub ")));

            // 예전 한 장짜리 씬은 지운다.
            if (File.Exists(OldScenePath)) AssetDatabase.DeleteAsset(OldScenePath);
            EditorBuildSettings.scenes = ScenePaths.Select(p => new EditorBuildSettingsScene(p, true))
                .Concat(EditorBuildSettings.scenes.Where(x => !ScenePaths.Contains(x.path) && x.path != OldScenePath)).ToArray();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootPath);
        }

        static UnityEngine.SceneManagement.Scene OpenOrNew(string path)
        {
            if (File.Exists(path)) return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(s, path);
            return s;
        }

        /// <summary>Hub나 Battle 씬: 맨 위 SceneFrame 아래에 카메라, 캔버스(배경, [전투 무대], 화면 층, 팝업 층), 화면 틀들.</summary>
        static void Frame(string path, string kind, UiSkin skin, bool stage, System.Collections.Generic.IEnumerable<GameObject> screens)
        {
            var scene = OpenOrNew(path);
            var f = Object.FindAnyObjectByType<SceneFrame>(FindObjectsInactive.Include);
            if (f == null) f = new GameObject(kind).AddComponent<SceneFrame>();
            f.kind = kind;
            if (f.cam == null)
            {
                var c = new GameObject("Camera", typeof(Camera)).GetComponent<Camera>();
                c.transform.SetParent(f.transform, false);
                c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = skin.background; c.orthographic = true;
                f.cam = c;
            }
            if (f.canvas == null)
            {
                var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                go.transform.SetParent(f.transform, false);
                var c = go.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = f.cam; c.planeDistance = 10;
                var sc = go.GetComponent<CanvasScaler>();
                sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(go.transform, false);
                var bgr = (RectTransform)bg.transform; bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.offsetMin = bgr.offsetMax = Vector2.zero;
                var img = bg.GetComponent<Image>(); img.color = skin.background; img.raycastTarget = false;
                f.canvas = c;
            }
            if (stage && f.battleStage == null && skin.battleStage != null)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(skin.battleStage, f.canvas.transform);
                st.name = "BattleStage"; st.SetActive(false);
                f.battleStage = st;
            }
            if (stage) Stage3DBuilder.Build(f);
            if (f.screenLayer == null) f.screenLayer = GameRoot.Layer(f.canvas.transform, "Screen");
            if (f.overlayLayer == null) f.overlayLayer = GameRoot.Layer(f.canvas.transform, "Overlay");
            foreach (var prefab in screens)
            {
                var parent = IsPopup(prefab) ? f.overlayLayer : f.screenLayer;
                if (parent.Find(prefab.name) != null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                inst.name = prefab.name; inst.SetActive(false);
            }
            // 그리는 순서: 배경, 전투 무대, 화면, 팝업
            if (f.battleStage != null && f.battleStage.transform.GetSiblingIndex() > f.screenLayer.GetSiblingIndex())
                f.battleStage.transform.SetSiblingIndex(f.screenLayer.GetSiblingIndex());
            f.overlayLayer.SetAsLastSibling();
            EditorUtility.SetDirty(f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
