using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// ═══════════════════════════════════════════
// 📜 被注释的历史版本1：朴素泛型容器
// ═══════════════════════════════════════════
// class Inventory<T> { ... }
// Inventory<HealthPotion> / Inventory<Weapon>
//
// 💡 教学意义：展示泛型最基础的"类型参数化集合"用法。
// ⚠️ 局限：每个具体类型都需要独立的 Inventory 实例，
//    无法统一处理"所有物品的库存"。这正是后续引入
//    LootBag<Item>（非泛型基类约束）的动机。

// ═══════════════════════════════════════════
// 📜 被注释的历史版本2：纯继承体系
// ═══════════════════════════════════════════
// abstract class Enemy → MeleeEnemy / RangedEnemy
// abstract class Spawner<T> where T : Enemy → 具体 Spawner
//
// 💡 教学意义：展示"泛型约束+抽象类"的经典 OOP 组合。
// ⚠️ 问题：每种敌人类型都需要一个专用 Spawner 子类，
//    当敌人种类爆炸时产生"类爆炸"。这为后续引入
//    ILootResolver 策略模式埋下伏笔——将"如何生成"
//    从继承体系中解耦为可组合的策略对象。

/// <summary>
/// 敌人掉落器：使用通用概率策略。
/// 
/// 💡 泛型参数选择 ILootResolver（接口）：
/// 表示 EnemyLootDropper 不依赖任何具体解析器实现，
/// 遵循依赖倒置原则。可通过 Builder 注入任意 ILootResolver。
/// </summary>
public class EnemyLootDropper : BaseLootDropper<ILootResolver>
{
    // ⚠️ 构造函数接受 DropChanceResolver（具体类）而非 ILootResolver
    // 这与泛型参数 ILootResolver 存在精度不一致。
    // ✅ 合法：DropChanceResolver : ILootResolver，向上兼容
    // ⚠️ 但限制了多态性：调用方必须传入 DropChanceResolver，
    //    不能传入其他 ILootResolver 实现。
    // 🔧 建议：改为 BaseLootDropper<ILootResolver>(ILootResolver resolver)
    //    或在文档中说明为何此处刻意收窄类型。
    public EnemyLootDropper(DropChanceResolver resolver) : base(resolver)
    {
        Debug.Log("Enemy Loot Dropper created.");
    }

    protected override void OnDropLoot()
    {
        Debug.Log("Enemy dropped loot:");
        foreach (var item in lootBag.GetAllItems())
        {
            Debug.Log(item); // ⚠️ ToString() 隐式调用，见前文 GC 警告
        }
    }
}

// ═══════════════════════════════════════════
// 📜 被注释的 ChestLootDropper v1：使用 ILootResolver
// ═══════════════════════════════════════════
// public class ChestLootDropper : BaseLootDropper<ILootResolver>
// 
// 💡 重构动因：Chest 需要访问 ChestSpecificResolver 的特有属性
//    （如 IsLocked），而 ILootResolver 接口不包含此成员。
//    若保持 ILootResolver 约束，OnDropLoot 中就需要 as/cast，
//    违背了泛型约束"编译期保证类型能力"的设计初衷。

/// <summary>
/// 宝箱掉落器 v2：使用具体解析器类型约束。
/// 
/// 💡 泛型参数从 ILootResolver → ChestSpecificResolver：
/// 这是"精确泛型约束"的典型应用。BaseLootDropper&lt;T&gt;
/// 的 T 不仅是"能解析掉落"，更是"能提供宝箱特有状态"。
/// 
/// ⚠️ 权衡：紧耦合换取零转型开销和编译期安全。
/// 若未来出现第二种宝箱解析器，需新建子类或回退到接口约束。
/// </summary>
public class ChestLootDropper : BaseLootDropper<ChestSpecificResolver>
{
    public ChestLootDropper(ChestSpecificResolver resolver) : base(resolver)
    {
        Debug.Log("Chest Loot Dropper created.");
    }
    
    protected override void OnDropLoot()
    {
        Debug.Log("Chest contains:");
        foreach (var item in lootBag.GetAllItems())
        {
            Debug.Log(item);
        }
    }
}

/// <summary>
/// 【核心架构】泛型基类 + 嵌套 Builder + 模板方法模式。
/// 
/// 💡 三重设计模式融合：
/// 1. 模板方法：DropLoot() 定义算法骨架，OnDropLoot() 由子类实现
/// 2. 策略模式：TResolver 封装"是否掉落"的判断逻辑
/// 3. 构建器模式：嵌套 Builder 提供链式构造 API
/// 
/// ⚠️ 关键设计决策：TResolver 作为泛型参数而非构造函数参数类型
/// 这使得子类可以在类型系统中声明"我需要哪种精度的解析器"，
/// 而非在运行时通过 cast 获取。
/// </summary>
public abstract class BaseLootDropper<TResolver> where TResolver : ILootResolver
{
    protected readonly LootBag<Item> lootBag;
    private TResolver resolver; // ⚠️ 应为 readonly，构造后不应替换

    public BaseLootDropper(TResolver resolver)
    {
        this.resolver = resolver;
        lootBag = new LootBag<Item>();
    }

    /// <summary>
    /// 模板方法：定义掉落流程的不变骨架。
    /// 子类只需关注"掉什么"，无需重复"是否掉"的判断逻辑。
    /// </summary>
    public void DropLoot()
    {
        if (resolver.ShouldDropLoot())
        {
            OnDropLoot();
        }
        else
        {
            Debug.Log($"{GetType().Name} failed the loot resolve check.");
        }
    }
    
    /// <summary>
    /// 钩子方法：子类实现具体的掉落表现。
    /// protected abstract 确保子类必须提供实现，
    /// 同时防止外部直接调用绕过 ShouldDropLoot 检查。
    /// </summary>
    protected abstract void OnDropLoot();

    public void AddLoot(Item item) => lootBag.AddItem(item);

    /// <summary>
    /// 【高阶构建器】嵌套在基类中以访问 protected 成员。
    /// 
    /// ⚠️ 共享状态风险（见 Factory 注释）：
    /// Builder 实例在 Factory 中被复用，Reset() 是必须的。
    /// 
    /// ⚠️ WithResolver 接受 ILootResolver 而非 TResolver：
    /// 这是有意为之——Builder 在构建前不知道目标 TResolver 类型，
    /// 类型兼容性验证延迟到 Build&lt;T, TResolver&gt;() 中执行。
    /// </summary>
    public class Builder
    {
        private readonly List<Item> lootItems = new List<Item>();
        private ILootResolver resolver; // 宽类型存储，Build 时窄化验证

        public Builder Reset()
        {
            resolver = null;
            lootItems.Clear();
            return this;
        }
        
        /// <summary>
        /// ⚠️ 参数类型为 ILootResolver（接口），不是 TResolver。
        /// Builder 是非泛型的（相对于 TResolver），因此无法在方法签名中
        /// 引用外部的 TResolver。类型安全检查推迟到 Build 方法。
        /// </summary>
        public Builder WithResolver(ILootResolver resolver)
        {
            this.resolver = resolver;
            return this;
        }

        public Builder WithLootItems(params Item[] items)
        {
            lootItems.AddRange(items);
            return this;
        }

        // ═══════════════════════════════════════════
        // 📜 被注释的 Build v1：单泛型参数
        // ═══════════════════════════════════════════
        // public T Build<T>() where T : BaseLootDropper<ILootResolver>
        // {
        //     var drooper = (T)Activator.CreateInstance(typeof(T), resolver);
        //     ...
        // }
        //
        // ❌ 致命缺陷：约束硬编码为 BaseLootDropper<ILootResolver>
        //    → ChestLootDropper : BaseLootDropper<ChestSpecificResolver>
        //      不满足此约束！Build<ChestLootDropper>() 编译失败。
        //    → 即使改为 BaseLootDropper<> 开放泛型，也无法在编译期
        //      验证 resolver 与目标类型的 TResolver 参数是否兼容。
        //    → Activator.CreateInstance 传入 ILootResolver，
        //      若目标构造函数期望 ChestSpecificResolver，运行时抛异常。

        /// <summary>
        /// ✅ Build v2：双泛型参数解决类型对齐问题。
        /// 
        /// T：目标 Dropper 类型，约束为 BaseLootDropper&lt;TResolver&gt;
        /// TResolver：目标解析器类型，约束为 ILootResolver
        /// 
        /// 💡 关键机制：
        /// 1. 约束 `where T : BaseLootDropper&lt;TResolver&gt;` 建立了
        ///    T 与 TResolver 之间的编译期关联
        /// 2. `resolver is not TResolver` 在运行时验证 WithResolver()
        ///    传入的实际对象是否与声明的 TResolver 兼容
        /// 3. Activator.CreateInstance 传入 compatibleResolver（已窄化），
        ///    确保构造函数参数类型匹配
        /// 
        /// ⚠️ 残余风险：Activator.CreateInstance 是反射调用，
        ///    绕过编译期构造函数签名检查。若 T 的构造函数签名变更，
        ///    此处不会报编译错误，而是运行时 MissingMethodException。
        /// 🔧 缓解：添加单元测试覆盖所有 Build 路径，或使用
        ///    Source Generator 生成强类型工厂替代反射。
        /// </summary>
        public T Build<T, TResolver>() 
            where T : BaseLootDropper<TResolver> 
            where TResolver : ILootResolver
        {
            if (resolver == null)
                throw new InvalidOperationException("Resolver must be set before building.");
            
            // 运行时类型窄化：将宽类型 ILootResolver 验证并转换为 TResolver
            if (resolver is not TResolver compatibleResolver)
                throw new InvalidOperationException(
                    $"Resolver ({resolver.GetType().Name}) is not compatible with {typeof(TResolver).Name}");
            
            // ⚠️ 反射创建：性能开销约 100-500ns，非热路径可接受
            var dropper = (T)Activator.CreateInstance(typeof(T), compatibleResolver);
            if (dropper == null)
                throw new InvalidOperationException($"Could not create instance of {typeof(T).Name}");

            foreach (var item in lootItems)
                dropper.AddLoot(item);
            
            return dropper;
        }
    }
}

// ═══════════════════════════════════════════
// 策略接口与实现
// ═══════════════════════════════════════════

/// <summary>
/// 掉落判定策略契约。
/// 💡 单一职责：只负责"是否掉落"，不涉及"掉什么"。
/// 这使得概率、环境、锁定状态等维度可独立变化和组合。
/// </summary>
public interface ILootResolver
{
    bool ShouldDropLoot();
}

/// <summary>
/// 基础概率策略：最简实现，用于 Enemy 等通用场景。
/// ⚠️ Random.value 是 Unity 主线程 API，不可在 Job/多线程中使用。
/// </summary>
public class DropChanceResolver : ILootResolver
{
    private readonly float dropChance;

    public DropChanceResolver(float dropChance) => this.dropChance = dropChance;
    
    public bool ShouldDropLoot() => Random.value <= dropChance;
}

// ═══════════════════════════════════════════
// 📜 被注释的 EnvironmentLootResolver
// ═══════════════════════════════════════════
// 💡 重构痕迹：从"环境字符串判断"演变为 ChestSpecificResolver。
// 原设计将环境逻辑与宝箱逻辑混合，违反 SRP。
// 新设计中 ChestSpecificResolver 同时持有 environmentType 和 IsLocked，
// 实现了"宝箱专属的多维度掉落判定"。

/// <summary>
/// ILockable 接口：标记可锁定实体。
/// ⚠️ 设计疑问：此接口未被任何类显式实现（ChestSpecificResolver
/// 有 IsLocked 属性但未声明 : ILockable）。
/// 可能是预留扩展点，或是重构遗留。建议要么补上实现，要么移除。
/// </summary>
public interface ILockable
{
    bool IsLocked { get; }
}

/// <summary>
/// 宝箱专用解析器：组合环境类型 + 锁定状态。
/// 
/// ⚠️ 运算符优先级 Bug！
/// return !IsLocked && environmentType == "Dungeon" ? Random.value <= 0.8f : Random.value <= 0.4f;
/// 
/// C# 中 && 优先级高于 ?:，实际解析为：
/// return (!IsLocked && environmentType == "Dungeon") ? 0.8f : 0.4f;
/// 
/// 这意味着：当 IsLocked=true 时，无论环境是什么，都走 0.4f 分支。
/// 这可能不是预期行为——锁定的宝箱应该完全不掉落还是降低概率？
/// 
/// 🔧 若意图是"锁定则不掉落"：
///   if (IsLocked) return false;
///   return environmentType == "Dungeon" ? Random.value <= 0.8f : Random.value <= 0.4f;
/// 
/// 🔧 若意图是当前逻辑，请加括号明确优先级以消除歧义。
/// </summary>
public class ChestSpecificResolver : ILootResolver
{
    private readonly string environmentType;
    
    public bool IsLocked => false; // ⚠️ 硬编码 false，ILockable 未实现
    
    public ChestSpecificResolver(string environmentType)
        => this.environmentType = environmentType;

    public bool ShouldDropLoot()
    {
        // ⚠️ 见上方运算符优先级警告
        return !IsLocked && environmentType == "Dungeon" 
            ? Random.value <= 0.8f 
            : Random.value <= 0.4f;
    }
}