using System.Runtime.CompilerServices;
using Flandre.Audio;
using Flandre.Cards;
using Flandre.Settings;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;

namespace Flandre.Characters;

/// <summary>
///     芙兰朵露视觉与表情控制器：
///     - 复仇形态（半血以下）Spine 皮肤切换：战斗、商店、篝火中切换至「破坏神」皮肤（flandre_destroyer_battle），
///       战斗中从常态进入复仇时播放爆发蓄力动作与红光震动特效。
///     - 战斗情景表情控制（Track 1）：根据待机/低血量/攻击/施法/受击/胜利/死亡/复活等情景动态切换面部表情，
///       死亡时锁定悲伤表情并屏蔽残留动画触发，防止倒地姿势被意外打断回弹站立。
/// </summary>
public static class FlandreVengeanceVisuals
{
    public const string NormalBattleSkeletonPath =
        $"{Entry.ResPath}/images/characters/spine/flandre_battle.tres";

    public const string DestroyerBattleSkeletonPath =
        $"{Entry.ResPath}/images/characters/spine/flandre_destroyer_battle.tres";

    public const string VengeanceAuraScenePath =
        $"{Entry.ResPath}/scenes/vfx/Flandre_vengeance_aura.tscn";

    private const int ExpressionTrackId = 1;

    private const string ExprNeutral = "401_Neutral";
    private const string ExprSmile = "402_Smile";
    private const string ExprAngry = "403_Angry";
    private const string ExprSad = "404_Sad";
    private const string ExprSurprised = "405_Surprised";
    private const string ExprNormalSerious = "406_Neutral2";
    private const string ExprDestroyerSerious = "406_Seriously";
    private const string ExprDestroyerInsanity = "407_Insanity";

    private static readonly ConditionalWeakTable<NCreature, CombatVengeanceController> CombatTrackers = new();
    private static readonly ConditionalWeakTable<Creature, CombatVengeanceController> CombatTrackersByEntity = new();
    private static readonly ConditionalWeakTable<NRestSiteCharacter, RestSiteVengeanceController> RestSiteTrackers = new();
    private static readonly ConditionalWeakTable<NMerchantCharacter, MerchantVengeanceController> MerchantTrackers = new();

    public static void RefreshVengeanceState(Creature? creature)
    {
        if (creature == null)
            return;

        if (CombatTrackersByEntity.TryGetValue(creature, out var controller))
            controller.RefreshVengeanceState();
    }

    private static Harmony? _harmony;

    public static void Register()
    {
        if (_harmony != null)
            return;

        _harmony = new Harmony($"{Entry.ModId}.VengeanceVisuals");
        _harmony.Patch(
            AccessTools.Method(typeof(NCreature), nameof(NCreature._Ready)),
            postfix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnCreatureReady)));
        _harmony.Patch(
            AccessTools.Method(typeof(NCreature), nameof(NCreature.SetAnimationTrigger)),
            prefix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnSetAnimationTriggerPrefix)),
            postfix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnSetAnimationTriggerPostfix)));
        _harmony.Patch(
            AccessTools.Method(typeof(NCreature), nameof(NCreature.ImmediatelySetIdle)),
            postfix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnImmediatelySetIdlePostfix)));
        _harmony.Patch(
            AccessTools.Method(typeof(NRestSiteCharacter), nameof(NRestSiteCharacter._Ready)),
            postfix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnRestSiteCharacterReady)));
        _harmony.Patch(
            AccessTools.Method(typeof(NMerchantCharacter), nameof(NMerchantCharacter._Ready)),
            postfix: new HarmonyMethod(typeof(FlandreVengeanceVisuals), nameof(OnMerchantCharacterReady)));
    }

    private static bool OnSetAnimationTriggerPrefix(NCreature __instance, string trigger)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                return controller.ShouldAllowTrigger(trigger);
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed in Flandre SetAnimationTrigger prefix: {ex}");
        }

        return true;
    }

    private static void OnSetAnimationTriggerPostfix(NCreature __instance, string trigger)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                controller.OnAnimationTrigger(trigger);
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed in Flandre SetAnimationTrigger postfix: {ex}");
        }
    }

    private static void OnImmediatelySetIdlePostfix(NCreature __instance)
    {
        try
        {
            if (CombatTrackers.TryGetValue(__instance, out var controller))
            {
                controller.OnImmediatelySetIdle();
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed in Flandre ImmediatelySetIdle postfix: {ex}");
        }
    }

    private static void OnCreatureReady(NCreature __instance)
    {
        try
        {
            if (FlandreModSettingsStore.UseStaticInGameArt)
                return;

            var entity = __instance.Entity;
            if (entity?.Player?.Character is not FlandreCharacter)
                return;

            if (__instance.Visuals?.SpineBody == null)
                return;

            if (CombatTrackers.TryGetValue(__instance, out _))
                return;

            var controller = new CombatVengeanceController(__instance, entity);
            CombatTrackers.Add(__instance, controller);
            CombatTrackersByEntity.Remove(entity);
            CombatTrackersByEntity.Add(entity, controller);
            controller.Attach();
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed to initialize Flandre combat vengeance visuals: {ex}");
        }
    }

    private static void OnRestSiteCharacterReady(NRestSiteCharacter __instance)
    {
        try
        {
            if (FlandreModSettingsStore.UseStaticInGameArt)
                return;

            var player = __instance.Player;
            if (player?.Character is not FlandreCharacter)
                return;

            if (RestSiteTrackers.TryGetValue(__instance, out _))
                return;

            var controller = new RestSiteVengeanceController(__instance, player);
            RestSiteTrackers.Add(__instance, controller);
            controller.Attach();
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed to initialize Flandre rest site vengeance visuals: {ex}");
        }
    }

    private static void OnMerchantCharacterReady(NMerchantCharacter __instance)
    {
        try
        {
            if (FlandreModSettingsStore.UseStaticInGameArt)
                return;

            var player = ResolveMerchantPlayer(__instance);
            if (player?.Character is not FlandreCharacter)
                return;

            if (MerchantTrackers.TryGetValue(__instance, out _))
                return;

            var controller = new MerchantVengeanceController(__instance, player);
            MerchantTrackers.Add(__instance, controller);
            controller.Attach();
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed to initialize Flandre merchant vengeance visuals: {ex}");
        }
    }

    private static Player? ResolveMerchantPlayer(NMerchantCharacter merchantChar)
    {
        var merchantRoom = NMerchantRoom.Instance;
        if (merchantRoom != null)
        {
            var visuals = merchantRoom.PlayerVisuals;
            var players = RunManager.Instance?.DebugOnlyGetState()?.Players;
            if (visuals != null && players != null)
            {
                for (var i = 0; i < visuals.Count && i < players.Count; i++)
                {
                    if (ReferenceEquals(visuals[i], merchantChar))
                        return players[i];
                }
            }
        }

        var runState = RunManager.Instance?.DebugOnlyGetState();
        return runState != null ? LocalContext.GetMe(runState) : null;
    }

    private static bool TrySwapSkeleton(MegaSprite sprite, bool destroyer)
    {
        var path = destroyer ? DestroyerBattleSkeletonPath : NormalBattleSkeletonPath;
        if (!ResourceLoader.Exists(path))
            return false;

        var res = ResourceLoader.Load(path);
        if (res == null)
            return false;

        sprite.SetSkeletonDataRes(new MegaSkeletonDataResource(res));
        return true;
    }

    private static void TryPlayVfx(Creature creature, string vfxPath)
    {
        try
        {
            VfxCmd.PlayOnCreatureCenter(creature, vfxPath);
        }
        catch
        {
            // 特效资源若不可用不影响皮肤切换主流程。
        }
    }

    private sealed class CombatVengeanceController
    {
        private readonly NCreature _node;
        private readonly Creature _entity;
        private readonly Vector2 _baseBodyScale;
        private readonly Random _rng = new();
        private Godot.Timer? _revertTimer;
        private Godot.Timer? _blinkTimer;
        private Node2D? _auraNode;
        private bool _isDestroyer;
        private bool _isDead;
        private bool _isRelaxed;
        private bool _inTempExpression;
        private string _currentExpression = ExprNeutral;
        private int _transitionToken;
        private bool _detached;

        public CombatVengeanceController(NCreature node, Creature entity)
        {
            _node = node;
            _entity = entity;
            _baseBodyScale = node.Visuals?.Body?.Scale ?? new Vector2(0.6f, 0.6f);
        }

        public void Attach()
        {
            _entity.CurrentHpChanged += OnHpOrMaxHpChanged;
            _entity.MaxHpChanged += OnHpOrMaxHpChanged;
            _node.TreeExiting += Detach;

            _revertTimer = new Godot.Timer { Name = "FlandreExprRevertTimer", OneShot = true };
            _revertTimer.Timeout += OnRevertTimerTimeout;
            _node.AddChild(_revertTimer);

            _blinkTimer = new Godot.Timer { Name = "FlandreExprBlinkTimer", OneShot = true };
            _blinkTimer.Timeout += OnBlinkTimerTimeout;
            _node.AddChild(_blinkTimer);

            // 开战时已处于半血以下，直接以破坏神形态出场（无需重复爆发演出）。
            if (FlandreVengeanceRules.IsInVengeance(_entity))
            {
                _isDestroyer = true;
                Callable.From(ApplyInitialDestroyerSkin).CallDeferred();
            }
            else
            {
                Callable.From(ApplyInitialExpression).CallDeferred();
            }
        }

        private void Detach()
        {
            if (_detached)
                return;
            _detached = true;
            _transitionToken++;
            _entity.CurrentHpChanged -= OnHpOrMaxHpChanged;
            _entity.MaxHpChanged -= OnHpOrMaxHpChanged;
            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer))
            {
                _revertTimer.Stop();
                _revertTimer.Timeout -= OnRevertTimerTimeout;
            }
            if (_blinkTimer != null && GodotObject.IsInstanceValid(_blinkTimer))
            {
                _blinkTimer.Stop();
                _blinkTimer.Timeout -= OnBlinkTimerTimeout;
            }
        }

        public bool ShouldAllowTrigger(string trigger)
        {
            if (_detached)
                return true;

            // 已经进入死亡状态时，仅允许 Dead 与 Revive，屏蔽残留 Hit/Idle 等触发防止回弹站立。
            if ((_isDead || !_entity.IsAlive) &&
                !string.Equals(trigger, "Dead", StringComparison.Ordinal) &&
                !string.Equals(trigger, "Revive", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        public void OnAnimationTrigger(string trigger)
        {
            if (_detached)
                return;

            switch (trigger)
            {
                case "Dead":
                    _isDead = true;
                    _isRelaxed = false;
                    _inTempExpression = false;
                    _transitionToken++;
                    StopTimers();
                    SetAuraActive(false);
                    ApplyExpression(ExprSad, force: true);
                    FlandreVoicePlayer.PlayDefeat();
                    break;

                case "Revive":
                    _isDead = false;
                    _isRelaxed = false;
                    _inTempExpression = false;
                    if (_isDestroyer)
                        SetAuraActive(true);
                    SyncIdleExpression(force: true);
                    ScheduleBlink();
                    FlandreVoicePlayer.PlayRevive();
                    break;

                case "Relaxed":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    _isRelaxed = true;
                    _inTempExpression = false;
                    StopTimers();
                    ApplyExpression(ExprSmile, force: true);
                    FlandreVoicePlayer.PlayVictory();
                    break;

                case "Hit":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(_isDestroyer ? ExprAngry : ExprSurprised, 0.65);
                    if (_isDestroyer || !FlandreVengeanceRules.IsInVengeance(_entity))
                        FlandreVoicePlayer.PlayHit();
                    break;

                case "Attack":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(_isDestroyer ? ExprDestroyerInsanity : ExprAngry, 1.10);
                    FlandreVoicePlayer.PlayAttack(_isDestroyer);
                    break;

                case "Cast":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    PlayTemporaryExpression(_isDestroyer ? ExprDestroyerInsanity : ExprNormalSerious, 1.30);
                    FlandreVoicePlayer.PlayCast(_isDestroyer);
                    break;

                case "Idle":
                    if (_isDead || !_entity.IsAlive)
                        return;
                    _isRelaxed = false;
                    if (!_inTempExpression)
                    {
                        SyncIdleExpression(force: false);
                        ScheduleBlink();
                    }
                    break;
            }
        }

        public void OnImmediatelySetIdle()
        {
            if (_detached || !_entity.IsAlive)
                return;

            _isDead = false;
            _isRelaxed = false;
            _inTempExpression = false;
            SyncIdleExpression(force: true);
            ScheduleBlink();
        }

        private void ApplyInitialExpression()
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            if (_isDead || !_entity.IsAlive)
            {
                ApplyExpression(ExprSad, force: true);
                return;
            }

            SyncIdleExpression(force: true);
            ScheduleBlink();
            FlandreVoicePlayer.PlayCombatStart(_isDestroyer);
        }

        private void ApplyInitialDestroyerSkin()
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            var spine = _node.Visuals?.SpineBody;
            if (spine == null)
                return;

            if (TrySwapSkeleton(spine, destroyer: true))
            {
                var state = spine.TryGetAnimationState();
                if (!_isDead && _entity.IsAlive)
                {
                    state?.SetAnimation("101_Neutral", true, 0);
                    SetAuraActive(true);
                }
            }

            ApplyInitialExpression();
        }

        public void RefreshVengeanceState() =>
            OnHpOrMaxHpChanged(_entity.CurrentHp, _entity.MaxHp);

        private void OnHpOrMaxHpChanged(int _, int __)
        {
            if (_detached)
                return;

            if (!_entity.IsAlive)
                return;

            // 从死亡状态恢复存活（如复活遗物/药水直接回血）时解除死亡表情锁定。
            if (_isDead)
            {
                _isDead = false;
                _inTempExpression = false;
                if (_isDestroyer)
                    Callable.From(() => SetAuraActive(true)).CallDeferred();
            }

            var shouldBeDestroyer = FlandreVengeanceRules.IsInVengeance(_entity);
            if (shouldBeDestroyer == _isDestroyer)
            {
                // 同形态下跨过低血量阈值（如破坏神 <=25% HP）时自动刷新待机表情。
                if (!_inTempExpression && !_isRelaxed)
                {
                    SyncIdleExpression(force: false);
                }
                return;
            }

            _isDestroyer = shouldBeDestroyer;
            var token = ++_transitionToken;

            if (shouldBeDestroyer)
            {
                Callable.From(() => PlayBurstTransformToDestroyer(token)).CallDeferred();
            }
            else
            {
                Callable.From(() => RevertToNormalSkin(token)).CallDeferred();
            }
        }

        private void PlayBurstTransformToDestroyer(int token)
        {
            if (_detached || token != _transitionToken || _isDead || !_entity.IsAlive)
                return;
            if (!GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            var visuals = _node.Visuals;
            var spine = visuals?.SpineBody;
            var body = visuals?.Body;
            if (spine == null || body == null || !GodotObject.IsInstanceValid(body))
                return;

            // 第一阶段：爆发蓄力（震动 + 红光蓄力 + 技能爆发动作 + 猩红冲击特效）
            _node.AnimShake();
            TryPlayVfx(_entity, "vfx/vfx_bloody_impact");

            var preState = spine.TryGetAnimationState();
            if (preState != null && spine.HasAnimation("201_Skill"))
            {
                preState.SetAnimation("201_Skill", false, 0);
            }
            PlayTemporaryExpression(ExprAngry, 0.80);

            var tween = _node.CreateTween();
            tween.SetParallel(true);
            tween.TweenProperty(body, "modulate", new Color(2.3f, 0.45f, 0.55f, 1.0f), 0.24)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.In);
            tween.TweenProperty(body, "scale", _baseBodyScale * 1.14f, 0.24)
                .SetTrans(Tween.TransitionType.Quad)
                .SetEase(Tween.EaseType.Out);

            // 第二阶段：切至破坏神皮肤 + 爆发觉醒姿态（302_Decisive）随后无缝衔接 101_Neutral
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                if (_detached || token != _transitionToken || _isDead || !_entity.IsAlive)
                    return;
                if (!GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree() || !GodotObject.IsInstanceValid(body))
                    return;

                var currentSpine = _node.Visuals?.SpineBody;
                if (currentSpine == null)
                    return;

                if (TrySwapSkeleton(currentSpine, destroyer: true))
                {
                    _node.AnimShake();
                    TryPlayVfx(_entity, "vfx/vfx_attack_slash");

                    var newState = currentSpine.TryGetAnimationState();
                    if (newState != null)
                    {
                        if (currentSpine.HasAnimation("302_Decisive"))
                        {
                            newState.SetAnimation("302_Decisive", false, 0);
                            newState.AddAnimation("101_Neutral", 0f, true, 0);
                        }
                        else
                        {
                            newState.SetAnimation("101_Neutral", true, 0);
                        }
                    }

                    PlayTemporaryExpression(ExprDestroyerInsanity, 1.60);
                    SetAuraActive(true);
                    PlayAuraBurst();
                    FlandreVoicePlayer.PlayVengeanceAwaken();
                }

                var settleTween = _node.CreateTween();
                settleTween.SetParallel(true);
                settleTween.TweenProperty(body, "modulate", Colors.White, 0.36)
                    .SetTrans(Tween.TransitionType.Cubic)
                    .SetEase(Tween.EaseType.Out);
                settleTween.TweenProperty(body, "scale", _baseBodyScale, 0.34)
                    .SetTrans(Tween.TransitionType.Back)
                    .SetEase(Tween.EaseType.Out);
            }));
        }

        private void RevertToNormalSkin(int token)
        {
            if (_detached || token != _transitionToken || _isDead || !_entity.IsAlive)
                return;
            if (!GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            var visuals = _node.Visuals;
            var spine = visuals?.SpineBody;
            var body = visuals?.Body;
            if (spine == null)
                return;

            SetAuraActive(false);

            if (TrySwapSkeleton(spine, destroyer: false))
            {
                var state = spine.TryGetAnimationState();
                state?.SetAnimation("101_Neutral", true, 0);

                if (_isRelaxed)
                {
                    ApplyExpression(ExprSmile, force: true);
                }
                else
                {
                    _inTempExpression = false;
                    SyncIdleExpression(force: true);
                    ScheduleBlink();
                }
            }

            if (body != null && GodotObject.IsInstanceValid(body))
            {
                body.Modulate = Colors.White;
                body.Scale = _baseBodyScale;
            }
        }

        private Node2D? EnsureAuraNode()
        {
            if (_auraNode != null && GodotObject.IsInstanceValid(_auraNode))
                return _auraNode;

            var visuals = _node.Visuals;
            if (visuals == null || !GodotObject.IsInstanceValid(visuals))
                return null;

            if (!ResourceLoader.Exists(VengeanceAuraScenePath))
                return null;

            var packed = ResourceLoader.Load<PackedScene>(VengeanceAuraScenePath);
            if (packed == null)
                return null;

            var instance = packed.Instantiate<Node2D>();
            instance.Name = "FlandreVengeanceAura";
            visuals.AddChild(instance);
            _auraNode = instance;
            return _auraNode;
        }

        private void SetAuraActive(bool active)
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            if (active)
            {
                var aura = EnsureAuraNode();
                if (aura != null && GodotObject.IsInstanceValid(aura))
                    aura.Call("set_aura_active", true);
            }
            else if (_auraNode != null && GodotObject.IsInstanceValid(_auraNode))
            {
                _auraNode.Call("set_aura_active", false);
            }
        }

        private void PlayAuraBurst()
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            var aura = EnsureAuraNode();
            if (aura != null && GodotObject.IsInstanceValid(aura))
                aura.Call("play_burst");
        }

        private string ResolveIdleExpression()
        {
            if (!_isDestroyer)
                return ExprNeutral;

            // 破坏神极低血量（<=25%）展示狂气表情，其余复仇区间展示冷峻认真表情。
            var isCriticalHp = _entity.MaxHp > 0 && _entity.CurrentHp * 4 <= _entity.MaxHp;
            return isCriticalHp ? ExprDestroyerInsanity : ExprDestroyerSerious;
        }

        private void SyncIdleExpression(bool force)
        {
            ApplyExpression(ResolveIdleExpression(), force);
        }

        private void PlayTemporaryExpression(string expr, double durationSec)
        {
            _inTempExpression = true;
            StopBlinkTimer();
            ApplyExpression(expr, force: true);

            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer) && _revertTimer.IsInsideTree())
            {
                _revertTimer.Stop();
                _revertTimer.WaitTime = durationSec;
                _revertTimer.Start();
            }
        }

        private void OnRevertTimerTimeout()
        {
            if (_detached || _isDead || !_entity.IsAlive)
                return;

            _inTempExpression = false;
            if (_isRelaxed)
            {
                ApplyExpression(ExprSmile, force: true);
                return;
            }

            SyncIdleExpression(force: true);
            ScheduleBlink();
        }

        private void OnBlinkTimerTimeout()
        {
            if (_detached || _isDead || _isRelaxed || _inTempExpression || !_entity.IsAlive)
                return;

            var idleExpr = ResolveIdleExpression();
            if (!IsClosedEyeExpression(idleExpr))
            {
                ApplyExpression(idleExpr, force: true);
            }

            ScheduleBlink();
        }

        private void ScheduleBlink()
        {
            if (_detached || _isDead || _isRelaxed || _inTempExpression || !_entity.IsAlive)
                return;
            if (IsClosedEyeExpression(_currentExpression))
                return;
            if (_blinkTimer == null || !GodotObject.IsInstanceValid(_blinkTimer) || !_blinkTimer.IsInsideTree())
                return;

            _blinkTimer.Stop();
            _blinkTimer.WaitTime = 2.8 + _rng.NextDouble() * 2.4;
            _blinkTimer.Start();
        }

        private void StopBlinkTimer()
        {
            if (_blinkTimer != null && GodotObject.IsInstanceValid(_blinkTimer))
                _blinkTimer.Stop();
        }

        private void StopTimers()
        {
            if (_revertTimer != null && GodotObject.IsInstanceValid(_revertTimer))
                _revertTimer.Stop();
            StopBlinkTimer();
        }

        private static bool IsClosedEyeExpression(string expr) =>
            string.Equals(expr, ExprSmile, StringComparison.Ordinal) ||
            string.Equals(expr, ExprSad, StringComparison.Ordinal);

        private void ApplyExpression(string expr, bool force)
        {
            if (!force && string.Equals(_currentExpression, expr, StringComparison.Ordinal))
                return;

            var spine = _node.Visuals?.SpineBody;
            if (spine == null)
                return;

            var resolved = ResolveAvailableExpression(spine, expr);
            if (resolved == null)
                return;

            var state = spine.TryGetAnimationState();
            if (state == null)
                return;

            _currentExpression = resolved;
            state.SetAnimation(resolved, false, ExpressionTrackId);
        }

        private static string? ResolveAvailableExpression(MegaSprite spine, string preferred)
        {
            if (spine.HasAnimation(preferred))
                return preferred;
            if (string.Equals(preferred, ExprDestroyerSerious, StringComparison.Ordinal) && spine.HasAnimation(ExprNormalSerious))
                return ExprNormalSerious;
            if (string.Equals(preferred, ExprDestroyerInsanity, StringComparison.Ordinal) && spine.HasAnimation(ExprAngry))
                return ExprAngry;
            return spine.HasAnimation(ExprNeutral) ? ExprNeutral : null;
        }
    }

    private sealed class RestSiteVengeanceController
    {
        private readonly NRestSiteCharacter _node;
        private readonly Player _player;
        private bool _isDestroyer;
        private bool _detached;

        public RestSiteVengeanceController(NRestSiteCharacter node, Player player)
        {
            _node = node;
            _player = player;
        }

        public void Attach()
        {
            _player.Creature.CurrentHpChanged += OnHpChanged;
            _player.Creature.MaxHpChanged += OnHpChanged;
            _node.TreeExiting += Detach;

            if (FlandreVengeanceRules.IsInVengeance(_player.Creature))
            {
                _isDestroyer = true;
                Callable.From(() => ApplySkin(destroyer: true)).CallDeferred();
            }
        }

        private void Detach()
        {
            if (_detached)
                return;
            _detached = true;
            _player.Creature.CurrentHpChanged -= OnHpChanged;
            _player.Creature.MaxHpChanged -= OnHpChanged;
        }

        private void OnHpChanged(int _, int __)
        {
            if (_detached)
                return;
            var shouldBeDestroyer = FlandreVengeanceRules.IsInVengeance(_player.Creature);
            if (shouldBeDestroyer == _isDestroyer)
                return;
            _isDestroyer = shouldBeDestroyer;
            Callable.From(() => ApplySkin(shouldBeDestroyer)).CallDeferred();
        }

        private void ApplySkin(bool destroyer)
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;

            var restAnim = _player.RunState.CurrentActIndex switch
            {
                0 => "overgrowth_loop",
                1 => "hive_loop",
                2 => "glory_loop",
                _ => "overgrowth_loop",
            };

            foreach (var spineNode in _node.GetChildSpineNodes())
            {
                var spine = new MegaSprite(spineNode);
                if (TrySwapSkeleton(spine, destroyer))
                {
                    var state = spine.TryGetAnimationState();
                    state?.SetAnimation(restAnim, true, 0);
                }
            }
        }
    }

    private sealed class MerchantVengeanceController
    {
        private readonly NMerchantCharacter _node;
        private readonly Player _player;
        private bool _isDestroyer;
        private bool _detached;

        public MerchantVengeanceController(NMerchantCharacter node, Player player)
        {
            _node = node;
            _player = player;
        }

        public void Attach()
        {
            _player.Creature.CurrentHpChanged += OnHpChanged;
            _player.Creature.MaxHpChanged += OnHpChanged;
            _node.TreeExiting += Detach;

            if (FlandreVengeanceRules.IsInVengeance(_player.Creature))
            {
                _isDestroyer = true;
                Callable.From(() => ApplySkin(destroyer: true)).CallDeferred();
            }
        }

        private void Detach()
        {
            if (_detached)
                return;
            _detached = true;
            _player.Creature.CurrentHpChanged -= OnHpChanged;
            _player.Creature.MaxHpChanged -= OnHpChanged;
        }

        private void OnHpChanged(int _, int __)
        {
            if (_detached)
                return;
            var shouldBeDestroyer = FlandreVengeanceRules.IsInVengeance(_player.Creature);
            if (shouldBeDestroyer == _isDestroyer)
                return;
            _isDestroyer = shouldBeDestroyer;
            Callable.From(() => ApplySkin(shouldBeDestroyer)).CallDeferred();
        }

        private void ApplySkin(bool destroyer)
        {
            if (_detached || !GodotObject.IsInstanceValid(_node) || !_node.IsInsideTree())
                return;
            if (_node.GetChildCount() <= 0)
                return;

            var child0 = _node.GetChild(0);
            if (!GodotObject.IsInstanceValid(child0))
                return;

            var sprite = new MegaSprite(child0);
            if (TrySwapSkeleton(sprite, destroyer))
            {
                var state = sprite.TryGetAnimationState();
                state?.SetAnimation("relaxed_loop", true, 0);
            }
        }
    }
}
