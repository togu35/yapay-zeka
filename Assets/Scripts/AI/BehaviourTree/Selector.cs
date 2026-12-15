/// <summary>
/// Çocukları sırayla dener; ilk Success ya da Running dönen çocukta durur ve onun sonucunu döner.
/// Hepsi Failure dönerse Failure döner. ("Biri tutana kadar dene" — öncelik listesi.)
/// Her kare baştan değerlendirilir, böylece yüksek öncelikli dal koşulu sağlanınca hemen araya girer.
/// </summary>
public class Selector : Node
{
    private readonly Node[] children;

    public Selector(string name, params Node[] children) : base(name) { this.children = children; }

    protected override NodeStatus OnTick(BTContext ctx)
    {
        foreach (var child in children)
        {
            NodeStatus s = child.Tick(ctx);
            if (s != NodeStatus.Failure) return s;
        }
        return NodeStatus.Failure;
    }
}
