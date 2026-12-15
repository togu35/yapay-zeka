using System;

/// <summary>Koşul düğümü: fonksiyon true ise Success, değilse Failure.</summary>
public class ConditionNode : Node
{
    private readonly Func<bool> condition;

    public ConditionNode(string name, Func<bool> condition) : base(name) { this.condition = condition; }

    // Koşullar etkin düğüm olarak raporlanmaz; raporlanan, koşuldan sonra çalışan eylemdir.
    protected override NodeStatus OnTick(BTContext ctx) => condition() ? NodeStatus.Success : NodeStatus.Failure;
}

/// <summary>Eylem düğümü: verilen fonksiyonu çalıştırır ve onun sonucunu döner.</summary>
public class ActionNode : Node
{
    private readonly Func<NodeStatus> action;

    public ActionNode(string name, Func<NodeStatus> action) : base(name) { this.action = action; }

    protected override bool IsLeaf => true;

    protected override NodeStatus OnTick(BTContext ctx) => action();
}

/// <summary>Dekoratör: çocuğun sonucunu tersine çevirir (Running aynı kalır).</summary>
public class Inverter : Node
{
    private readonly Node child;

    public Inverter(string name, Node child) : base(name) { this.child = child; }

    protected override NodeStatus OnTick(BTContext ctx)
    {
        NodeStatus s = child.Tick(ctx);
        if (s == NodeStatus.Success) return NodeStatus.Failure;
        if (s == NodeStatus.Failure) return NodeStatus.Success;
        return s;
    }
}
