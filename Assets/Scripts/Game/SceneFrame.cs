using UnityEngine;
using UnityEngine.SceneManagement;

namespace LostZone.Game
{
    /// <summary>
    /// Hub 씬과 Battle 씬의 맨 위 오브젝트. 그 씬의 카메라, 캔버스, 화면 층을 GameRoot(Boot 씬)에 알려 준다.
    /// Boot 씬이 Hub, Battle 씬을 함께 불러 두고, 화면에 따라 한쪽만 켠다.
    /// 에디터에서 Hub나 Battle 씬만 열고 실행해도 Boot 씬을 불러 정상 시작한다.
    /// </summary>
    public class SceneFrame : MonoBehaviour
    {
        [Tooltip("Hub 또는 Battle")] public string kind;
        public Camera cam;
        public Canvas canvas;
        [Tooltip("화면 틀들이 놓인 층")] public RectTransform screenLayer;
        [Tooltip("팝업 틀들이 놓인 층")] public RectTransform overlayLayer;
        [Tooltip("전투 무대(Battle 씬만)")] public GameObject battleStage;
        [Tooltip("3D 전투 무대(Battle 씬만)")] public BattleStage3D stage3D;

        static bool booting;

        void Start()
        {
            if (booting || FindAnyObjectByType<GameRoot>() != null) return;
            booting = true; // Boot 씬 없이 이 씬만 열고 실행했다
            SceneManager.LoadScene(GameRoot.BootScene, LoadSceneMode.Additive);
        }

        void OnDestroy() { booting = false; }
    }
}
