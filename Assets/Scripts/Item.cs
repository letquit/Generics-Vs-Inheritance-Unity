using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【基类定义】物品数据模型。
/// 
/// 💡 设计定位：
/// 作为 LootBag&lt;T&gt; 的泛型约束边界，定义了"什么是可装入背包的物品"。
/// 
/// ⚠️ Unity 序列化陷阱：
/// [Serializable] + 自动属性 { get; set; } = Inspector 不可见！
/// Unity 序列化器只识别字段（field），不识别属性（property）。
/// 此处的 Name/Quantity 在 Inspector 中完全不可编辑、不可查看。
/// 
/// ✅ 修复方案（二选一）：
///   1. 改为公开字段: public string Name;
///   2. 添加 [SerializeField] private string name; + 属性包装器
/// 
/// ⚠️ 可变性风险：
/// public setter 意味着任何持有引用的代码都能修改物品数据。
/// 在 ECS/ScriptableObject 架构中，物品通常是不可变的值对象或资产引用。
/// 建议改为 init-only 或仅提供构造时赋值。
/// </summary>
[Serializable]
public class Item 
{
    // 🔴 如上述，这些属性不会被 Unity 序列化
    public string Name { get; set; }
    public int Quantity { get; set; }

    public Item(string name, int quantity) 
    {
        this.Name = name;
        this.Quantity = quantity;
    }

    /// <summary>
    /// Debug.Log 友好输出。
    /// 💡 注意：Debug.Log(object) 会调用 ToString()，但也会触发装箱检查。
    /// 对于高频日志，预格式化字符串或直接使用 LogFormat 更优。
    /// </summary>
    public override string ToString() => $"{Quantity} x {Name}";
}

/// <summary>
/// 【核心架构决策点】泛型约束容器 vs 非泛型多态容器。
/// 
/// ❓ 关键问题：这里的泛型约束 `where T : Item` 是否必要？
/// 
/// 📊 两种方案对比：
/// ┌─────────────────────┬──────────────────────┬──────────────────────┐
/// │       维度          │ LootBag&lt;T&gt; where T:Item │ LootBag (非泛型)      │
/// ├─────────────────────┼──────────────────────┼──────────────────────┤
/// │ 类型安全            │ 编译期保证同质集合     │ 运行时可能混入错误类型│
/// │ 代码复用            │ AddItem/GetAllItems   │ 相同逻辑，无需泛型    │
/// │ IL2CPP 膨胀         │ 每种 T 生成独立代码   │ 单一实现             │
/// │ 协变支持            │ List&lt;T&gt; 不支持协变    │ IEnumerable&lt;Item&gt; 天然│
/// │ 子类特有方法访问     │ 无需向下转型          │ 需要 as/cast          │
/// │ 序列化兼容性        │ Unity 不支持泛型MB/SO │ 原生支持              │
/// └─────────────────────┴──────────────────────┴──────────────────────┘
/// 
/// 🎯 决策指南：
/// - 若 LootBag 永远只存储 Item 且不调用子类特有方法 → 去掉泛型
/// - 若存在 WeaponLootBag 只接受 Weapon、PotionLootBag 只接受 Potion
///   且业务逻辑依赖具体类型 → 保留泛型约束
/// - 若需要在 Inspector 中直接编辑 → 必须去掉泛型（Unity 限制）
/// 
/// ⚠️ 当前实现的隐藏问题：
/// List&lt;T&gt; items 是私有字段但未标记 [SerializeField]，
/// 即使 LootBag 被序列化，items 内容也不会持久化。
/// </summary>
public class LootBag<T> where T : Item
{
    // ⚠️ 未序列化的私有集合 —— 运行时有效，编辑器/保存无效
    List<T> items = new List<T>();

    /// <summary>
    /// 类型安全的添加接口。
    /// 
    /// 💡 泛型在此处的真实价值：
    /// 防止调用方意外传入非 T 类型的 Item。
    /// 但如果 Item 没有子类，这个约束就退化为等价于 LootBag(Item)。
    /// 
    /// ⚠️ Debug.Log 在热路径中的开销：
    /// 每次 AddItem 都触发字符串插值 + Log 调用。
    /// 生产代码应使用条件编译 [Conditional("UNITY_EDITOR")] 或 Profiler.BeginSample。
    /// </summary>
    public void AddItem(T item)
    {
        items.Add(item);
        Debug.Log($"Added: {item}");
    }

    /// <summary>
    /// 返回 IEnumerable&lt;T&gt; 而非 List&lt;T&gt;。
    /// 
    /// ✅ 正确做法：隐藏内部可变集合，防止外部直接修改。
    /// ⚠️ 但 IEnumerable&lt;T&gt; 在 foreach 中会产生 Enumerator 分配（struct 枚举器除外）。
    ///    List&lt;T&gt;.GetEnumerator() 返回 struct，此处无分配。✅
    /// 
    /// 💡 若需 LINQ 链式操作且避免分配，考虑 Span&lt;T&gt; 或 ReadOnlySpan&lt;T&gt;（C# 7.2+）。
    /// </summary>
    public IEnumerable<T> GetAllItems() => items;
}