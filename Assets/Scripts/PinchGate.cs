namespace Emberveil
{
    public sealed class PinchGate
    {
        private bool mustRelease = true;

        public bool Poll(bool tracked, bool pinching)
        {
            if (!tracked) { mustRelease = true; return false; }
            if (!pinching) { mustRelease = false; return false; }
            if (mustRelease) return false;
            mustRelease = true;
            return true;
        }

        public void Reset() { mustRelease = true; }
    }
}
