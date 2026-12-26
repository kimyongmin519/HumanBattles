using System;
using System.Collections.Generic;

namespace Units
{
    public class UnitDeck
    {
        public const int Capacity = 3;
        private readonly List<int> _unitIds = new();
        public IReadOnlyList<int> UnitIds => _unitIds;

        public UnitDeck() { }

        public UnitDeck(IEnumerable<int> unitIds)
        {
            foreach (int id in unitIds)
                if (!TryAdd(id)) throw new ArgumentException("올바른 유닛을 최대 3개까지 중복 없이 선택해주세요.");
        }

        public bool Contains(int id) => _unitIds.Contains(id);

        public bool TryAdd(int id)
        {
            if (id <= 0 || _unitIds.Count >= Capacity || Contains(id)) return false;
            _unitIds.Add(id);
            return true;
        }

        public void RemoveAt(int index) => _unitIds.RemoveAt(index);
    }
}
