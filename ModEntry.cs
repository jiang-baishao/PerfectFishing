using System;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Tools;

namespace PerfectFishing;

public sealed class ModEntry : Mod
{
    private readonly PerScreen<Session> sessions = new(() => new Session());

    internal Settings options = new();
    internal IModHelper modHelper;

    public sealed class Settings
    {
        public bool Enabled { get; set; } = true;
        public int Reserve { get; set; } = 20;
        public int LastCast { get; set; } = 2500;
        public int Power { get; set; } = 100;
    }

    public override object GetApi() => new FishingApi(this);

    internal bool Active => sessions.Value.Rod != null;

    internal static Settings Normalize(Settings settings)
    {
        settings.Reserve = Math.Clamp(settings.Reserve, 10, 100);
        settings.LastCast = Math.Clamp(settings.LastCast / 100, 18, 25) * 100;
        settings.Power = Math.Clamp(settings.Power, 25, 100);
        return settings;
    }

    public override void Entry(IModHelper helper)
    {
        modHelper = helper;
        options = Normalize(helper.ReadConfig<Settings>());
        helper.Events.Input.ButtonPressed += OnButton;
        helper.Events.GameLoop.UpdateTicking += OnTick;
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => sessions.ResetAllScreens();
        helper.Events.GameLoop.DayEnding += (_, _) => sessions.Value = new Session();
        helper.Events.Player.Warped += (_, e) =>
        {
            if (e.IsLocalPlayer)
                sessions.Value = new Session();
        };
    }

    private void OnButton(object sender, ButtonPressedEventArgs e)
    {
        if (!options.Enabled || e.Button != SButton.F6 || !Context.IsWorldReady)
            return;
        if (Game1.IsChatting) return;
        Toggle();
    }

    internal void SetEnabled(bool enabled)
    {
        if (enabled == options.Enabled) return;
        var updated = new Settings {
            Enabled = enabled, Power = options.Power,
            Reserve = options.Reserve, LastCast = options.LastCast
        };
        modHelper.WriteConfig(updated);
        options = updated;
        if (!enabled) sessions.ResetAllScreens();
    }

    internal void Toggle()
    {
        if (!options.Enabled || !Context.IsWorldReady) return;
        if (sessions.Value.Rod != null)
        {
            Stop("连续钓鱼已关闭");
            return;
        }
        if (!Context.IsPlayerFree || InEvent())
            return;
        if (Game1.player.CurrentTool is not FishingRod rod)
        {
            Game1.showGlobalMessage("请先拿起鱼竿，面向水面按 F6");
            return;
        }
        if (!Context.CanPlayerMove || Game1.player.isMoving() || rod.inUse())
        {
            Game1.showGlobalMessage("请站稳后再按 F6");
            return;
        }
        string problem = CheckCast(false, Game1.timeOfDay, Game1.player.Stamina,
            Game1.player.isInventoryFull(), Game1.player.currentLocation.canFishHere());
        if (problem != null)
        {
            Game1.showGlobalMessage(problem);
            return;
        }
        sessions.Value = new Session { Rod = rod, Location = Game1.player.currentLocation };
        Game1.showGlobalMessage("连续钓鱼已开启，再按 F6 停止");
    }

    private static bool InEvent() =>
        Game1.eventUp || Game1.currentMinigame != null || Game1.isFestival();

    private void Stop(string reason)
    {
        sessions.Value = new Session();
        if (Context.IsWorldReady)
            Game1.showGlobalMessage(reason);
    }

    private void OnTick(object sender, UpdateTickingEventArgs e)
    {
        if (!options.Enabled || !Context.IsWorldReady || sessions.Value.Rod == null)
            return;
        try
        {
            Tick(sessions.Value);
        }
        catch (Exception ex)
        {
            sessions.Value = new Session();
            Monitor.Log($"连续钓鱼已停止。{ex}", LogLevel.Error);
            Game1.showGlobalMessage("连续钓鱼已停止，请查看 SMAPI 日志");
        }
    }

    private void Tick(Session session)
    {
        Farmer player = Game1.player;
        FishingRod rod = session.Rod;
        if (player.CurrentTool != rod || player.currentLocation != session.Location || InEvent())
        {
            Stop("连续钓鱼已停止");
            return;
        }

        if (Game1.activeClickableMenu is BobberBar bar)
        {
            CompleteCatch(bar);
            return;
        }
        // Leave inventory decisions, treasure menus and dialogue to the player.
        if (Game1.activeClickableMenu != null || !Context.IsPlayerFree || !Game1.game1.IsActiveNoOverlay)
            return;

        if (rod.isFishing || rod.fishCaught || rod.isReeling)
            session.WaitingForWater = false;

        if (rod.fishCaught)
        {
            if (++session.HeldTicks == 36)
            {
                rod.doneHoldingFish(player, false);
                session.Delay = 28;
            }
            return;
        }
        session.HeldTicks = 0;

        if (!rod.isNibbling && !rod.hit) session.Hooked = false;
        if (rod.isFishing && rod.isNibbling && !rod.hit && !rod.isReeling &&
            !rod.pullingOutOfWater && !rod.isCasting && !session.Hooked)
        {
            session.Hooked = true;
            rod.DoFunction(player.currentLocation, (int)rod.bobber.X, (int)rod.bobber.Y, 1, player);
            return;
        }

        if (rod.inUse() || rod.pullingOutOfWater || rod.showingTreasure || rod.castedButBobberStillInAir ||
            player.UsingTool || !Context.CanPlayerMove || player.freezePause > 0)
            return;
        if (player.isMoving())
        {
            Stop("已移动，连续钓鱼停止");
            return;
        }
        if (session.Delay > 0)
        {
            session.Delay--;
            return;
        }
        string problem = CheckCast(session.WaitingForWater, Game1.timeOfDay, player.Stamina,
            player.isInventoryFull(), player.currentLocation.canFishHere());
        if (problem != null)
        {
            Stop(problem);
            return;
        }

        session.WaitingForWater = true;
        session.Hooked = false;
        session.Delay = 12;
        player.BeginUsingTool();
        if (rod.isTimingCast)
        {
            rod.castingTimerSpeed = Math.Abs(rod.castingTimerSpeed);
            rod.castingPower = options.Power / 100f;
        }
    }

    private string CheckCast(bool missed, int time, float stamina, bool full, bool fishable)
    {
        if (missed) return "未钓到水里，请调整朝向后按 F6";
        if (time >= options.LastCast) return "已到设定时间，停止抛竿";
        if (stamina <= options.Reserve) return "体力不足，停止抛竿";
        if (full) return "背包已满，停止抛竿";
        if (!fishable) return "此处无法钓鱼";
        return null;
    }

    internal static void CompleteCatch(BobberBar bar)
    {
        if (bar.fadeIn || bar.fadeOut || bar.handledFishResult)
            return;
        // Cover the entire track for the scoring tick. The game handles the
        // perfect bonus, catch animation, experience, bait and inventory.
        bar.bobberBarHeight = 568;
        bar.bobberBarPos = 0;
        bar.bobberBarSpeed = 0;
        bar.bobberInBar = true;
        bar.perfect = true;
        bar.distanceFromCatching = 1f;
    }

    private sealed class Session
    {
        public FishingRod Rod;
        public GameLocation Location;
        public bool Hooked;
        public bool WaitingForWater;
        public int HeldTicks;
        public int Delay;
    }
}

public sealed class FishingApi
{
    private readonly ModEntry mod;
    public FishingApi(ModEntry owner) => mod = owner;
    public bool IsEnabled() => mod.options.Enabled;
    public void SetEnabled(bool enabled) => mod.SetEnabled(enabled);
    public bool IsRunning() => mod.Active;
    public void Toggle() => mod.Toggle();
    public int GetReserve() => mod.options.Reserve;
    public int GetLastCast() => mod.options.LastCast;
    public int GetPower() => mod.options.Power;
    public void Configure(int reserve, int lastCast, int power)
    {
        mod.options = ModEntry.Normalize(new ModEntry.Settings { Enabled = mod.options.Enabled, Reserve = reserve, LastCast = lastCast, Power = power });
        mod.modHelper.WriteConfig(mod.options);
    }
}

