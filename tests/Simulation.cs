using System;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Tools;
using StardewValley.Menus;

namespace StardewModdingAPI.Utilities {
    public class PerScreen<T> {
        public T Value;
        private Func<T> make;
        public PerScreen(Func<T> fn) { make = fn; Value = fn(); }
        public void ResetAllScreens() => Value = make();
    }
}
namespace StardewModdingAPI.Events {
    public class ButtonPressedEventArgs { public SButton Button = SButton.F6; }
    public class UpdateTickingEventArgs {}
    public class Warp { public bool IsLocalPlayer = true; }
}
namespace StardewModdingAPI {
    public enum LogLevel { Error }
    public enum SButton { F6 }
    public static class Context {
        public static bool IsWorldReady = true;
        public static bool IsPlayerFree => Game1.activeClickableMenu == null;
        public static bool CanPlayerMove => !Game1.player.UsingTool;
    }
    public abstract class Mod {
        public virtual object GetApi() => null;
        public abstract void Entry(IModHelper helper);
        public Logger Monitor = new();
    }
    public class Logger { public void Log(string msg, LogLevel level) => throw new Exception(msg); }
    public class IModHelper {
        public T ReadConfig<T>() where T:new() => new();
        public void WriteConfig<T>(T config) {}
        public IModHelper Events => this;
        public IModHelper Input => this;
        public IModHelper GameLoop => this;
        public IModHelper Player => this;
        public Action<object,ButtonPressedEventArgs> ButtonPressed;
        public Action<object,UpdateTickingEventArgs> UpdateTicking;
        public Action<object,object> ReturnedToTitle,DayEnding;
        public Action<object,Warp> Warped;
    }
}
namespace StardewValley {
    public class GameLocation { public bool canFishHere() => true; }
    public class Farmer {
        public FishingRod CurrentTool = new();
        public GameLocation currentLocation = new();
        public int freezePause, casts;
        public bool UsingTool, full;
        public float Stamina = 120;
        public bool isMoving() => false;
        public bool isInventoryFull() => full;
        public void BeginUsingTool() { casts++; CurrentTool.isTimingCast = UsingTool = true; }
    }
    public class Game1 {
        public static Game1 game1 = new();
        public static Farmer player = new();
        public static object activeClickableMenu, currentMinigame;
        public static bool eventUp, IsChatting;
        public static int timeOfDay = 600;
        public bool IsActiveNoOverlay = true;
        public static bool isFestival() => false;
        public static string last;
        public static void showGlobalMessage(string message) => last = message;
    }
}
namespace StardewValley.Tools {
    public class FishingRod {
        public bool isTimingCast, isCasting, isFishing, isReeling, isNibbling, hit, pullingOutOfWater,
            fishCaught, showingTreasure, castedButBobberStillInAir;
        public float castingTimerSpeed, castingPower;
        public (float X,float Y) bobber;
        public int collected, hooks;
        public bool inUse() => isTimingCast || isCasting || isFishing || isReeling || fishCaught;
        public void doneHoldingFish(Farmer p,bool drop) {
            if(drop) throw new Exception("drop");
            collected++; fishCaught = hit = isReeling = isFishing = isNibbling = p.UsingTool = false;
        }
        public void DoFunction(GameLocation l,int x,int y,int n,Farmer p) { hooks++; hit = true; }
    }
}
namespace StardewValley.Menus {
    public class BobberBar {
        public bool fadeIn,fadeOut,handledFishResult,bobberInBar,perfect;
        public int bobberBarHeight;
        public float bobberBarPos,bobberBarSpeed,distanceFromCatching;
    }
}
public static class FishingSimulation {
    static void Check(bool ok,string reason) { if(!ok) throw new Exception(reason+" "+Game1.last); }
    public static string Run() {
        var mod = new PerfectFishing.ModEntry();
        var h = new StardewModdingAPI.IModHelper();
        mod.Entry(h);
        var p = Game1.player;
        var r = p.CurrentTool;
        void Toggle() => h.ButtonPressed(null,new());
        void Tick(int count=1) { for(int i=0;i<count;i++) h.UpdateTicking(null,new()); }
        Tick(100); Check(p.casts==0,"disabled");
        Toggle();
        for(int i=1;i<=5;i++) {
            Tick(80);
            Check(p.casts==i && r.castingPower==1f,"cast");
            r.isTimingCast=false; r.isFishing=true; Tick(120);
            Check(r.hooks==i-1,"early hook");
            r.isNibbling=true; Tick(80);
            Check(r.hooks==i,"missed/repeated hook");
            if(i%2==1) {
                var bar=new BobberBar { fadeIn=true };
                Game1.activeClickableMenu=bar; Tick(20);
                Check(!bar.perfect,"early result");
                bar.fadeIn=false; Tick();
                Check(bar.perfect && bar.bobberInBar && bar.distanceFromCatching==1,"perfect");
                Game1.activeClickableMenu=null;
            }
            r.fishCaught=true; Tick(36);
            Check(r.collected==i,"collect");
            Game1.activeClickableMenu=new object(); Tick(180); Game1.activeClickableMenu=null;
            Check(p.casts==i,"menu pause");
        }
        Toggle(); Tick(120); Check(p.casts==5,"F6 stop");
        p.full=true; Toggle(); Tick(); p.full=false; Tick(120); Check(p.casts==5,"full");
        p.Stamina=20; Toggle(); Tick(); p.Stamina=100; Tick(120); Check(p.casts==5,"stamina");
        Game1.timeOfDay=2500; Toggle(); Tick(); Game1.timeOfDay=600; Tick(120); Check(p.casts==5,"time");
        Toggle(); Tick(); r.isTimingCast=p.UsingTool=false; Tick(100); Check(p.casts==6,"land stop");
        Toggle(); p.CurrentTool=new(); Tick(100); Check(p.casts==6,"tool switch");
        Toggle(); h.Warped(null,new()); Tick(100); Check(p.casts==6,"warp");
        var api=(PerfectFishing.FishingApi)mod.GetApi();
        api.SetEnabled(false); Toggle(); api.Toggle(); Tick(80);
        Check(!api.IsEnabled() && !api.IsRunning() && p.casts==6,"title switch disabled");
        api.Configure(20,2500,75);
        Check(!api.IsEnabled(),"config preserves disabled state");
        api.SetEnabled(true);
        Check(api.IsEnabled() && api.GetPower()==75,"enable preserves options");
        api.Configure(40,2200,50);
        p.Stamina=35; api.Toggle(); Check(!api.IsRunning(),"reserve");
        p.Stamina=100; Game1.timeOfDay=2200; api.Toggle(); Check(!api.IsRunning(),"time limit");
        Game1.timeOfDay=600; api.Toggle(); Tick(); Check(api.IsRunning() && p.CurrentTool.castingPower==.5f,"phone start/power");
        api.SetEnabled(false); Check(!api.IsRunning(),"disable stops running session");
        api.SetEnabled(true); Tick(60); Check(!api.IsRunning(),"enable must not start automation");
        return "PASS: phone API, settings,  five casts, three fish + two direct catches, hook/collect once, menus, F6, bag, stamina, time, land, tool, warp";
    }
}
