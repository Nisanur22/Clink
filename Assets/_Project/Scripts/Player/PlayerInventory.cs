// AI-assisted: Claude (Anthropic), 2026-11-25. Reviewed by: Bünyamin.
using System;
using Clink.Core;
using UnityEngine;

namespace Clink.Player
{
    public class PlayerInventory : MonoBehaviour
    {
        public int Scraps { get; private set; }
        public int Cells { get; private set; }
        public int MaxScraps => GameTuning.Get().maxScrapsCarried;
        public event Action OnChanged;

        public bool TryAddScrap()
        {
            if (Scraps >= MaxScraps) return false;
            Scraps++;
            OnChanged?.Invoke();
            return true;
        }

        public bool TryUseScrap()
        {
            if (Scraps <= 0) return false;
            Scraps--;
            OnChanged?.Invoke();
            return true;
        }

        public void AddCell() { Cells++; OnChanged?.Invoke(); }
        public void SetCells(int n) { Cells = Mathf.Max(0, n); OnChanged?.Invoke(); }
        public void SetScraps(int n) { Scraps = Mathf.Clamp(n, 0, MaxScraps); OnChanged?.Invoke(); }

        /// <summary>Hands every carried cell over (exit panel).</summary>
        public int TakeAllCells()
        {
            int n = Cells;
            Cells = 0;
            OnChanged?.Invoke();
            return n;
        }
    }
}
