using System;
using System.Collections.Generic;

namespace LostZone.Core
{
    /// <summary>재료 계열. 장비 부위마다 쓰는 계열이 다르다. 전설 재료는 계열이 없다.</summary>
    public enum MatLine { Metal, Electronic, Fabric, Beast }

    /// <summary>재료 18종. 번호는 계열 x 4 + 등급이고, 마지막 둘이 전설이다. 개수는 int[Count]로 든다.</summary>
    public static class Mats
    {
        public const int Count = 18, Grades = 4, Core = 16, Lord = 17;
        static readonly string[] names =
        {
            "고철 조각", "강철 판재", "장갑판 파편", "경화 합금",
            "끊어진 전선", "구리 코일", "전자 회로", "신호 처리기",
            "낡은 천", "합성 섬유", "충격 흡수재", "방탄 직물",
            "질긴 가죽", "야수 힘줄", "맹수 송곳니", "변이 심장",
            "심층 핵", "군주의 파편"
        };
        public static readonly string[] Lines = { "금속", "전자", "섬유", "야수" };
        static readonly string[] grades = { "일반", "고급", "희귀", "영웅", "전설" };

        public static string Name(int m) { return names[m]; }
        public static int Id(MatLine l, int grade) { return (int)l * Grades + grade; }
        public static bool Legend(int m) { return m >= Core; }
        public static int Grade(int m) { return Legend(m) ? Grades : m % Grades; }
        /// <summary>재료 랭크: 계열 재료 1~4랭크, 심층 핵 5랭크, 군주의 파편 6랭크</summary>
        public static int Rank(int m) { return m == Core ? 5 : m == Lord ? 6 : m % Grades + 1; }
        public static string GradeName(int m) { return Rank(m) + "랭크"; }
        public static MatLine Line(EquipSlot s)
        {
            switch (s)
            {
                case EquipSlot.Body: return MatLine.Metal;
                case EquipSlot.Head: return MatLine.Electronic;
                case EquipSlot.LeftArm: case EquipSlot.RightArm: return MatLine.Fabric;
                default: return MatLine.Beast;
            }
        }

        public static void Add(int[] to, int[] from) { for (int i = 0; i < Count; i++) to[i] += from[i]; }
        public static int Total(int[] m) { int n = 0; foreach (var x in m) n += x; return n; }
        public static bool Covers(int[] have, int[] cost) { for (int i = 0; i < Count; i++) if (have[i] < cost[i]) return false; return true; }
        /// <summary>"낡은 천 2, 심층 핵 1". 없으면 빈 문자열.</summary>
        public static string Text(int[] m)
        {
            var l = new List<string>();
            for (int i = Count - 1; i >= 0; i--) if (m[i] > 0) l.Add(names[i] + " " + m[i]);
            return string.Join(", ", l);
        }
    }

    /// <summary>장비 성급별 연구와 제작 조건.</summary>
    [Serializable]
    public class CraftTuning
    {
        /// <summary>장비 부위의 계열 재료: 일반, 고급, 희귀, 영웅</summary>
        public int[] mats = new int[Mats.Grades];
        public int core, lord;
        /// <summary>설계도 연구에 드는 연구 자료와 날짜, 필요한 연구소 단계</summary>
        public int notes, lab;
        /// <summary>설계도 연구 시간(분, 현실 시간)</summary>
        public int minutes = 30;
    }

    public enum Facility { Lab, Reroll, Clinic, Camp, Bench }

    [Serializable]
    public class FacilityTuning
    {
        public string name = "", text = "";
        /// <summary>1단계부터의 연구 자료. 0이면 처음부터 열려 있다. 걸리는 날은 단계 수와 같다.</summary>
        public int[] cost = new int[0];
        /// <summary>단계마다 더해지는 효과 수치</summary>
        public int perLevel = 1;
        /// <summary>필요한 연구소 단계</summary>
        public int lab;
    }
}
