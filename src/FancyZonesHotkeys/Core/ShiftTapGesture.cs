namespace FancyZonesHotkeys.Core;

// Retains only timing, held side and target window. Never stores typed keys.
internal sealed class ShiftTapGesture(int count = 3, uint intervalMs = 500)
{
    private int _held;
    private readonly Queue<uint> _taps = new();
    private uint _down;
    private IntPtr _window;

    private void Cancel()
    {
        _window = IntPtr.Zero;
        _taps.Clear();
    }

    public void Reset()
    {
        _held = 0;
        Cancel();
    }

    // 0 means another key. Use separate bits for the two sides of a modifier.
    public bool Input(int side, bool released, uint time, IntPtr window, bool modified)
    {
        if (side == 0) { Cancel(); return false; }
        if (!released)
        {
            if ((_held & side) != 0) return false;
            _held |= side;
            if (_held != side || modified || window == IntPtr.Zero)
            {
                Cancel();
                return false;
            }
            if (window != _window) Cancel();
            _window = window;
            _down = time;
            return false;
        }
        if ((_held & side) == 0) return false;
        _held &= ~side;
        if (_held != 0 || modified || window == IntPtr.Zero || window != _window ||
            unchecked(time - _down) > intervalMs)
        {
            Cancel();
            return false;
        }
        // GetMessageTime wraps at 32 bits. Use unsigned elapsed time.
        while (_taps.TryPeek(out uint first) && unchecked(time - first) > intervalMs) _taps.Dequeue();
        _taps.Enqueue(_down);
        if (_taps.Count < count) return false;
        Cancel();
        return true;
    }
}
