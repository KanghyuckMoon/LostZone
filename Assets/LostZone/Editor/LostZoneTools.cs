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
        const string ConfigPath = "Assets/LostZone/Resources/LostZoneConfig.asset", ScenePath = "Assets/LostZone/Scenes/LostZone.unity";

        [MenuItem("LostZone/게임 씬 열기")]
        static void OpenScene() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath); }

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
                var r = BuildPipeline.BuildPlayer(new[] { ScenePath }, "Builds/LostZone/LostZone.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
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
            if (!File.Exists(ScenePath))
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
                new GameObject("LostZone").AddComponent<GameRoot>().config = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath);
                EditorSceneManager.SaveScene(s, ScenePath);
            }
            if (EditorBuildSettings.scenes.All(x => x.path != ScenePath))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes).ToArray();
            AssetDatabase.SaveAssets();
        }

        // ---------- 그래픽: 프리팹, 스킨, 씬 틀 ----------
        const string ScreensDir = "Assets/LostZone/Art/Screens";
        const string ArtDir = "Assets/LostZone/Art", SkinPath = "Assets/LostZone/Resources/LostZoneSkin.asset";

        /// <summary>
        /// 코드가 그리던 기본 모양을 프리팹으로 굽고, 스킨 에셋에 연결하고, 씬에 화면 틀을 배치한다.
        /// 이미 있는 스프라이트, 프리팹, 씬 오브젝트는 덮어쓰지 않으므로 고친 그래픽은 그대로 남는다.
        /// 새 캐릭터나 적을 추가했을 때 다시 실행하면 빠진 것만 만든다.
        /// </summary>
        [MenuItem("LostZone/그래픽 프리팹과 씬 틀 만들기 (빠진 것만)")]
        public static void BuildGraphics()
        {
            foreach (var d in new[] { ArtDir, ArtDir + "/Sprites", ArtDir + "/Prefabs", ArtDir + "/Prefabs/UI", ArtDir + "/Prefabs/Effects", ArtDir + "/Prefabs/Characters", ArtDir + "/Prefabs/Enemies", ScreensDir, ArtDir + "/Fonts" })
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
                if (skin.floatText == null) skin.floatText = Bake(ArtDir + "/Prefabs/Effects/FloatText.prefab", () =>
                {
                    var t = Ui.Label(bake, 0, 0, 260, 90, "-3", 46, Ui.Bad, TextAnchor.MiddleCenter, true); t.name = "FloatText";
                    t.gameObject.AddComponent<Outline>().effectDistance = new Vector2(3, -3); return t.gameObject;
                });
                if (skin.slash == null) skin.slash = Bake(ArtDir + "/Prefabs/Effects/Slash.prefab", () => { var g = Ui.Rect(bake, "Slash", 0, 0, 0, 0); GameRoot.BuildSlash(g); return g.gameObject; });
                if (skin.guardPiece == null) skin.guardPiece = Bake(ArtDir + "/Prefabs/Effects/GuardPiece.prefab", () => { var i = Ui.Round(bake, 0, 0, 40, 60, new Color(0.62f, 0.86f, 1f, 0.8f)); i.name = "GuardPiece"; return i.gameObject; });
                if (skin.battleStage == null) skin.battleStage = Bake(ArtDir + "/Prefabs/UI/BattleStage.prefab", () => GameRoot.BuildBattleStage(bake));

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

        static Sprite SpriteFile(string name, int size, float radius, int border)
        {
            string path = ArtDir + "/Sprites/" + name + ".png";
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

        /// <summary>게임 씬에 카메라, 캔버스, 배경, 전투 무대, 화면 층을 미리 둔다. 이미 연결된 것은 건드리지 않는다.</summary>
        static void BuildSceneFrame(UiSkin skin)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var gr = Object.FindAnyObjectByType<GameRoot>();
            if (gr == null) { gr = new GameObject("LostZone").AddComponent<GameRoot>(); gr.config = AssetDatabase.LoadAssetAtPath<LostZoneConfig>(ConfigPath); }
            gr.skin = skin;
            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam == null) cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" }.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = skin.background; cam.orthographic = true;
            if (gr.canvas == null)
            {
                var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                go.transform.SetParent(gr.transform, false);
                var c = go.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 10;
                var sc = go.GetComponent<CanvasScaler>();
                sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(go.transform, false);
                var bgr = (RectTransform)bg.transform; bgr.anchorMin = Vector2.zero; bgr.anchorMax = Vector2.one; bgr.offsetMin = bgr.offsetMax = Vector2.zero;
                var img = bg.GetComponent<Image>(); img.color = skin.background; img.raycastTarget = false;
                gr.canvas = c;
            }
            if (gr.battleStage == null && skin.battleStage != null)
            {
                var st = (GameObject)PrefabUtility.InstantiatePrefab(skin.battleStage, gr.canvas.transform);
                st.name = "BattleStage"; st.SetActive(false);
                gr.battleStage = st;
            }
            if (gr.screenLayer == null) gr.screenLayer = GameRoot.Layer(gr.canvas.transform, "Screen");
            if (gr.overlayLayer == null) gr.overlayLayer = GameRoot.Layer(gr.canvas.transform, "Overlay");
            if (gr.battleStage != null) gr.battleStage.transform.SetSiblingIndex(gr.screenLayer.GetSiblingIndex()); // 무대는 화면 층 뒤
            // 구워 둔 화면 틀을 층 아래에 놓는다(이미 있는 것은 그대로).
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { ScreensDir }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                bool pop = prefab.name.StartsWith("Popup ") || prefab.name.StartsWith("Overlay ");
                var parent = pop ? gr.overlayLayer : gr.screenLayer;
                if (parent.Find(prefab.name) != null) continue;
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                inst.name = prefab.name; inst.SetActive(false);
            }
            // 그리는 순서: 배경, 전투 무대, 화면, 팝업
            if (gr.battleStage != null) gr.battleStage.transform.SetSiblingIndex(gr.screenLayer.GetSiblingIndex());
            gr.overlayLayer.SetAsLastSibling();
            EditorUtility.SetDirty(gr);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
