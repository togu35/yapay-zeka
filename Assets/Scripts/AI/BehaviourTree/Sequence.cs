/// <summary>
/// Çocukları sırayla çalıştırır; biri Failure ya da Running dönerse durur ve onu döner.
/// Hepsi Success dönerse Success döner. ("Hepsi olmalı" — koşul + eylem zinciri.)
/// </summary>
public class Sequence : Node
{
    private readonly Node[] children;

    public Sequence(string name, params Node[] children) : base(name) { this.children = children; }

    protected override NodeStatus OnTick(BTContext ctx)
    {
        foreach (var child in children)
        {
            NodeStatus s = child.Tick(ctx);
            if (s != NodeStatus.Success) return s;
        }
        return NodeStatus.Success;
    }
}
