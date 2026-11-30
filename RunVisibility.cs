namespace Sendev.SephiriaDps
{
    internal sealed class RunVisibility
    {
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