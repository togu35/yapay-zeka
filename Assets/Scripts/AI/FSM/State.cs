/// <summary>
/// State deseni: bir sonlu durum makinesinin bir durumu.
/// Enter durum başlarken bir kez, Execute her karede, Exit durumdan çıkarken bir kez çağrılır.
/// T, durumun sahibi olan ajan türüdür (ör. Guard).
/// </summary>
public abstract class State<T>
{
    /// <summary>Hata ayıklama görünümünde gösterilecek durum adı.</summary>
    public abstract string Name { get; }

    public virtual void Enter(T owner) { }
    public abstract void Execute(T owner);
    public virtual void Exit(T owner) { }
}
