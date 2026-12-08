namespace Echoheart.World
{
    /// <summary>Four independent rewards. Boss order never changes access or payout.</summary>
    public sealed class Merged2Progress
    {
        private int _mask;
        public const int Total = 4;
        public int Count
        {
            get { int n = 0; for (int i = 0; i < Total; i++) if (Claimed(i)) n++; return n; }
        }
        public bool Complete => Count == Total;
        public bool Claimed(int index) => index >= 0 && index < Total && (_mask & (1 << index)) != 0;
        public bool TryClaim(int index)
        {
            if (index < 0 || index >= Total || Claimed(index)) return false;
            _mask |= 1 << index;
            return true;
        }
        public void Reset() => _mask = 0;
    }
}
