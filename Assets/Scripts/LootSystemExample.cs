using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 【集成验证】战利品系统入口：Before/After 对比样本。
/// 
/// 💡 教学定位：
/// 这是整个"泛型 vs 继承"教程的"验收测试"。
/// 被注释的代码代表重构前的典型状态——逻辑内联、重复、难以扩展。
/// 生效代码代表重构后的目标状态——职责分离、类型安全、声明式调用。
/// 
/// ⚠️ MonoBehaviour 生命周期注意：
/// Start() 中同步创建并立即 DropLoot()，仅适用于演示。
/// 实际游戏中，Dropper 的创建通常在 Prefab 初始化/ScriptableObject 加载时，
/// DropLoot() 则由战斗系统/交互系统在特定事件触发。
/// </summary>
public class LootSystemExample : MonoBehaviour 
{
    // ═══════════════════════════════════════════
    // 📜 Before：过程式内联逻辑（被注释的历史版本）
    // ═══════════════════════════════════════════
    // private void Start() 
    // {
    //     DropChestLoot();
    //     DropEnemyLoot();
    // }
    //
    // void DropChestLoot() 
    // {
    //     // ❌ 问题1：掉落判定逻辑与物品列表硬编码在同一方法中
    //     // ❌ 问题2：环境判断 + 概率计算的内联表达式难以阅读和维护
    //     // ❌ 问题3：若新增"Boss掉落"，需复制整个方法并修改参数
    //     // ❌ 问题4：List<Item> 每次调用都分配新堆内存
    //     float dropChance = 0.5f;
    //     string environmentType = "Dungeon";
    //     if (Random.value <= (environmentType == "Dungeon" 
    //         ? Mathf.Max(dropChance, 0.8f) 
    //         : Mathf.Max(dropChance, 0.4f))) 
    //     {
    //         List<Item> chestLoot = new List<Item> { ... };
    //         foreach (var item in chestLoot) Debug.Log(item);
    //     }
    // }
    //
    // void DropEnemyLoot() 
    // {
    //     // ❌ 问题5：与 DropChestLoot 结构高度重复（DRY 违反）
    //     // ❌ 问题6：dropChance 魔法数字散落在各处
    //     float dropChance = 0.75f;
    //     if (Random.value <= dropChance) { ... }
    // }
    //
    // 💡 这段注释代码不应删除——它是重构动机的活证据。
    // 在教程视频/文章中，建议先运行此版本展示输出，
    // 再切换到新版本对比代码量和可读性差异。

    // ═══════════════════════════════════════════
    // ✅ After：声明式工厂调用
    // ═══════════════════════════════════════════
    
    /// <summary>
    /// ⚠️ 字段未标记 [SerializeField]，无法在 Inspector 中配置。
    /// 对于演示代码可接受；生产代码应将 Factory 改为 ScriptableObject
    /// 或通过 DI 容器注入，以支持编辑器配置和测试替换。
    /// </summary>
    private LootDropperFactory factory = new();
    
    private void Start()
    {
        // ✅ 声明式创建：调用方只关心"要什么"，不关心"怎么构建"
        // ✅ 类型安全：CreateEnemyLootDropper 返回具体类型，无需 cast
        // ✅ 参数语义化：dropChance/environmentType 封装在 Factory 内部
        var enemyDropper = factory.CreateEnemyLootDropper(new[]
        {
            new Item("Sword", 1),
            new Item("Health Potion", 3)
        });
        
        var chestDropper = factory.CreateChestLootDropper(new[]
        {
            new Item("Gold", 100),
            new Item("Mana Potion", 2)
        });
        
        // ✅ 行为调用与构造完全解耦
        // DropLoot() 内部自动执行 ShouldDropLoot() 判定
        // 调用方无需知道概率、环境、锁定状态等细节
        enemyDropper.DropLoot();
        chestDropper.DropLoot();
        
        // 💡 可扩展性演示（未在代码中体现，但架构已支持）：
        // - 新增 BossLootDropper：只需新建子类 + Factory 方法
        // - 新增稀有度策略：实现 ILootResolver 即可注入
        // - 测试：Mock ILootResolver 可确定性控制掉落结果
    }
}