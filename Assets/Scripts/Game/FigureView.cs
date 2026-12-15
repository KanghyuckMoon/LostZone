using UnityEngine;

namespace LostZone.Game
{
    /// <summary>캐릭터, 적 프리팹의 루트에 붙인다. 전투 몸짓에서 휘두를 팔과, 숨길 수 있는 동료를 가리킨다.</summary>
    public class FigureView : MonoBehaviour
    {
        [Tooltip("공격할 때 도는 부분(어깨가 축). 비워 두면 몸 전체만 움직인다")] public Transform arm;
        [Tooltip("캐릭터 옆의 작은 짐승. 캐릭터 화면처럼 혼자 서 있을 때는 숨긴다")] public GameObject companion;
    }
}
