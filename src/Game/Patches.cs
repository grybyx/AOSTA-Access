using System;
using System.Collections.Generic;
using System.Reflection;
using Gameplay;
using Gameplay.Actor;
using Gameplay.DialogModule;
using Gameplay.Fight;
using Gameplay.Menu;
using Gameplay.Player;
using HarmonyLib;
using TMPro;
using GameSlot = Gameplay.Menu.GameSlot;

namespace AOSTAccess
{
    /// <summary>Harmony patches on the game. Every patch is applied on its own, so one missing method does not stop the rest.</summary>
    public static class Patches
    {
        private static Harmony _h;

        public static void Apply(Harmony h)
        {
            _h = h;
            Post(typeof(MenuItem), "Select", "MenuItemSelect");
            Post(typeof(MenuItem), "UpdateText", "MenuItemText");
            Post(typeof(MenuItemList), "ReEnter", "MenuListReEnter");
            Post(typeof(MissionItem), "Select", "MissionSelect");
            Post(typeof(GameSlot), "Select", "SlotSelect");
            Post(typeof(HeroSelection), "UpdatePanels", "HeroPanels");
            Post(typeof(ActSelection), "UpdateActName", "ActName");
            Post(typeof(ActSelection), "UpdateDifficulty", "ActDifficulty");
            Post(typeof(DialogFrameActorTemplate), "SetFocus", "DialogLine");
            Post(typeof(HudBoss), "LinkToActor", "BossLinked");
            Post(typeof(FightZone), "Begin", "ZoneBegin");
            Pre(typeof(FightZone), "Terminate", "ZoneEnd");
            Post(typeof(FightWave), "Begin", "WaveBegin");
            Pre(typeof(BaseLootCollector), "Collect", "LootCollect");
            Pre(typeof(Resource), "Sub", "ResourceSub", new[] { typeof(float) });
            Post(typeof(Main), "PlayUserInfo_NoEnoughEnergy", "NoEnergy");
            Post(typeof(Controller), "Process", "ControllerProcess");
            Pre(typeof(Daze), "Add", "DazeAdd");
            Pre(typeof(HudTimeLeft), "UpdateLocalTime", "TimeStep");
            Post(typeof(PlayerStateRacing), "IsNewBoostClicked", "RaceBoost");
            Pre(typeof(StrikableActor), "TriggerStrike", "StrikeActor");
        }

        private static MethodInfo Find(Type t, string name, Type[] args)
        {
            return args != null ? AccessTools.Method(t, name, args) : AccessTools.Method(t, name);
        }

        private static void Post(Type t, string name, string patch, Type[] args = null)
        {
            try
            {
                MethodInfo m = Find(t, name, args);
                if (m == null) { Log.Write("Patch fehlt: " + t.Name + "." + name); return; }
                _h.Patch(m, null, new HarmonyMethod(typeof(Patches).GetMethod(patch, BindingFlags.Static | BindingFlags.NonPublic)));
                Log.Verbose("Patch: " + t.Name + "." + name);
            }
            catch (Exception e) { Log.Error("Patch " + t.Name + "." + name, e); }
        }

        private static void Pre(Type t, string name, string patch, Type[] args = null)
        {
            try
            {
                MethodInfo m = Find(t, name, args);
                if (m == null) { Log.Write("Patch fehlt: " + t.Name + "." + name); return; }
                _h.Patch(m, new HarmonyMethod(typeof(Patches).GetMethod(patch, BindingFlags.Static | BindingFlags.NonPublic)));
                Log.Verbose("Patch: " + t.Name + "." + name);
            }
            catch (Exception e) { Log.Error("Patch " + t.Name + "." + name, e); }
        }

        // ---------------- menus ----------------
        private static void MenuItemSelect(MenuItem __instance)
        {
            try { UiReader.OnSelect(__instance); } catch (Exception e) { Log.Error("MenuItemSelect", e); }
        }

        private static void MenuItemText(MenuItem __instance)
        {
            try { UiReader.OnText(__instance); } catch (Exception e) { Log.Error("MenuItemText", e); }
        }

        private static void MenuListReEnter(MenuItemList __instance)
        {
            try { UiReader.OnReEnter(__instance); } catch (Exception e) { Log.Error("MenuListReEnter", e); }
        }

        private static void MissionSelect(MissionItem __instance)
        {
            try { UiReader.OnMissionSelect(__instance); } catch (Exception e) { Log.Error("MissionSelect", e); }
        }

        private static void SlotSelect(GameSlot __instance)
        {
            try { UiReader.OnSlotSelect(__instance); } catch (Exception e) { Log.Error("SlotSelect", e); }
        }

        private static void HeroPanels(bool animated)
        {
            try { UiReader.OnHeroChange(animated); } catch (Exception e) { Log.Error("HeroPanels", e); }
        }

        private static void ActName(ActSelection __instance)
        {
            try { UiReader.OnActName(__instance); } catch (Exception e) { Log.Error("ActName", e); }
        }

        private static void ActDifficulty(ActSelection __instance)
        {
            try { UiReader.OnDifficulty(__instance); } catch (Exception e) { Log.Error("ActDifficulty", e); }
        }

        private static void DialogLine(DialogFrameActorTemplate __instance, string textId)
        {
            UiReader.OnDialogLine(__instance, textId);
        }

        // ---------------- fight ----------------
        private static readonly FieldInfo _bossName = typeof(HudBoss).GetField("bossName", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        private static void BossLinked(HudBoss __instance, BaseActor a, bool __result)
        {
            try
            {
                if (!__result) return;
                TMP_Text t = _bossName != null ? _bossName.GetValue(__instance) as TMP_Text : null;
                Combat.OnBossLinked(a, t != null ? t.text : "");
            }
            catch (Exception e) { Log.Error("BossLinked", e); }
        }

        private static void ZoneBegin(FightZone __instance)
        {
            try { Combat.OnZoneBegin(__instance); } catch (Exception e) { Log.Error("ZoneBegin", e); }
        }

        private static void ZoneEnd(FightZone __instance)
        {
            try { Combat.OnZoneEnd(__instance); } catch (Exception e) { Log.Error("ZoneEnd", e); }
        }

        private static void WaveBegin(FightWave __instance)
        {
            try { Combat.OnWaveBegin(__instance); } catch (Exception e) { Log.Error("WaveBegin", e); }
        }

        private static void StrikeActor(StrikableActor __instance, IStrikerObject strikerObject)
        {
            try
            {
                Main p = strikerObject as Main;
                if (p != null && __instance.actor != null) Combat.OnHeroHitsActor(p, __instance.actor);
            }
            catch (Exception e) { Log.Error("StrikeActor", e); }
        }

        // ---------------- items ----------------
        private static void LootCollect(BaseLootCollector __instance, ILootCollector lootCollector)
        {
            Combat.OnCollect(__instance, lootCollector);
        }

        private static float _noEnergyAt = -10f;

        private static void NoEnergy(Main __instance)
        {
            try
            {
                if (__instance != GameInfo.Player) return;
                float now = UnityEngine.Time.realtimeSinceStartup;
                if (now - _noEnergyAt < 3f) return;
                _noEnergyAt = now;
                Combat.OnNoEnergy();
            }
            catch (Exception e) { Log.Error("NoEnergy", e); }
        }

        // ---------------- automatic walking ----------------
        private static float _driveErr = -100f;

        private static void ControllerProcess(Controller __instance)
        {
            try { AutoInput.After(__instance); }
            catch (Exception e)
            {
                AutoInput.Release();
                float now = UnityEngine.Time.realtimeSinceStartup;
                if (now - _driveErr > 5f) { _driveErr = now; Log.Error("AutoInput", e); }
            }
        }

        // ---------------- easier game (each switch on its own) ----------------
        private static Main HeroOf(Func<Main, bool> test)
        {
            PlayerManager pm = PlayerManager.Current;
            if (pm == null) return null;
            List<BasePlayer> list = pm.ActivePlayers;
            for (int i = 0; i < list.Count; i++)
            {
                Main m = list[i] as Main;
                if (m != null && m.settings != null && test(m)) return m;
            }
            return null;
        }

        private static bool IsEnemyHp(Resource r)
        {
            List<BaseActor> all = BaseActor.register.list;
            for (int i = 0; i < all.Count; i++)
            {
                BaseActor a = all[i];
                if (a != null && a.settings != null && ReferenceEquals(a.settings.hitPoints, r)) return !a.settings.isFriendly;
            }
            return false;
        }

        private static void ResourceSub(Resource __instance, ref float v)
        {
            if (v <= 0f || !(Settings.HelpInvulnerable || Settings.HelpHalfDamage || Settings.HelpEnergy || Settings.HelpStrong)) return;
            try
            {
                Resource r = __instance;
                if (HeroOf(delegate (Main m) { return ReferenceEquals(m.settings.hitPoints, r); }) != null)
                {
                    if (Settings.HelpInvulnerable) { v = 0f; Combat.OnHeroDamage(v); }
                    else if (Settings.HelpHalfDamage) v *= 0.5f;
                    return;
                }
                if (Settings.HelpEnergy && HeroOf(delegate (Main m) { return ReferenceEquals(m.settings.energy, r); }) != null) { v = 0f; return; }
                if (Settings.HelpStrong && IsEnemyHp(r)) v *= 2f;
            }
            catch (Exception e) { Log.Error("ResourceSub", e); }
        }

        private static bool DazeAdd(Daze __instance)
        {
            if (!Settings.HelpNoDaze) return true;
            try { Daze d = __instance; return HeroOf(delegate (Main m) { return ReferenceEquals(m.settings.daze, d); }) == null; }
            catch (Exception e) { Log.Error("DazeAdd", e); return true; }
        }

        private static readonly FieldInfo _tMax = typeof(HudTimeLeft).GetField("maxTime", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo _tChrono = typeof(HudTimeLeft).GetField("chronoMode", BindingFlags.Instance | BindingFlags.NonPublic);

        /// <summary>Time limit help: the clock runs normally but stops one second before the end.</summary>
        private static bool TimeStep(HudTimeLeft __instance)
        {
            if (!Settings.HelpNoTime) return true;
            try
            {
                if ((bool)_tChrono.GetValue(__instance))
                {
                    float max = (float)_tMax.GetValue(__instance);
                    return max > 100000f || __instance.TimeLeft < max - 1.05f;
                }
                return __instance.TimeLeft > 1.05f;
            }
            catch { return true; }
        }

        private static float _boostAt;

        /// <summary>Race help: holding a button counts like pressing it quickly.</summary>
        private static void RaceBoost(PlayerStateRacing __instance, ref bool __result)
        {
            if (!Settings.HelpRace || __result) { if (__result) _boostAt = UnityEngine.Time.time; return; }
            try
            {
                Main p = GameInfo.Player;
                if (p == null || !ReferenceEquals(p.states.racing, __instance) || UnityEngine.Time.time - _boostAt < 0.11f) return;
                PadControllerReader r = p.controller.padControllerReader;
                if (!r.IsSlapButtonPressed() && !r.IsPunchButtonPressed() && !r.IsJumpButtonPressed() && !r.IsCatchButtonPressed()) return;
                _boostAt = UnityEngine.Time.time;
                __result = true;
            }
            catch (Exception e) { Log.Error("RaceBoost", e); }
        }
    }
}
