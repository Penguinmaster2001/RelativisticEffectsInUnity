
/// <summary>
/// Simple circular buffer of history states.
/// </summary>
public class StateHistory
{
    public int HistoryLength { get => _history.Length; }

    private readonly BodyState[] _history;
    private int _cur = 0;




    public StateHistory(int historyLength, BodyState initial = default)
    {
        _history = new BodyState[historyLength];
        Push(initial);
    }



    // Get or set the ith prev state
    public BodyState this[int i]
    {
        get => _history[(_history.Length + _cur - i) % _history.Length];
        set => _history[(_history.Length + _cur - i) % _history.Length] = value;
    }



    public void Push(BodyState state)
    {
        _cur = (_cur + 1) % _history.Length;
        _history[_cur] = state;
    }



    public BodyState Current => this[0];
    public BodyState Last => this[1];
}
