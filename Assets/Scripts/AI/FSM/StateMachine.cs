/// <summary>
/// Genel sonlu durum makinesi. Sahibi her karede Update çağırır; durumlar ChangeState ile geçiş yapar.
/// </summary>
public class StateMachine<T>
{
    private readonly T owner;

    public State<T> Current { get; private set; }
    public State<T> Previous { get; private set; }

    /// <summary>Etkin durumda geçen süre (saniye).</summary>
    public float TimeInState { get; private set; }

    /// <summary>Durum değişince (eski, yeni).</summary>
    public event System.Action<State<T>, State<T>> Changed;

    public StateMachine(T owner) { this.owner = owner; }

    public void Update(float dt)
    {
        TimeInState += dt;
        Current?.Execute(owner);
    }

    public void ChangeState(State<T> next)
    {
        if (next == null || next == Current) return;
        Current?.Exit(owner);
        Previous = Current;
        Current = next;
        TimeInState = 0f;
        Current.Enter(owner);
        Changed?.Invoke(Previous, Current);
    }

    public void RevertToPrevious() => ChangeState(Previous);

    public bool IsIn(State<T> state) => Current == state;
}
