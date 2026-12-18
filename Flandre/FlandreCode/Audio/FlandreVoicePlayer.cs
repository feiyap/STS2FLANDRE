using Flandre.Settings;
using Godot;

namespace Flandre.Audio;

/// <summary>
///     芙兰朵露战斗语音播放器：
///     - 使用挂在 SceneTree 根节点的单声道 AudioStreamPlayer，保证胜利/退场不截断且绝不叠音。
///     - 内置分类冷却与触发概率，避免连出多牌刷屏，同时确保复仇觉醒/胜利/战败等高优先级台词必播。
/// </summary>
public static class FlandreVoicePlayer
{
    private const string CombatVoiceRoot = $"{Entry.ResPath}/audio/voices/combat";

    private static readonly string[] NormalStartPaths =
    [
        $"{CombatVoiceRoot}/start/normal_start_1.ogg",
        $"{CombatVoiceRoot}/start/normal_start_2.ogg",
    ];

    private static readonly string[] DestroyerStartPaths =
    [
        $"{CombatVoiceRoot}/start/destroyer_start_1.ogg",
        $"{CombatVoiceRoot}/start/destroyer_start_2.ogg",
    ];

    private static readonly string[] AwakenPaths =
    [
        $"{CombatVoiceRoot}/awaken/awaken_1.ogg",
        $"{CombatVoiceRoot}/awaken/awaken_2.ogg",
        $"{CombatVoiceRoot}/awaken/awaken_3.ogg",
    ];

    private static readonly string[] NormalAttackPaths =
    [
        $"{CombatVoiceRoot}/attack/normal_atk_1.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_2.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_3.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_4.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_5.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_6.ogg",
    ];

    private static readonly string[] NormalCastPaths =
    [
        $"{CombatVoiceRoot}/attack/normal_cast_1.ogg",
        $"{CombatVoiceRoot}/attack/normal_cast_2.ogg",
    ];

    private static readonly string[] DestroyerCastPaths =
    [
        $"{CombatVoiceRoot}/attack/destroyer_cast_1.ogg",
        $"{CombatVoiceRoot}/attack/destroyer_cast_2.ogg",
    ];

    private static readonly string[] DestroyerAttackPaths =
    [
        $"{CombatVoiceRoot}/attack/destroyer_cast_1.ogg",
        $"{CombatVoiceRoot}/attack/destroyer_cast_2.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_1.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_3.ogg",
        $"{CombatVoiceRoot}/attack/normal_atk_5.ogg",
    ];

    private static readonly string[] HitPaths =
    [
        $"{CombatVoiceRoot}/hit/hit_1.ogg",
        $"{CombatVoiceRoot}/hit/hit_2.ogg",
        $"{CombatVoiceRoot}/hit/hit_3.ogg",
    ];

    private static readonly string[] VictoryPaths =
    [
        $"{CombatVoiceRoot}/victory/victory_1.ogg",
        $"{CombatVoiceRoot}/victory/victory_2.ogg",
        $"{CombatVoiceRoot}/victory/victory_3.ogg",
    ];

    private static readonly string[] DefeatPaths =
    [
        $"{CombatVoiceRoot}/defeat/defeat_1.ogg",
        $"{CombatVoiceRoot}/defeat/defeat_2.ogg",
    ];

    private static readonly string[] RevivePaths =
    [
        $"{CombatVoiceRoot}/revive/revive_1.ogg",
    ];

    private static readonly Random Rng = new();
    private static readonly Dictionary<string, string> LastPlayedByCategory = new(StringComparer.Ordinal);

    private static AudioStreamPlayer? _player;
    private static ulong _lastLowPriorityPlayMs;
    private static ulong _highPriorityLockUntilMs;

    public static void PlayCombatStart(bool isDestroyer)
    {
        PlayFromPool(
            category: isDestroyer ? "start_destroyer" : "start_normal",
            pool: isDestroyer ? DestroyerStartPaths : NormalStartPaths,
            chance: 1.0,
            cooldownMs: 1500,
            highPriority: true);
    }

    public static void PlayVengeanceAwaken()
    {
        PlayFromPool(
            category: "awaken",
            pool: AwakenPaths,
            chance: 1.0,
            cooldownMs: 0,
            highPriority: true);
    }

    public static void PlayAttack(bool isDestroyer)
    {
        PlayFromPool(
            category: isDestroyer ? "atk_destroyer" : "atk_normal",
            pool: isDestroyer ? DestroyerAttackPaths : NormalAttackPaths,
            chance: 0.45,
            cooldownMs: 2200,
            highPriority: false);
    }

    public static void PlayCast(bool isDestroyer)
    {
        PlayFromPool(
            category: isDestroyer ? "cast_destroyer" : "cast_normal",
            pool: isDestroyer ? DestroyerCastPaths : NormalCastPaths,
            chance: 0.65,
            cooldownMs: 2000,
            highPriority: false);
    }

    public static void PlayHit()
    {
        PlayFromPool(
            category: "hit",
            pool: HitPaths,
            chance: 0.45,
            cooldownMs: 2400,
            highPriority: false);
    }

    public static void PlayVictory()
    {
        PlayFromPool(
            category: "victory",
            pool: VictoryPaths,
            chance: 1.0,
            cooldownMs: 0,
            highPriority: true);
    }

    public static void PlayDefeat()
    {
        PlayFromPool(
            category: "defeat",
            pool: DefeatPaths,
            chance: 1.0,
            cooldownMs: 0,
            highPriority: true);
    }

    public static void PlayRevive()
    {
        PlayFromPool(
            category: "revive",
            pool: RevivePaths,
            chance: 1.0,
            cooldownMs: 0,
            highPriority: true);
    }

    private static void PlayFromPool(
        string category,
        string[] pool,
        double chance,
        ulong cooldownMs,
        bool highPriority)
    {
        try
        {
            if (pool.Length == 0 || !FlandreModSettingsStore.VoiceEnabled)
                return;

            var volumePct = FlandreModSettingsStore.VoiceVolumePercent;
            if (volumePct <= 0)
                return;

            var nowMs = Time.GetTicksMsec();
            if (!highPriority)
            {
                if (nowMs < _highPriorityLockUntilMs)
                    return;
                if (nowMs - _lastLowPriorityPlayMs < cooldownMs)
                    return;
                if (_player != null && GodotObject.IsInstanceValid(_player) && _player.Playing)
                    return;
                if (chance < 1.0 && Rng.NextDouble() > chance)
                    return;
            }

            var path = PickNextPath(category, pool);
            if (path == null || !ResourceLoader.Exists(path))
                return;

            var stream = ResourceLoader.Load<AudioStream>(path);
            if (stream == null)
                return;

            var player = EnsurePlayer();
            if (player == null)
                return;

            player.VolumeDb = FlandreModSettingsStore.VoiceVolumeDb;
            player.Stream = stream;
            player.Play();

            if (highPriority)
            {
                var lockMs = (ulong)Math.Clamp(stream.GetLength() * 1000.0, 1200.0, 4200.0);
                _highPriorityLockUntilMs = nowMs + lockMs;
            }
            else
            {
                _lastLowPriorityPlayMs = nowMs;
            }
        }
        catch (Exception ex)
        {
            Entry.Logger.Error($"Failed to play Flandre combat voice ({category}): {ex}");
        }
    }

    private static string? PickNextPath(string category, string[] pool)
    {
        if (pool.Length == 1)
            return pool[0];

        LastPlayedByCategory.TryGetValue(category, out var last);
        var idx = Rng.Next(pool.Length);
        if (string.Equals(pool[idx], last, StringComparison.Ordinal))
        {
            idx = (idx + 1) % pool.Length;
        }

        var chosen = pool[idx];
        LastPlayedByCategory[category] = chosen;
        return chosen;
    }

    private static AudioStreamPlayer? EnsurePlayer()
    {
        if (_player != null && GodotObject.IsInstanceValid(_player) && _player.IsInsideTree())
            return _player;

        if (Engine.GetMainLoop() is not SceneTree tree || tree.Root == null)
            return null;

        var existing = tree.Root.GetNodeOrNull<AudioStreamPlayer>("FlandreVoiceAudioPlayer");
        if (existing != null && GodotObject.IsInstanceValid(existing))
        {
            _player = existing;
            return _player;
        }

        var player = new AudioStreamPlayer
        {
            Name = "FlandreVoiceAudioPlayer",
            Bus = ResolveSfxBus(),
        };
        tree.Root.AddChild(player);
        _player = player;
        return _player;
    }

    private static StringName ResolveSfxBus()
    {
        foreach (var candidate in new[] { "SFX", "Sfx", "sfx" })
        {
            if (AudioServer.GetBusIndex(candidate) >= 0)
                return new StringName(candidate);
        }

        return new StringName("Master");
    }
}
