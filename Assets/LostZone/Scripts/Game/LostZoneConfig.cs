using LostZone.Core;
using UnityEngine;

namespace LostZone.Game
{
    /// <summary>카드, 장비, 적, 맵, 보상, 결손의 모든 수치. 인스펙터에서 고치고 바로 플레이한다.</summary>
    [CreateAssetMenu(menuName = "LostZone/Config", fileName = "LostZoneConfig")]
    public class LostZoneConfig : ScriptableObject
    {
        public GameData data = new GameData();
    }
}
