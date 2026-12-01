namespace Sendev.SephiriaDps
{
    internal sealed class RunVisibility
    {
        internal static bool IsOutsideFloor(bool lobby, bool home, bool training) => lobby || home || training;
        private bool finished;
        internal void Reset() { finished = false; }
        internal bool Observe(bool playableFloor, bool outside, bool result)
        {
            if (outside) finished = false;
            if (result) finished = true;
            return playableFloor && !outside && !finished;
        }
    }
}