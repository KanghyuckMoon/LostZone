using UnityEngine;
using UnityEngine.UI;

namespace LostZone.Game
{
    /// <summary>
    /// Battle 씬의 3D 전투 무대. 무대 전용 카메라가 그린 그림을 UI 맨 뒤의 RawImage(view)에 깔고,
    /// 그 위에 기존 UI(카드, 체력바, 버튼)를 그대로 그린다.
    /// 무대(홀, 바닥, 조명)와 두 마네킹은 씬에 미리 놓여 있다. 위치, 카메라 구도, 색은 씬에서 고치면 된다.
    /// 동작(공격, 막기, 피격, 쓰러짐, 숨쉬기)은 휴머노이드 뼈를 코드로 돌려서 만든다. 나중에 애니메이션 클립으로 바꿀 수 있다.
    /// </summary>
    public class BattleStage3D : MonoBehaviour
    {
        public enum Pose { Attack, Guard, Break, Hit }

        [Tooltip("무대를 찍는 카메라. 그림은 view에 깔린다")] public Camera stageCamera;
        [Tooltip("캔버스 맨 뒤(배경 바로 위)의 RawImage")] public RawImage view;
        [Tooltip("0: 내 캐릭터, 1: 적. 마네킹의 Animator(자리와 방향은 그 부모 오브젝트)")] public Animator[] actors = new Animator[2];
        [Tooltip("적의 크기: 약한 적, 위험, 절망, 보스")] public float[] tierScale = { 0.92f, 1.0f, 1.12f, 1.28f };
        [Tooltip("적 마네킹 색: 약한 적, 위험, 절망, 보스")] public Color[] enemyTint = { new Color(0.55f, 0.47f, 0.42f), new Color(0.58f, 0.30f, 0.26f), new Color(0.38f, 0.22f, 0.42f), new Color(0.20f, 0.18f, 0.22f) };
        [Tooltip("공격할 때 앞으로 뛰어드는 거리(m)")] public float lunge = 1.4f;
        [Tooltip("내 마네킹 기본 색(나무색). 캐릭터 색을 playerTintAmount만큼 섞는다")] public Color playerBase = new Color(0.78f, 0.70f, 0.60f);
        [Range(0, 1)] public float playerTintAmount = 0.4f;

        public float speed = 1;
        RenderTexture rt;
        Actor[] a;

        class Actor
        {
            public Animator an;
            public Transform root, spine, chest, head, lArm, rArm, lFore, rFore;
            public Vector3 home; public Quaternion homeRot; public Vector3 baseScale;
            public Transform[] bones; public Quaternion[] rest;
            public Pose pose; public float t = 1, dur = 1; public bool fallen; public float fall;
            public Renderer[] rends; public MaterialPropertyBlock mpb = new MaterialPropertyBlock(); public float flash;
            public Color tint = Color.white;
        }

        void Setup()
        {
            if (a != null) return;
            a = new Actor[2];
            for (int i = 0; i < 2; i++)
            {
                var an = actors[i]; if (an == null) continue;
                var t = an.transform.parent != null && an.transform.parent != transform ? an.transform.parent : an.transform; // 자리를 맡는 바깥 오브젝트
                var x = new Actor { an = an, root = t, home = t.localPosition, homeRot = t.localRotation, baseScale = t.localScale };
                x.spine = an.GetBoneTransform(HumanBodyBones.Spine); x.chest = an.GetBoneTransform(HumanBodyBones.Chest); x.head = an.GetBoneTransform(HumanBodyBones.Head);
                x.lArm = an.GetBoneTransform(HumanBodyBones.LeftUpperArm); x.rArm = an.GetBoneTransform(HumanBodyBones.RightUpperArm);
                x.lFore = an.GetBoneTransform(HumanBodyBones.LeftLowerArm); x.rFore = an.GetBoneTransform(HumanBodyBones.RightLowerArm);
                an.enabled = false; // 컨트롤러 없이 뼈를 직접 돌린다
                // T포즈에서 팔을 내린다
                ArmDown(x, x.lArm, x.lFore, -1); ArmDown(x, x.rArm, x.rFore, 1);
                x.bones = new[] { x.spine, x.chest, x.head, x.lArm, x.rArm, x.lFore, x.rFore };
                x.rest = new Quaternion[x.bones.Length];
                for (int b = 0; b < x.bones.Length; b++) if (x.bones[b] != null) x.rest[b] = x.bones[b].localRotation;
                x.rends = an.GetComponentsInChildren<Renderer>();
                a[i] = x;
            }
        }

        static void ArmDown(Actor x, Transform upper, Transform lower, float side)
        {
            if (upper == null || lower == null) return;
            var hand = lower.childCount > 0 ? lower.GetChild(0) : null;
            var dir = lower.position - upper.position;
            var want = -x.root.up * 0.94f + x.root.right * 0.2f * side + x.root.forward * 0.05f;
            upper.rotation = Quaternion.FromToRotation(dir, want) * upper.rotation;
            if (hand != null)
            {
                var d2 = hand.position - lower.position;
                lower.rotation = Quaternion.FromToRotation(d2, -x.root.up * 0.9f + x.root.forward * 0.35f) * lower.rotation;
            }
        }

        /// <summary>전투 준비, 전투 화면에서 무대를 켠다. 씬에서는 무대와 view가 꺼진 채로 놓여 있다.</summary>
        public void Show(int enemyTier, Color playerTint)
        {
            gameObject.SetActive(true);
            Setup();
            if (rt == null || rt.width != 1920)
            {
                rt = new RenderTexture(1920, 1080, 24) { name = "BattleStage3D", antiAliasing = 4 };
                stageCamera.targetTexture = rt; stageCamera.aspect = 16f / 9f;
                view.texture = rt;
            }
            view.gameObject.SetActive(true);
            for (int i = 0; i < 2; i++)
            {
                var x = a[i]; if (x == null) continue;
                x.fallen = false; x.fall = 0; x.t = 1; x.flash = 0;
                x.root.localPosition = x.home; x.root.localRotation = x.homeRot;
                x.root.localScale = i == 1 ? x.baseScale * tierScale[Mathf.Clamp(enemyTier, 0, tierScale.Length - 1)] : x.baseScale;
                x.tint = i == 0 ? Color.Lerp(playerBase, playerTint, playerTintAmount) : enemyTint[Mathf.Clamp(enemyTier, 0, enemyTint.Length - 1)];
                Paint(x);
            }
        }

        public void Hide()
        {
            if (view != null) view.gameObject.SetActive(false);
            gameObject.SetActive(false);
        }

        public void Act(int side, Pose pose)
        {
            if (a == null || a[side] == null) return;
            var x = a[side];
            x.pose = pose; x.t = 0; x.dur = pose == Pose.Attack ? 0.55f : pose == Pose.Guard ? 0.4f : 0.65f;
            if (pose == Pose.Hit || pose == Pose.Break) x.flash = 1;
        }

        public void Fall(int side) { if (a != null && a[side] != null) { a[side].fallen = true; a[side].t = 1; } }

        void Paint(Actor x)
        {
            var e = new Color(1, 0.35f, 0.25f) * x.flash * 2.5f;
            foreach (var r in x.rends)
            {
                r.GetPropertyBlock(x.mpb);
                x.mpb.SetColor("_BaseColor", x.tint); x.mpb.SetColor("_EmissionColor", e);
                r.SetPropertyBlock(x.mpb);
            }
        }

        void LateUpdate()
        {
            if (a == null) return;
            float dt = Time.deltaTime * speed;
            for (int i = 0; i < 2; i++)
            {
                var x = a[i]; if (x == null) continue;
                for (int b = 0; b < x.bones.Length; b++) if (x.bones[b] != null) x.bones[b].localRotation = x.rest[b];
                var fwd = x.homeRot * Vector3.forward; var right = x.homeRot * Vector3.right;
                float move = 0, lean = 0, arm = 0, armL = 0, bob = 0;
                if (x.t < 1)
                {
                    x.t = Mathf.Min(1, x.t + dt / x.dur); float s = x.t;
                    switch (x.pose)
                    {
                        case Pose.Attack: // 움츠렸다가 뛰어들며 휘두르고 돌아온다
                            if (s < 0.3f) { float k = s / 0.3f; move = -0.15f * k; lean = -8 * k; arm = -45 * k; }
                            else if (s < 0.55f) { float k = (s - 0.3f) / 0.25f; move = -0.15f + (lunge + 0.15f) * k; lean = -8 + 26 * k; arm = -45 + 175 * k; }
                            else { float k = (s - 0.55f) / 0.45f; move = lunge * (1 - k); lean = 18 * (1 - k); arm = 130 * (1 - k); }
                            break;
                        case Pose.Guard: { float w = Mathf.Sin(s * Mathf.PI); move = -0.15f * w; lean = -6 * w; arm = 85 * w; armL = 85 * w; } break;
                        case Pose.Break: { float w = Mathf.Sin(s * Mathf.PI); move = -0.45f * w; lean = -14 * w + 10 * Mathf.Sin(s * 18) * (1 - s); arm = 85 * (1 - s); armL = 40 * w; } break;
                        default: { float w = Mathf.Sin(s * Mathf.PI); move = -0.6f * w; lean = -22 * w; arm = -30 * w; armL = -30 * w; } break;
                    }
                }
                else bob = Mathf.Sin(Time.time * 2.2f + i * 1.7f);
                x.flash = Mathf.Max(0, x.flash - dt * 3);
                if (x.fallen) x.fall = Mathf.Min(1, x.fall + dt * 2.2f);
                x.root.localPosition = x.home + fwd * move + Vector3.down * 0.12f * x.fall;
                x.root.localRotation = Quaternion.AngleAxis(-82 * EaseOut(x.fall), right) * x.homeRot;
                // 뼈: 월드 축 기준으로 돌린다(모델의 뼈 축 방향과 상관없이 같은 뜻이 되게)
                var wRight = x.root.right;
                if (x.spine != null) x.spine.rotation = Quaternion.AngleAxis(lean * 0.6f + bob * 1.2f, wRight) * x.spine.rotation;
                if (x.chest != null) x.chest.rotation = Quaternion.AngleAxis(lean * 0.4f + bob * 0.8f, wRight) * x.chest.rotation;
                if (x.rArm != null) x.rArm.rotation = Quaternion.AngleAxis(-arm, wRight) * x.rArm.rotation;
                if (x.lArm != null) x.lArm.rotation = Quaternion.AngleAxis(-armL, wRight) * x.lArm.rotation;
                if (x.head != null) x.head.rotation = Quaternion.AngleAxis(-lean * 0.3f, wRight) * x.head.rotation;
                Paint(x);
            }
        }

        static float EaseOut(float s) { return 1 - (1 - s) * (1 - s); }

        void OnDestroy() { if (rt != null) rt.Release(); }
    }
}
