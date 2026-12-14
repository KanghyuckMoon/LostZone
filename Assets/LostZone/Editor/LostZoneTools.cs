using System.IO;
using System.Linq;
using LostZone.Core;
using LostZone.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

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
    }
}
