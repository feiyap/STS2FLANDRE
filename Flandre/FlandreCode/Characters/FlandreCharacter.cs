using Flandre.Settings;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Characters;
using STS2RitsuLib.Scaffolding.Godot;

namespace Flandre.Characters;

[RegisterCharacter]
public sealed class FlandreCharacter : ModCharacterTemplate<FlandreCardPool, FlandreRelicPool, FlandrePotionPool>
{
    public static readonly Color ThemeColor = new(0.86f, 0.22f, 0.28f);

    private const string SceneRoot = $"{Entry.ResPath}/scenes/characters";
    private const string ImageRoot = $"{Entry.ResPath}/images/characters";
    private const string CharacterScenePath = $"{SceneRoot}/Flandre_character.tscn";
    private const string CharacterStaticScenePath = $"{SceneRoot}/Flandre_character_static.tscn";
    private const string EnergyCounterScenePath = $"{SceneRoot}/Flandre_energy_counter.tscn";
    private const string MerchantScenePath = $"{SceneRoot}/Flandre_merchant.tscn";
    private const string MerchantStaticScenePath = $"{SceneRoot}/Flandre_merchant_static.tscn";
    private const string RestSiteScenePath = $"{SceneRoot}/Flandre_rest_site.tscn";
    private const string RestSiteStaticScenePath = $"{SceneRoot}/Flandre_rest_site_static.tscn";
    private const string CharacterSelectBgScenePath = $"{SceneRoot}/Flandre_character_select_bg.tscn";
    private const string CharacterSelectBgStaticScenePath = $"{SceneRoot}/Flandre_character_select_bg_static.tscn";

    private static string ActiveCharacterScenePath =>
        FlandreModSettingsStore.UseStaticInGameArt ? CharacterStaticScenePath : CharacterScenePath;

    private static string ActiveMerchantScenePath =>
        FlandreModSettingsStore.UseStaticInGameArt ? MerchantStaticScenePath : MerchantScenePath;

    private static string ActiveRestSiteScenePath =>
        FlandreModSettingsStore.UseStaticInGameArt ? RestSiteStaticScenePath : RestSiteScenePath;

    private static string ActiveCharacterSelectBgScenePath =>
        FlandreModSettingsStore.UseStaticCharacterSelectArt
            ? CharacterSelectBgStaticScenePath
            : CharacterSelectBgScenePath;

    // 角色名称颜色。
    public override Color NameColor => ThemeColor;

    // 能量图标轮廓颜色。
    public override Color EnergyLabelOutlineColor => new(0.24f, 0.06f, 0.10f);

    // 地图绘制颜色。
    public override Color MapDrawingColor => ThemeColor;

    // 人物性别（男女中立）。
    public override CharacterGender Gender => CharacterGender.Feminine;

    // 初始血量和金币。
    public override int StartingHp => 75;
    public override int StartingGold => 99;

    // CharacterAssetProfile 按类别拆分，根据设置项在动态 Spine 与静态立绘之间切换。
    public override CharacterAssetProfile AssetProfile => new(
        Scenes: new CharacterSceneAssetSet(
            // 人物模型 tscn 路径。
            VisualsPath: ActiveCharacterScenePath,
            // 能量表盘 tscn 路径。
            EnergyCounterPath: EnergyCounterScenePath,
            // 商店人物场景。
            MerchantAnimPath: ActiveMerchantScenePath,
            // 篝火休息场景。
            RestSiteAnimPath: ActiveRestSiteScenePath),
        Ui: new CharacterUiAssetSet(
            // 人物头像路径。
            IconTexturePath: $"{ImageRoot}/Flandre_character_icon.png",
            // 人物头像轮廓。
            IconOutlineTexturePath: $"{ImageRoot}/Flandre_character_icon_outline.png",
            // 人物选择背景。
            CharacterSelectBgPath: ActiveCharacterSelectBgScenePath,
            // 人物选择图标。
            CharacterSelectIconPath: $"{ImageRoot}/Flandre_character_select.png",
            // 人物选择图标-锁定状态。
            CharacterSelectLockedIconPath: $"{ImageRoot}/Flandre_character_select_locked.png",
            // 地图上的角色标记图标、表情轮盘上的角色头像。
            MapMarkerPath: $"{ImageRoot}/Flandre_map_marker.png"));

    // 某个字段没写时，RitsuLib 会从占位角色配置里补齐。
    public override string? PlaceholderCharacterId => "ironclad";

    // 如果你的人物不需要时间线小故事，加上这句。
    public override bool RequiresEpochAndTimeline => false;

    // 攻击和施法动画延迟，以对齐 Spine 动画；静态模式不需要延迟。
    public override float AttackAnimDelay => FlandreModSettingsStore.UseStaticInGameArt ? 0f : 0.15f;
    public override float CastAnimDelay => FlandreModSettingsStore.UseStaticInGameArt ? 0f : 0.25f;

    // 动态立绘模式绑定战斗 Spine 动画状态机；静态模式回退原版非 Spine 处理。
    // 死亡采用 die -> die_loop 持续倒地循环，不再回到站立姿势；并补齐 Revive 起身分支。
    protected override CreatureAnimator? SetupCustomCreatureAnimator(MegaSprite controller)
    {
        if (FlandreModSettingsStore.UseStaticInGameArt)
            return null;

        var idle = new AnimState("101_Neutral", isLooping: true);
        var die = new AnimState("die", isLooping: false);
        var dieLoop = new AnimState("die_loop", isLooping: true);
        die.NextState = dieLoop;

        var revive = new AnimState("revive", isLooping: false) { NextState = idle };
        die.AddBranch("Revive", revive);
        dieLoop.AddBranch("Revive", revive);

        var hit = new AnimState("110_Damage", isLooping: false) { NextState = idle };
        var attack = new AnimState("120_Attack", isLooping: false) { NextState = idle };
        var cast = new AnimState("201_Skill", isLooping: false) { NextState = idle };
        var relaxed = new AnimState("305_Victory", isLooping: true);
        relaxed.AddBranch("Idle", idle);

        var animator = new CreatureAnimator(idle, controller);
        animator.AddAnyState("Idle", idle);
        animator.AddAnyState("Dead", die);
        animator.AddAnyState("Hit", hit);
        animator.AddAnyState("Attack", attack);
        animator.AddAnyState("Cast", cast);
        animator.AddAnyState("Relaxed", relaxed);
        animator.AddAnyState("Revive", revive);
        return animator;
    }

    // 让 RitsuLib 把当前选中的角色场景（动态 Spine 或静态占位）转换成游戏需要的 NCreatureVisuals。
    protected override NCreatureVisuals? TryCreateCreatureVisuals()
    {
        return RitsuGodotNodeFactories.CreateFromScenePath<NCreatureVisuals>(
            ActiveCharacterScenePath);
    }

    // 攻击建筑师的攻击特效列表。
    public override List<string> GetArchitectAttackVfx()
    {
        return
        [
            "vfx/vfx_attack_blunt",
            "vfx/vfx_heavy_blunt",
            "vfx/vfx_attack_slash",
            "vfx/vfx_bloody_impact",
            "vfx/vfx_rock_shatter"
        ];
    }
}