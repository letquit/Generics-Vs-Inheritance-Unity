/// <summary>
/// 【高阶架构】基于泛型 Builder 的战利品掉落器工厂。
/// 
/// 💡 设计意图：
/// 将 EnemyLootDropper 和 ChestLootDropper 的构造逻辑从构造函数中剥离，
/// 通过链式 API 实现可读性强、参数可选、类型安全的对象创建。
/// 
/// ⚠️ 核心架构风险：共享 Builder 实例
/// private readonly ... builder = new(); 
/// 所有 Create 方法复用同一个 builder 对象。
/// ✅ 优点：零分配，避免每次创建都 new Builder()
/// ❌ 致命缺陷：线程不安全！若多线程/协程并发调用 Create，
///    Reset() 与 Build() 之间的状态会被互相覆盖。
/// 🔧 修复：改为方法内局部变量 `var builder = new BaseLootDropper<>.Builder()`
///    或在文档中明确标注"仅限主线程同步调用"。
/// </summary>
public class LootDropperFactory
{
    // ⚠️ 见上方警告：共享可变状态是工厂模式中的常见陷阱
    private readonly BaseLootDropper<ILootResolver>.Builder builder = new();

    /// <summary>
    /// 创建敌人掉落器：使用通用的概率解析策略。
    /// 
    /// 💡 为什么 Build 需要两个泛型参数？
    /// .Build&lt;EnemyLootDropper, ILootResolver&gt;()
    /// 
    /// 第一个参数 TDropper：指定要构建的具体子类类型
    /// 第二个参数 TResolver：显式声明解析器的契约类型
    /// 
    /// 这确保了 WithResolver() 传入的实现与目标 Dropper 期望的
    /// 泛型约束在编译期匹配，而非等到运行时才发现类型不兼容。
    /// </summary>
    public EnemyLootDropper CreateEnemyLootDropper(Item[] items, float dropChance = 0.5f)
    {
        return builder
            .Reset()                                    // ⚠️ 必须首先调用！清除上次构建的残留状态
            .WithResolver(new DropChanceResolver(dropChance))  // 注入概率策略
            .WithLootItems(items)                       // 注入物品列表
            // ❌ 被注释的单泛型版本：
            // .Build<EnemyLootDropper>();
            // 问题：编译器无法验证 Resolver 类型是否与 EnemyLootDropper 兼容
            // 可能导致运行时 InvalidCastException 或静默的类型擦除
            
            // ✅ 双泛型版本：编译期强制类型对齐
            .Build<EnemyLootDropper, ILootResolver>();
    }
    
    /// <summary>
    /// 创建宝箱掉落器：使用环境特定的解析策略。
    /// 
    /// 💡 泛型参数的精确化：
    /// .Build&lt;ChestLootDropper, ChestSpecificResolver&gt;()
    /// 
    /// 注意第二个参数从 ILootResolver（接口）变为 ChestSpecificResolver（具体类）。
    /// 这意味着 ChestLootDropper 可能依赖 ChestSpecificResolver 的特有方法，
    /// 而不仅仅是 ILootResolver 契约。双泛型参数允许这种精度控制。
    /// 
    /// ⚠️ 对比 Enemy 版本：
    /// Enemy 用接口约束 → 策略可替换（开放封闭原则）
    /// Chest 用具体类约束 → 紧耦合但功能完整
    /// 这是有意的设计权衡，还是不一致？需在项目文档中明确说明。
    /// </summary>
    public ChestLootDropper CreateChestLootDropper(Item[] items, string environmentType = "Dungeon")
    {
        // ❌ 被注释的旧解析器：EnvironmentLootResolver
        // 可能是重构前的命名，或已被 ChestSpecificResolver 替代
        // return builder.Reset().WithResolver(new EnvironmentLootResolver(environmentType))...
        
        return builder
            .Reset()
            .WithResolver(new ChestSpecificResolver(environmentType))
            .WithLootItems(items)
            // ✅ 具体类型约束：确保 ChestLootDropper 获得它真正需要的解析器
            .Build<ChestLootDropper, ChestSpecificResolver>();
    }
}