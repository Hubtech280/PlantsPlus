using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace PlantsPlus.Core.Adventure
{
    // No save/progression writes here: native PrizeMgr owns completion.
    internal sealed class RewardSequence
    {
        private readonly int[] plants;
        private int index;
        private bool opened, completed;
        public RewardSequence(int[] plants) { this.plants=plants.Distinct().ToArray(); }
        public int CurrentPlant => plants.Length==0 ? -1 : plants[index];
        public bool TryOpen()
        {
            if(opened || completed || plants.Length==0) return false;
            opened=true;
            return true;
        }
        // 0 ignored, 1 next plant, 2 resume native completion exactly once.
        public int Continue()
        {
            if(!opened || completed) return 0;
            if(index+1<plants.Length) { index++; return 1; }
            completed=true;
            return 2;
        }
        public static bool EligibleLevel(int mode,bool passed,bool editing,bool allCards) =>
            (mode==0 || mode==8 || mode==10) && !passed && !editing && !allCards;
        public static int[] ClassicPlantsForLevel(int level) => level switch
        {
            // Installed 4.0.5.2 CheckIfPlantUnlock, RVA 0x66BF70, switch table
            // 0x66D39C. These are Fusion's unlocks, not classic PvZ's order.
            1=>new[]{2}, 2=>new[]{3}, 4=>new[]{4}, 5=>new[]{5},
            9=>new[]{6}, 10=>new[]{7}, 11=>new[]{8,239},
            13=>new[]{9}, 14=>new[]{10}, 15=>new[]{11},
            18=>new[]{12}, 19=>new[]{13}, 20=>new[]{14},
            21=>new[]{15}, 22=>new[]{16}, 23=>new[]{17}, 24=>new[]{18},
            27=>new[]{19}, 28=>new[]{20}, 29=>new[]{21},
            31=>new[]{22}, 32=>new[]{23}, 33=>new[]{24}, 34=>new[]{25},
            36=>new[]{26}, 37=>new[]{27}, 38=>new[]{28},
            39=>new[]{29}, 40=>new[]{30}, 41=>new[]{31}, 42=>new[]{32},
            45=>new[]{34,35},
            _=>Array.Empty<int>()
        };
        public static string ShortDescription(string text)
        {
            string plain=Regex.Replace(text??"", "<[^>]*>", "");
            string first=plain.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                .Select(line=>line.Trim()).FirstOrDefault(line=>line.Length>0)??"";
            return first.Length<=260 ? first : first.Substring(0,259)+"…";
        }
    }
}
