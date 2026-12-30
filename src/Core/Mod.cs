using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AOSTAccess
{
    [BepInPlugin("grybyx.aostaccess", "AOSTAccess", Mod.Version)]
    public class Plugin : BaseUnityPlugin
    {
        private void Awake()
        {
            Mod.Init(Paths.GameRootPath);
        }
    }

    public static class Mod
    {
        public const string Version = "0.2.0";
        public static string GameDir;
        public static string DataDir;
        public static string ProtoDir;
        public static Harmony Harmony;
        public static Runner Runner;

        public static void Init(string gameRoot)
        {
            GameDir = gameRoot;
            DataDir = Path.Combine(gameRoot, "AOSTAccess");
            // read-only game folder: settings and logs go to %LOCALAPPDATA%\AOSTAccess (the speech server stays in the game folder)
            if (!Writable(DataDir))
            {
                string alt = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AOSTAccess");
                try { Directory.CreateDirectory(alt); } catch { }
                SettingsDir = alt;
            }
            else SettingsDir = DataDir;
            ProtoDir = Path.Combine(SettingsDir, "Protokolle");
            try { Directory.CreateDirectory(ProtoDir); } catch { }
            Log.Init();
            Log.Write("AOSTAccess " + Version + " startet. Unity " + Application.unityVersion + ", Spielordner " + gameRoot + (SettingsDir != DataDir ? ", Daten in " + SettingsDir : ""));
            Settings.Load();
            Speech.Start();
            SceneHelp.Init(DataDir);
            try
            {
                Harmony = new Harmony("grybyx.aostaccess");
                Patches.Apply(Harmony);
            }
            catch (Exception e) { Log.Error("Patches", e); }
            GameObject go = new GameObject("AOSTAccessRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            Runner = go.AddComponent<Runner>();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        /// <summary>Folder for settings, logs and protocols (the mod folder, or %LOCALAPPDATA%\AOSTAccess).</summary>
        public static string SettingsDir;

        private static bool Writable(string dir)
        {
            try
            {
                Directory.CreateDirectory(dir);
                string p = Path.Combine(dir, "schreibtest.tmp");
                File.WriteAllText(p, "x");
                File.Delete(p);
                return true;
            }
            catch { return false; }
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            try
            {
                Log.Write("Szene geladen: " + scene.name + " (" + mode + ")");
                UiReader.OnSceneLoaded(scene.name);
                Combat.OnSceneLoaded();
                Missions.OnSceneLoaded();
                Navigator.OnSceneLoaded();
            }
            catch (Exception e) { Log.Error("OnSceneLoaded", e); }
        }
    }

    /// <summary>Main loop object; lives for the whole game session.</summary>
    public class Runner : MonoBehaviour
    {
        private float _startTime;
        private bool _announced;
        private bool _ready;

        private void Start()
        {
            _startTime = Time.realtimeSinceStartup;
        }

        private void Update()
        {
            try
            {
                ModInput.Poll();
                Speech.Update();
                GameInfo.Update();
                float t = Time.realtimeSinceStartup - _startTime;

                if (!_announced && t > 1.0f && (GameInfo.LanguageKnown || t > 12f))
                {
                    _announced = true;
                    Speech.ApplyLanguage(true);
                    Speech.Say(Loc.T("start", Mod.Version), true);
                    if (Settings.FirstStartPending()) ModMenu.Open(true);
                    _ready = true;
                }

                // Alt+F4 always ends the game, whatever is open
                if (ModInput.Alt() && Input.GetKeyDown(KeyCode.F4)) { Log.Write("Alt+F4"); Application.Quit(); return; }
                SceneHelp.Pump();
                if (SceneHelp.Active) { SceneHelp.Update(); return; }
                if (Controls.Active) { if (ModInput.CtrlAlone()) Speech.Stop(); Controls.Update(); return; }
                if (ModInput.CtrlAlone()) Speech.Stop();

                if (ModMenu.IsOpen)
                {
                    ModMenu.Update();
                    return;
                }
                if (!_ready) return;

                if (ModInput.KeyPlain(KeyCode.F11) || (Settings.PadKeys && ModInput.PadDown(Pad.Back)))
                {
                    ModMenu.Open(false);
                    return;
                }
                SceneHelp.Update();
                if (SceneHelp.Active) return;
                Hotkeys.Update();
                Controls.Update();
                if (Controls.Active) return;
                Combat.Update();
                Missions.Update();
                try { Navigator.Update(); } catch (Exception e) { Log.Error("Navigator", e); }
            }
            catch (Exception e) { Log.Error("Update", e); }
        }

        private void OnGUI()
        {
            if (ModMenu.IsOpen) ModMenu.Draw();
        }

        private void LateUpdate()
        {
            try
            {
                if (ModMenu.IsOpen || Controls.Active || SceneHelp.Active || !_ready) return;
                UiReader.LateUpdate();
            }
            catch (Exception e) { Log.Error("LateUpdate", e); }
        }

        private void OnApplicationQuit()
        {
            try { Settings.Save(); } catch { }
            try { SceneHelp.Shutdown(); } catch { }
            try { Speech.Shutdown(); } catch { }
        }
    }
}
