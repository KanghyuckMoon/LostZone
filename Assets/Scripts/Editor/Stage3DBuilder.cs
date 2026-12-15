using System.IO;
using LostZone.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace LostZone.EditorTools
{
    /// <summary>
    /// Battle 씬에 3D 전투 무대를 놓는다(없을 때만). 원형 홀, 바닥 문양, 벽과 기둥, 샹들리에, 조명, 두 마네킹, 무대 카메라.
    /// 놓인 뒤에는 씬에서 직접 고치면 된다. 다시 만들려면 씬의 Stage3D 오브젝트를 지우고 메뉴를 다시 실행한다.
    /// </summary>
    public static class Stage3DBuilder
    {
        const string MatDir = "Assets/Art/Materials/Environment", ActorMatDir = "Assets/Art/Materials/Characters";
        const string MannequinPrefab = "Assets/Art/Prefabs/Characters/Mannequin.prefab";
        static readonly Vector3 Origin = new Vector3(0, -100, 0); // UI 카메라(원점 근처)에 잡히지 않게 멀리 둔다

        public static void Build(SceneFrame f)
        {
            if (f.stage3D != null) return;
            var mannequin = AssetDatabase.LoadAssetAtPath<GameObject>(MannequinPrefab);
            if (mannequin == null) { Debug.LogWarning("마네킹 프리팹이 없어 3D 무대를 만들지 않았다"); return; }

            var root = new GameObject("Stage3D");
            root.transform.SetParent(f.transform, false);
            root.transform.position = Origin;
            var st = root.AddComponent<BattleStage3D>();

            // ---------- 재질 ----------
            var marble = Mat("Floor_Marble", new Color(0.13f, 0.12f, 0.11f), 0.15f, 0.82f);
            var gold = Mat("Trim_Gold", new Color(0.78f, 0.60f, 0.26f), 0.9f, 0.55f);
            var goldDim = Mat("Emblem_Gold", new Color(0.55f, 0.43f, 0.20f), 0.8f, 0.45f);
            var wall = Mat("Wall_Panel", new Color(0.16f, 0.15f, 0.16f), 0.1f, 0.35f);
            var wallLit = Mat("Wall_Lattice", new Color(0.40f, 0.33f, 0.20f), 0.6f, 0.4f, new Color(0.25f, 0.17f, 0.05f));
            var dark = Mat("Pillar_Dark", new Color(0.09f, 0.09f, 0.10f), 0.2f, 0.6f);
            var glow = Mat("Lamp_Glow", new Color(1f, 0.85f, 0.55f), 0f, 0.5f, new Color(3f, 2.2f, 1.1f));
            var actorMat = Mat("Mannequin_Actor", new Color(0.78f, 0.70f, 0.60f), 0f, 0.45f, Color.black, ActorMatDir);

            // ---------- 홀 ----------
            var hall = Child(root.transform, "Hall");
            Prim(hall, "Floor", PrimitiveType.Cylinder, new Vector3(0, -0.05f, 3), new Vector3(30, 0.05f, 30), marble);
            Prim(hall, "EmblemRing", PrimitiveType.Cylinder, new Vector3(0, 0.002f, 3), new Vector3(9.2f, 0.002f, 9.2f), gold);
            Prim(hall, "EmblemInner", PrimitiveType.Cylinder, new Vector3(0, 0.004f, 3), new Vector3(8.6f, 0.002f, 8.6f), marble);
            Prim(hall, "EmblemCore", PrimitiveType.Cylinder, new Vector3(0, 0.006f, 3), new Vector3(5.2f, 0.002f, 5.2f), goldDim);
            Prim(hall, "EmblemCoreInner", PrimitiveType.Cylinder, new Vector3(0, 0.008f, 3), new Vector3(4.6f, 0.002f, 4.6f), marble);
            for (int i = 0; i < 8; i++) // 방사형 금색 띠
            {
                float ang = i * 45f; var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var bar = Prim(hall, "EmblemSpoke " + i, PrimitiveType.Cube, new Vector3(0, 0.007f, 3) + dir * 3.45f, new Vector3(0.14f, 0.004f, 1.2f), gold);
                bar.transform.localRotation = Quaternion.Euler(0, ang, 0);
            }
            // 뒤쪽 반원 벽, 격자 패널, 기둥
            const float R = 12; const int N = 14;
            for (int i = 0; i < N; i++)
            {
                float ang = -100 + i * (200f / (N - 1)); var dir = Quaternion.Euler(0, ang, 0) * Vector3.forward;
                var pos = new Vector3(0, 0, 3) + dir * R; var rot = Quaternion.LookRotation(-dir);
                var panel = Prim(hall, "Wall " + i, PrimitiveType.Cube, pos + Vector3.up * 3.2f, new Vector3(5.6f, 6.4f, 0.3f), wall); panel.transform.localRotation = rot;
                var lattice = Prim(hall, "Lattice " + i, PrimitiveType.Cube, pos - dir * 0.17f + Vector3.up * 2.6f, new Vector3(3.6f, 3.4f, 0.05f), wallLit); lattice.transform.localRotation = rot;
                var trim = Prim(hall, "Trim " + i, PrimitiveType.Cube, pos - dir * 0.2f + Vector3.up * 0.9f, new Vector3(5.6f, 0.08f, 0.06f), gold); trim.transform.localRotation = rot;
                var cornice = Prim(hall, "Cornice " + i, PrimitiveType.Cube, pos - dir * 0.2f + Vector3.up * 5.0f, new Vector3(5.6f, 0.12f, 0.08f), gold); cornice.transform.localRotation = rot;
                var edge = Quaternion.Euler(0, ang + 100f / (N - 1), 0) * Vector3.forward;
                if (i < N - 1)
                {
                    var pillar = Prim(hall, "Pillar " + i, PrimitiveType.Cylinder, new Vector3(0, 0, 3) + edge * (R - 0.5f) + Vector3.up * 3.2f, new Vector3(0.7f, 3.2f, 0.7f), dark);
                    Prim(hall, "PillarCap " + i, PrimitiveType.Cylinder, new Vector3(0, 0, 3) + edge * (R - 0.5f) + Vector3.up * 6.35f, new Vector3(0.95f, 0.08f, 0.95f), gold);
                    Prim(hall, "PillarBase " + i, PrimitiveType.Cylinder, new Vector3(0, 0, 3) + edge * (R - 0.5f) + Vector3.up * 0.1f, new Vector3(0.95f, 0.1f, 0.95f), gold);
                }
            }
            // 샹들리에
            var ch = Child(hall, "Chandelier"); ch.localPosition = new Vector3(0, 6.2f, 6.5f);
            Prim(ch, "Crown", PrimitiveType.Cylinder, Vector3.zero, new Vector3(2.6f, 0.06f, 2.6f), gold);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 10 + ring * 4; i++)
                {
                    float r = 0.5f + ring * 0.45f; var d = Quaternion.Euler(0, i * 360f / (10 + ring * 4), 0) * Vector3.forward;
                    Prim(ch, "Drop", PrimitiveType.Sphere, d * r + Vector3.down * (0.3f + ring * 0.35f), Vector3.one * 0.14f, glow);
                }

            // ---------- 조명 ----------
            var lights = Child(root.transform, "Lights");
            var sun = Light(lights, "Key", LightType.Directional, new Color(1f, 0.92f, 0.8f), 1.1f, 0);
            sun.transform.localRotation = Quaternion.Euler(48, 25, 0); sun.shadows = LightShadows.Soft;
            Light(lights, "Chandelier", LightType.Point, new Color(1f, 0.82f, 0.55f), 22, 16).transform.localPosition = new Vector3(0, 5.2f, 6.5f);
            Light(lights, "Fill", LightType.Point, new Color(0.85f, 0.8f, 0.75f), 4, 12).transform.localPosition = new Vector3(-5, 3, -2);
            for (int i = 0; i < 5; i++)
            {
                var d = Quaternion.Euler(0, -80 + i * 40, 0) * Vector3.forward;
                Light(lights, "Wall " + i, LightType.Point, new Color(1f, 0.7f, 0.35f), 5, 7).transform.localPosition = new Vector3(0, 2.5f, 3) + d * (R - 1.5f);
            }
            var spot = Light(lights, "EnemySpot", LightType.Spot, new Color(1f, 0.93f, 0.85f), 40, 14);
            spot.spotAngle = 34; spot.transform.localPosition = new Vector3(1.0f, 7, 3.4f);
            spot.transform.localRotation = Quaternion.LookRotation(new Vector3(1.45f, 0.4f, 5.75f) - spot.transform.localPosition);

            // ---------- 마네킹 ----------
            // 내 캐릭터는 카메라 바로 앞 왼쪽에서 등을 보이고, 적은 홀 가운데 맞은편에 선다
            var me = new Vector3(-1.4f, 0, -0.8f); var foe = new Vector3(1.45f, 0, 5.75f);
            st.actors[0] = Actor(root.transform, mannequin, "Player", me, foe, actorMat);
            st.actors[1] = Actor(root.transform, mannequin, "Enemy", foe, me, actorMat);

            // ---------- 카메라 ----------
            var camGo = new GameObject("StageCamera", typeof(Camera));
            camGo.transform.SetParent(root.transform, false);
            var cam = camGo.GetComponent<Camera>();
            cam.transform.localPosition = new Vector3(-1.12f, 1.91f, -2.23f);
            cam.transform.localRotation = Quaternion.LookRotation(new Vector3(-0.72f, 1.15f, 4f) - cam.transform.localPosition);
            cam.fieldOfView = 48; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            cam.depth = -20;
            st.stageCamera = cam;

            // ---------- UI에 깔 그림 ----------
            var bg = f.canvas.transform.Find("Background");
            var vgo = new GameObject("Stage3DView", typeof(RectTransform), typeof(RawImage));
            vgo.transform.SetParent(f.canvas.transform, false);
            vgo.transform.SetSiblingIndex(bg != null ? bg.GetSiblingIndex() + 1 : 0);
            var vr = (RectTransform)vgo.transform; vr.anchorMin = Vector2.zero; vr.anchorMax = Vector2.one; vr.offsetMin = vr.offsetMax = Vector2.zero;
            var raw = vgo.GetComponent<RawImage>(); raw.raycastTarget = false;
            vgo.SetActive(false);
            st.view = raw;

            root.SetActive(false);
            f.stage3D = st;
        }

        static Animator Actor(Transform parent, GameObject prefab, string name, Vector3 pos, Vector3 lookAt, Material m)
        {
            // 자리와 방향은 바깥 오브젝트가 맡고, 모델(프리팹)은 가져온 그대로 그 안에 둔다
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = pos;
            var d = lookAt - pos; d.y = 0;
            holder.localRotation = Quaternion.LookRotation(d.normalized);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder);
            go.name = "Mannequin";
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.On; }
            return go.GetComponent<Animator>();
        }

        static Transform Child(Transform p, string name)
        {
            var t = new GameObject(name).transform; t.SetParent(p, false); return t;
        }

        static GameObject Prim(Transform p, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material m)
        {
            var g = GameObject.CreatePrimitive(type);
            g.name = name; g.transform.SetParent(p, false);
            g.transform.localPosition = pos; g.transform.localScale = scale;
            Object.DestroyImmediate(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = m;
            return g;
        }

        static Light Light(Transform p, string name, LightType type, Color c, float intensity, float range)
        {
            var l = new GameObject(name, typeof(Light)).GetComponent<Light>();
            l.transform.SetParent(p, false);
            l.type = type; l.color = c; l.intensity = intensity; if (range > 0) l.range = range;
            return l;
        }

        static Material Mat(string name, Color c, float metal, float smooth, Color emission = default, string dir = MatDir)
        {
            string path = dir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", c); m.color = c;
            m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; }
            else { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
            Directory.CreateDirectory(dir);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }
    }
}
