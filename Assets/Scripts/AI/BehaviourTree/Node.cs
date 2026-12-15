using System.Collections.Generic;

/// <summary>Bir davranış ağacı düğümünün bir karedeki sonucu.</summary>
public enum NodeStatus { Success, Failure, Running }

/// <summary>
/// Bir ağaç tıkı boyunca paylaşılan bağlam. Hata ayıklama görünümü için
/// o kare çalışan (Success ya da Running dönen) ilk yaprağın yolunu kaydeder.
/// </summary>
public class BTContext
{
    private readonly List<string> stack = new List<string>();

    /// <summary>Bu kare çalışan yaprağa giden yol, ör. "Kök > Görev rolü > Önden yürü".</summary>
    public string ActivePath { get; private set; }

    /// <summary>Bu kare çalışan yaprağın adı.</summary>
    public string ActiveLeaf { get; private set; }

    public void BeginTick()
    {
        stack.Clear();
        ActivePath = null;
        ActiveLeaf = null;
    }

    internal void Push(string name) => stack.Add(name);
    internal void Pop() => stack.RemoveAt(stack.Count - 1);

    internal void ReportLeaf(string name)
    {
        if (ActivePath != null) return;
        ActivePath = string.Join(" > ", stack);
        ActiveLeaf = name;
    }
}

/// <summary>
/// Tüm davranış ağacı düğümlerinin temeli. Tick bir kare için düğümü çalıştırır.
/// </summary>
public abstract class Node
{
    public string Name { get; }

    protected Node(string name) { Name = name; }

    /// <summary>Yaprak düğümler (koşul, eylem) true döner; hata ayıklamada etkin düğüm olarak raporlanır.</summary>
    protected virtual bool IsLeaf => false;

    public NodeStatus Tick(BTContext ctx)
    {
        ctx.Push(Name);
        NodeStatus status = OnTick(ctx);
        if (IsLeaf && status != NodeStatus.Failure) ctx.ReportLeaf(Name);
        ctx.Pop();
        return status;
    }

    protected abstract NodeStatus OnTick(BTContext ctx);
}
