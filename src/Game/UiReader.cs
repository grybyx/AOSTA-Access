using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using Gameplay;
using Gameplay.DialogModule;
using Gameplay.Menu;
using Gameplay.SavedDatas;
using TMPro;
using GameSlot = Gameplay.Menu.GameSlot;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Menus (the game's own cursor of every MenuItemList), act and mission selection, comic dialogs and all other
    /// texts on screen (titles, descriptions, pop-ups, results, subtitles).</summary>
    public static class UiReader
    {
        // ---------------- text watcher ----------------
        private class TState
        {
            public string Last = "";
            public bool Vis;
            public int Kind = -1;   // -1 unknown, 0 normal, 1 excluded, 2 subtitle
            public float[] Changes = new float[6];
            public int ChangeIdx;
            public float MutedUntil;
            public int Seen;
        }

        private class NewText
        {
            public string Text;
            public Vector3 Pos;
            public float Height;
            public int Kind;
        }

        private static readonly Dictionary<int, TState> _st = new Dictionary<int, TState>();
        private static readonly Dictionary<string, float> _recent = new Dictionary<string, float>();
        private static readonly HashSet<int> _excludedIds = new HashSet<int>();
        private static readonly List<NewText> _new = new List<NewText>();
        private static float _newAt;
        private static float _nextPoll;
        private static float _sceneAt = -10f;

        // ---------------- menu focus ----------------
        private static MenuItem _pendingItem;
        private static float _pendingAt;
        private static MenuItem _focus;
        private static string _focusText = "";
        private static string _focusValue = "";
        private static MenuItem _valueItem;
        private static float _valueAt;
        private static float _screenAt = -10f;
        private static float _focusAt = -10f;
        private static MenuItemList _screenList;

        // ---------------- act / mission selection ----------------
        private static MissionItem _pendingMission;
        private static bool _pendingAct, _pendingDifficulty;
        private static float _actAt;
        private static bool _actHintSaid;
        private static bool _dialogHintSaid;

        private static readonly FieldInfo _fMenuItems = typeof(MenuItemList).GetField("menuItems", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fListHidden = typeof(MenuItemList).GetField("hidden", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fAchieved = typeof(MissionItem).GetField("achievedDifficulty", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fActName = typeof(ActSelection).GetField("actName", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fDiffFrame = typeof(ActSelection).GetField("difficultyTextFrame", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

        public static void OnSceneLoaded(string scene)
        {
            _st.Clear();
            _excludedIds.Clear();
            _new.Clear();
            _focus = null; _pendingItem = null; _valueItem = null;
            _pendingMission = null; _pendingAct = false; _pendingDifficulty = false;
            _sceneAt = Time.realtimeSinceStartup;
        }

        // ================= menu items (patches) =================

        public static void OnSelect(MenuItem item)
        {
            if (item == null) return;
            _pendingItem = item;
            _pendingAt = Time.realtimeSinceStartup;
        }

        public static void OnText(MenuItem item)
        {
            if (item == null || item != _focus || item == _pendingItem) return;
            _valueItem = item;
            _valueAt = Time.realtimeSinceStartup;
        }

        public static void OnReEnter(MenuItemList list)
        {
            _screenAt = Time.realtimeSinceStartup;
            _screenList = list;
            Log.Verbose("Menue betreten: " + GameInfo.Path(list.transform));
        }

        private static bool ItemVisible(MenuItem item)
        {
            try
            {
                if (item == null || !item.isActiveAndEnabled) return false;
                MenuItemList l = item.currentMenuItemList;
                if (l != null)
                {
                    if (!l.isActiveAndEnabled) return false;
                    if (_fListHidden != null && (bool)_fListHidden.GetValue(l)) return false;
                }
                return true;
            }
            catch { return false; }
        }

        private static string TextOf(MenuText t)
        {
            if (t == null || t.textMesh == null || !t.isActiveAndEnabled) return "";
            return GameInfo.Clean(t.textMesh.text);
        }

        /// <summary>Label and value of a menu entry ("Musik", "8").</summary>
        private static void Parts(MenuItem item, out string label, out string value)
        {
            label = ""; value = "";
            MenuItemTriggerKeyBinding kb = item.GetComponent<MenuItemTriggerKeyBinding>();
            if (kb != null && kb.titleText != null)
            {
                label = TextOf(kb.titleText);
                value = TextOf(item.menuText);
                if (item.valueText != null && item.valueText != item.menuText) value = (value + " " + TextOf(item.valueText)).Trim();
                return;
            }
            label = TextOf(item.menuText);
            if (item.valueText != null && item.valueText != item.menuText) value = TextOf(item.valueText);
            if (label.Length == 0 && value.Length == 0)
            {
                try { if (item.trigger != null) label = GameInfo.Clean(Localization.Text(item.trigger.Title())); } catch { }
            }
            if (label.Length == 0) { label = value; value = ""; }
            if (string.Equals(label, value, StringComparison.OrdinalIgnoreCase)) value = "";
            if (value.Length == 0)
            {
                string side = SideLabel(item);
                if (side.Length > 0 && !string.Equals(side, label, StringComparison.OrdinalIgnoreCase)) { value = label; label = side; }
            }
        }

        private static string Position(MenuItem item)
        {
            try
            {
                MenuItemList l = item.currentMenuItemList;
                if (l == null || _fMenuItems == null) return "";
                MenuItem[] all = _fMenuItems.GetValue(l) as MenuItem[];
                if (all == null) return "";
                int n = 0, idx = -1;
                foreach (MenuItem m in all)
                {
                    if (m == null || !m.isActiveAndEnabled || !m.IsSelectable) continue;
                    if (m == item) idx = n;
                    n++;
                }
                if (idx < 0 || n < 2) return "";
                return Loc.T("pos", idx + 1, n);
            }
            catch { return ""; }
        }

        private static readonly System.Text.RegularExpressions.Regex _hint = new System.Text.RegularExpressions.Regex("^(A|B|X|Y|LB|RB|LT|RT|Start|Escape) ");

        /// <summary>Button legend ("X Entfernen B Zurück"): read after the entry, not as a title.</summary>
        private static bool IsButtonHint(string s) { return _hint.IsMatch(s); }

        private static float WorldHeight(TMP_Text t)
        {
            try
            {
                RectTransform rt = t.rectTransform;
                float h = rt.rect.height * Mathf.Abs(rt.lossyScale.y);
                return h > 0 ? h : 30f * Mathf.Abs(rt.lossyScale.y);
            }
            catch { return 0f; }
        }

        /// <summary>Rows (world y and half height) of the entries of a menu, to tell entry labels from titles.</summary>
        private static List<Vector2> Rows(MenuItemList l)
        {
            List<Vector2> rows = new List<Vector2>();
            try
            {
                MenuItem[] all = _fMenuItems != null ? _fMenuItems.GetValue(l) as MenuItem[] : null;
                if (all == null) return rows;
                foreach (MenuItem m in all)
                {
                    if (m == null || !m.isActiveAndEnabled) continue;
                    MenuText mt = m.menuText != null ? m.menuText : m.valueText;
                    if (mt == null || mt.textMesh == null) continue;
                    rows.Add(new Vector2(mt.transform.position.y, Mathf.Max(WorldHeight(mt.textMesh) * 0.6f, 0.001f)));
                }
            }
            catch { }
            return rows;
        }

        private static bool OnRow(List<Vector2> rows, float y)
        {
            foreach (Vector2 r in rows) if (Mathf.Abs(r.x - y) <= r.y) return true;
            return false;
        }

        /// <summary>Name of an option whose entry only shows its value: the text on the same row outside the entry.</summary>
        private static string SideLabel(MenuItem item)
        {
            try
            {
                if (item.valueText != null || item.menuText == null || item.menuText.textMesh == null) return "";
                if (item.GetComponent<MenuItemTriggerChangeValue>() == null) return "";
                Transform parent = item.transform.parent;
                if (parent == null) return "";
                TMP_Text own = item.menuText.textMesh;
                float y = own.transform.position.y;
                float tol = Mathf.Max(WorldHeight(own) * 0.6f, 0.001f);
                string best = "";
                float bestDx = float.MaxValue;
                foreach (TMP_Text t in parent.GetComponentsInChildren<TMP_Text>())
                {
                    if (t == own || t.GetComponentInParent<MenuItem>() != null || !GameInfo.Visible(t)) continue;
                    if (Mathf.Abs(t.transform.position.y - y) > tol) continue;
                    float dx = Mathf.Abs(t.transform.position.x - own.transform.position.x);
                    string c = GameInfo.Clean(t.text);
                    if (!GameInfo.HasLetters(c) || dx >= bestDx) continue;
                    best = c; bestDx = dx;
                }
                return best;
            }
            catch { return ""; }
        }

        // ---------------- save slots and hero selection ----------------
        private static readonly FieldInfo _fSlotName = typeof(GameSlot).GetField("slotNameText", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fSlotAct = typeof(GameSlot).GetField("slotAct", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fSlotDesc = typeof(GameSlot).GetField("slotDescription", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static readonly FieldInfo _fSlotDiff = typeof(GameSlot).GetField("slotDifficulty", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        private static GameSlot _slot;
        private static GameSlot _pendingSlot;
        private static float _slotAt;
        private static string _slotDiffSaid = "";

        private static string FieldText(FieldInfo f, object o)
        {
            TMP_Text t = f != null ? f.GetValue(o) as TMP_Text : null;
            return t != null ? GameInfo.Clean(t.text) : "";
        }

        private static GameSlot SelectedSlot()
        {
            if (_slot != null && _slot.isActiveAndEnabled && _slot.selected) return _slot;
            foreach (GameSlot g in UnityEngine.Object.FindObjectsOfType<GameSlot>()) if (g.selected) return g;
            return null;
        }

        /// <summary>"Speicherdatei 2: Akt I, Docks im Nieselregen, Einfach. 2 von 3"</summary>
        private static string SlotText(GameSlot g)
        {
            List<string> parts = new List<string>();
            string act = FieldText(_fSlotAct, g), desc = FieldText(_fSlotDesc, g), diff = FieldText(_fSlotDiff, g);
            if (act.Length > 0) parts.Add(act);
            if (desc.Length > 0) parts.Add(act.Length > 0 ? desc : desc.TrimEnd('!').ToLowerInvariant());
            if (diff.Length > 0) parts.Add(Loc.T("difficulty", diff));
            string s = FieldText(_fSlotName, g) + ": " + string.Join(", ", parts.ToArray());
            int n = 0;
            try { n = g.transform.parent != null ? g.transform.parent.GetComponentsInChildren<GameSlot>().Length : 0; } catch { }
            if (n > 1) s += ". " + Loc.T("pos", g.slotIndex + 1, n);
            return s;
        }

        public static void OnSlotSelect(GameSlot g)
        {
            _pendingSlot = g;
            _slotAt = Time.realtimeSinceStartup;
        }

        private static void HandleSlot(float now)
        {
            if (_pendingSlot != null && now - _slotAt > 0.06f && _pendingItem == null)
            {
                GameSlot g = _pendingSlot;
                _pendingSlot = null;
                if (g == null || !g.isActiveAndEnabled || !g.selected) return;
                bool same = g == _slot;
                _slot = g;
                _slotDiffSaid = FieldText(_fSlotDiff, g);
                // the focus of a new screen already says the slot
                if (now - _focusAt < 0.7f) return;
                if (!Settings.Menus) return;
                string s = SlotText(g);
                Log.Text("Speicherdatei", s);
                Speech.Say(s, true);
                return;
            }
            // Y changes the difficulty of the selected slot
            if (_slot != null && _slot.isActiveAndEnabled && _slot.selected)
            {
                string d = FieldText(_fSlotDiff, _slot);
                if (d != _slotDiffSaid)
                {
                    _slotDiffSaid = d;
                    if (d.Length > 0 && Settings.Menus) Speech.Say(Loc.T("difficulty", d), true);
                }
            }
        }

        private static string HeroText()
        {
            try
            {
                HeroSelection h = UnityEngine.Object.FindObjectOfType<HeroSelection>();
                if (h == null || !h.isActiveAndEnabled) return "";
                string s = Loc.T("hero_choice", GameSettings.player1HeroName);
                if (!GameSettings.solo) s += ", " + Loc.T("hero_p2", GameSettings.player2HeroName);
                return s;
            }
            catch { return ""; }
        }

        public static void OnHeroChange(bool animated)
        {
            if (!animated || !Settings.Menus) return;
            string s = HeroText();
            if (s.Length > 0) Speech.Say(s, true);
        }

        private static string FocusText(MenuItem item, out string value)
        {
            string label;
            Parts(item, out label, out value);
            if (label == "?" || label.Length == 0)
            {
                GameSlot g = SelectedSlot();
                if (g != null) { _slot = g; _slotDiffSaid = FieldText(_fSlotDiff, g); value = "?"; return SlotText(g); }
            }
            StringBuilder sb = new StringBuilder(label);
            if (value.Length > 0) sb.Append(": ").Append(value);
            try { if (!IsUnlocked.Unlocked(item.transform) || (item.menuText != null && !IsUnlocked.Unlocked(item.menuText.transform))) sb.Append(", ").Append(Loc.T("locked")); } catch { }
            string pos = Position(item);
            if (pos.Length > 0) sb.Append(". ").Append(pos);
            string hero = HeroText();
            if (hero.Length > 0) sb.Append(". ").Append(hero).Append(". ").Append(Loc.T("hero_hint"));
            return sb.ToString();
        }

        private static void HandleFocus(float now)
        {
            if (_pendingItem != null)
            {
                // a new screen: give its title a moment to appear, it is read first
                float wait = now - _screenAt < 0.4f ? 0.3f : 0.05f;
                if (now - _pendingAt < wait) return;
                MenuItem item = _pendingItem;
                _pendingItem = null;
                if (!ItemVisible(item) || item.trigger == null || !item.trigger.IsSelected()) return;
                bool newScreen = now - _screenAt < 1.0f || _focus == null || (_focus != null && _focus.currentMenuItemList != item.currentMenuItemList);
                _focus = item;
                if (!Settings.Menus) return;
                string value;
                string txt = FocusText(item, out value);
                _focusValue = value;
                if (txt.Length == 0) return;
                List<string> parts = new List<string>();
                List<string> after = new List<string>();
                if (newScreen)
                {
                    Poll(now);
                    // titles (short texts) before the entry, longer texts (descriptions, hints) after it;
                    // labels on the rows of the entries belong to the entries and are read with them
                    SortNew();
                    List<Vector2> rows = item.currentMenuItemList != null ? Rows(item.currentMenuItemList) : new List<Vector2>();
                    foreach (NewText n in _new)
                    {
                        Remember(n.Text, now);
                        if (OnRow(rows, n.Pos.y)) continue;
                        if (n.Text.Length <= 40 && parts.Count < 2 && !IsButtonHint(n.Text)) parts.Add(n.Text);
                        else if (after.Count < 4) after.Add(n.Text);
                    }
                    _new.Clear();
                }
                parts.Add(txt);
                parts.AddRange(after);
                _focusText = txt;
                _focusAt = now;
                string all = Join(parts);
                Log.Text("Menue", all);
                Speech.Say(all, true);
                return;
            }
            if (_valueItem != null && now - _valueAt > 0.04f)
            {
                MenuItem item = _valueItem;
                _valueItem = null;
                if (item != _focus || !ItemVisible(item) || !Settings.Menus) return;
                string label, value;
                Parts(item, out label, out value);
                string v = value.Length > 0 ? value : label;
                if (v.Length == 0 || v == _focusValue || v == "?") return;
                _focusValue = v;
                Log.Text("Wert", v);
                Speech.Say(v, true);
            }
        }

        public static void RepeatFocus()
        {
            if (_focus != null && ItemVisible(_focus))
            {
                string v;
                Speech.Say(FocusText(_focus, out v), true);
            }
            else Speech.Say(Loc.T("no_focus"), true);
        }

        public static bool MenuActive
        {
            get { return _focus != null && ItemVisible(_focus) && _focus.trigger != null && _focus.trigger.IsSelected(); }
        }

        // ================= act and mission selection =================

        public static void OnMissionSelect(MissionItem m)
        {
            _pendingMission = m;
            _actAt = Time.realtimeSinceStartup;
            try { ActSelection a = SingletonBaseObject<ActSelection>.CurrentOrNull; if (a != null && a.missionName != null) _excludedIds.Add(a.missionName.GetInstanceID()); } catch { }
        }

        public static void OnActName(ActSelection a)
        {
            _pendingAct = true;
            _actAt = Time.realtimeSinceStartup;
            try
            {
                TMP_Text t = _fActName != null ? _fActName.GetValue(a) as TMP_Text : null;
                if (t != null) _excludedIds.Add(t.GetInstanceID());
            }
            catch { }
        }

        public static void OnDifficulty(ActSelection a)
        {
            _pendingDifficulty = true;
            _actAt = Time.realtimeSinceStartup;
            try
            {
                MenuBottomTextFrame f = _fDiffFrame != null ? _fDiffFrame.GetValue(a) as MenuBottomTextFrame : null;
                if (f != null && f.bottomText != null) _excludedIds.Add(f.bottomText.GetInstanceID());
            }
            catch { }
        }

        private static string DifficultyName(GameSettings.Difficulty d)
        {
            try
            {
                string s = GameInfo.Clean(Localization.Text(d.ToString()));
                if (s.Length > 0 && s != d.ToString()) return s;
            }
            catch { }
            return d.ToString();
        }

        private static string MissionText(MissionItem m)
        {
            List<string> parts = new List<string>();
            string desc = "";
            try { desc = GameInfo.Clean(m.Description()); } catch { }
            parts.Add(Loc.T("mission_n", m.missionId) + (desc.Length > 0 ? ": " + desc : ""));
            try
            {
                GameSettings.Difficulty ach = _fAchieved != null ? (GameSettings.Difficulty)_fAchieved.GetValue(m) : GameSettings.Difficulty.Null;
                parts.Add(ach == GameSettings.Difficulty.Null ? Loc.T("mission_open") : Loc.T("mission_done", DifficultyName(ach)));
            }
            catch { }
            try
            {
                bool racing = GameSettings.SceneResource(m.missionId).specialTag == "Racing";
                MissionStats st = All.allMissionStats.GetMissionStats(m.missionId, GameSettings.difficulty);
                if (st != null)
                {
                    if (!racing && st.TopScore > 0) parts.Add(Loc.T("top_score", st.TopScore));
                    else if (racing && st.TopTimer > 0)
                    {
                        TimeSpan ts = TimeSpan.FromMilliseconds(st.TopTimer * 10);
                        parts.Add(Loc.T("top_time", Mathf.FloorToInt((float)ts.TotalSeconds), ts.Milliseconds / 10));
                    }
                }
            }
            catch { }
            return Join(parts);
        }

        private static void HandleAct(float now)
        {
            if (!_pendingAct && _pendingMission == null && !_pendingDifficulty) return;
            if (now - _actAt < 0.08f) return;
            List<string> parts = new List<string>();
            ActSelection a = null;
            try { a = SingletonBaseObject<ActSelection>.CurrentOrNull; } catch { }
            bool interrupt = true;
            if (_pendingAct && a != null)
            {
                TMP_Text t = _fActName != null ? _fActName.GetValue(a) as TMP_Text : null;
                if (t != null) parts.Add(GameInfo.Clean(t.text));
            }
            if (_pendingMission != null) parts.Add(MissionText(_pendingMission));
            if (_pendingDifficulty)
            {
                parts.Add(Loc.T("difficulty", DifficultyName(GameSettings.difficulty)));
                // the difficulty also changes the records of the mission
                if (!_pendingAct && _pendingMission == null && a != null)
                {
                    try { FieldInfo f = typeof(ActSelection).GetField("selected", BindingFlags.Instance | BindingFlags.NonPublic); MissionSelection ms = f != null ? f.GetValue(a) as MissionSelection : null; if (ms != null && ms.selected != null) parts.Add(MissionText(ms.selected)); } catch { }
                }
            }
            if (!_actHintSaid && (_pendingAct || _pendingMission != null))
            {
                _actHintSaid = true;
                parts.Add(Loc.T("act_hint"));
            }
            _pendingAct = false; _pendingMission = null; _pendingDifficulty = false;
            string s = Join(parts);
            if (s.Length == 0 || !Settings.Menus) return;
            Log.Text("Auswahl", s);
            Speech.Say(s, interrupt);
        }

        // ================= comic dialogs =================

        public static void OnDialogLine(DialogFrameActorTemplate actor, string textId)
        {
            try
            {
                if (!Settings.Dialogs) return;
                string name = GameInfo.Clean(Localization.Text(actor.actorName));
                string text = GameInfo.Clean(Localization.Text(textId));
                if (text.Length == 0 || text == "?") return;
                string s = (name.Length > 0 && name != "?" ? name + ": " : "") + text;
                Log.Text("Dialog", s);
                Speech.Say(s, true);
                if (!_dialogHintSaid)
                {
                    _dialogHintSaid = true;
                    Speech.Queue(Loc.T("dialog_hint"));
                }
            }
            catch (Exception e) { Log.Error("OnDialogLine", e); }
        }

        // ================= text watcher =================

        private static int KindOf(TMP_Text t)
        {
            try
            {
                Transform tr = t.transform;
                int depth = 0;
                while (tr != null && depth < 30)
                {
                    foreach (Component c in tr.GetComponents<Component>())
                    {
                        if (c == null) continue;
                        if (c is MenuItem) return 1;
                        string n = c.GetType().Name;
                        if (n.StartsWith("Hud") || n.StartsWith("ScoreInfo") || n == "StrikeImpactOno" || n.StartsWith("Dialog") && n != "DialogBox"
                            || n == "VersionText" || n.StartsWith("Debug") || n.StartsWith("DisplayDebug") || n == "PlayerDebugDisplay"
                            || n.StartsWith("LoadingBar") || n == "RacingMiniMap" || n == "CreditTextBlock" || n == "GoMessage" || n == "ScoreBonus" || n == "GameSlot" || n == "HeroPanel" || n == "HeroSelection")
                            return 1;
                        if (c is GameVideoPlayer) return 2;
                    }
                    tr = tr.parent;
                    depth++;
                }
            }
            catch { }
            return 0;
        }

        private static bool Noise(string s)
        {
            if (s.Length == 0) return true;
            // short numbers stay (count down "3", page "1/5"); longer ones are scores and counters
            if (!GameInfo.HasLetters(s)) return s.Length > 5 || !GameInfo.HasDigit(s);
            if (s.Length < 14 && GameInfo.DigitShare(s) > 0.5f) return true;
            string l = s.ToLowerInvariant();
            if (l.Contains("copyright") || l.Contains("©") || l.Contains("all rights reserved") || l.StartsWith("version ") || l.StartsWith("v0.") || l.StartsWith("v1.")) return true;
            if (l == "new text" || l == "text" || l == "?" || l == "title") return true;
            return false;
        }

        private static readonly System.Text.RegularExpressions.Regex _frac = new System.Text.RegularExpressions.Regex("^([0-9]+) ?/ ?([0-9]+)$");

        /// <summary>"1/5" is spoken as "1 von 5".</summary>
        private static string Fraction(string s)
        {
            System.Text.RegularExpressions.Match m = _frac.Match(s);
            return m.Success ? Loc.T("pos", m.Groups[1].Value, m.Groups[2].Value) : s;
        }

        private static void Remember(string s, float now) { _recent[s] = now; }

        private static bool Recent(string s, float now, float secs)
        {
            float t;
            return _recent.TryGetValue(s, out t) && now - t < secs;
        }

        private static int _pollNo;

        private static void Poll(float now)
        {
            _pollNo++;
            TMP_Text[] all;
            try { all = UnityEngine.Object.FindObjectsOfType<TMP_Text>(); }
            catch (Exception e) { Log.Error("Poll", e); return; }
            bool quietStart = now - _sceneAt < 0.3f;
            foreach (TMP_Text t in all)
            {
                if (t == null) continue;
                int id = t.GetInstanceID();
                TState st;
                if (!_st.TryGetValue(id, out st)) { st = new TState(); _st[id] = st; }
                st.Seen = _pollNo;
                if (st.Kind < 0) st.Kind = KindOf(t);
                if (st.Kind == 1 || _excludedIds.Contains(id)) continue;
                bool vis = GameInfo.Visible(t);
                string txt = vis ? Fraction(GameInfo.Clean(t.text)) : "";
                if (!vis)
                {
                    if (st.Vis && st.Last.Length > 0) Remember(st.Last, now);
                    st.Vis = false;
                    continue;
                }
                if (st.Vis && txt == st.Last) continue;
                bool changed = st.Vis && txt != st.Last;
                st.Vis = true;
                st.Last = txt;
                if (changed)
                {
                    st.Changes[st.ChangeIdx] = now;
                    st.ChangeIdx = (st.ChangeIdx + 1) % st.Changes.Length;
                    int n = 0;
                    foreach (float c in st.Changes) if (now - c < 3f) n++;
                    if (n > 4) { st.MutedUntil = now + 10f; Log.Verbose("Zaehler stumm: " + GameInfo.Path(t.transform)); }
                }
                if (now < st.MutedUntil) continue;
                if (txt.Length <= 2 && GameInfo.Path(t.transform).Contains("LoadingScene")) txt = Loc.T("loading_done", txt);
                if (Noise(txt)) continue;
                if (st.Kind == 2 && !Settings.Subtitles) continue;
                if (st.Kind == 0 && !Settings.ScreenTexts) continue;
                if (Recent(txt, now, 3f)) continue;
                if (quietStart) { Remember(txt, now); continue; }
                bool dup = false;
                foreach (NewText x in _new) if (x.Text == txt) dup = true;
                if (dup) continue;
                if (_new.Count == 0) _newAt = now;
                _new.Add(new NewText { Text = txt, Pos = t.transform.position, Height = WorldHeight(t), Kind = st.Kind });
                Log.Text("Text", txt + "   [" + GameInfo.Path(t.transform) + "]");
            }
            // texts of objects that were switched off: no longer visible, read again when they come back
            foreach (TState st in _st.Values)
            {
                if (st.Seen == _pollNo || !st.Vis) continue;
                st.Vis = false;
                if (st.Last.Length > 0) Remember(st.Last, now);
            }
            if (_st.Count > 3000) _st.Clear();
        }

        private static void SortNew()
        {
            _new.Sort(delegate (NewText a, NewText b)
            {
                if (Mathf.Abs(a.Pos.y - b.Pos.y) > 1f) return b.Pos.y.CompareTo(a.Pos.y);
                return a.Pos.x.CompareTo(b.Pos.x);
            });
        }

        private static string Join(List<string> parts)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string p in parts)
            {
                if (string.IsNullOrEmpty(p)) continue;
                if (sb.Length > 0)
                {
                    char last = sb[sb.Length - 1];
                    sb.Append(".!?:,;".IndexOf(last) >= 0 ? " " : ". ");
                }
                sb.Append(p);
            }
            return sb.ToString();
        }

        public static void LateUpdate()
        {
            float now = Time.realtimeSinceStartup;
            HandleAct(now);
            HandleFocus(now);
            HandleSlot(now);
            if (now >= _nextPoll)
            {
                _nextPoll = now + 0.2f;
                Poll(now);
            }
            // new texts outside of a focus change: after a short calm, queued behind what is being said
            if (_new.Count > 0 && _pendingItem == null && now - _newAt > 0.07f)
            {
                SortNew();
                List<Vector2> rows = MenuActive && _focus.currentMenuItemList != null ? Rows(_focus.currentMenuItemList) : null;
                List<string> parts = new List<string>();
                for (int i = 0; i < _new.Count && parts.Count < 10; i++)
                {
                    Remember(_new[i].Text, now);
                    if (rows != null && OnRow(rows, _new[i].Pos.y)) continue;
                    parts.Add(_new[i].Text);
                }
                _new.Clear();
                string s = Join(parts);
                if (s.Length > 0) Speech.Say(s, false);
            }
            if (_recent.Count > 400)
            {
                List<string> old = new List<string>();
                foreach (KeyValuePair<string, float> kv in _recent) if (now - kv.Value > 10f) old.Add(kv.Key);
                foreach (string k in old) _recent.Remove(k);
            }
        }

        /// <summary>F2: everything readable on screen, top to bottom, with the selected menu entry.</summary>
        public static void ReadScreen()
        {
            List<NewText> list = new List<NewText>();
            try
            {
                foreach (TMP_Text t in UnityEngine.Object.FindObjectsOfType<TMP_Text>())
                {
                    if (t == null || !GameInfo.Visible(t)) continue;
                    TState st;
                    int kind = _st.TryGetValue(t.GetInstanceID(), out st) && st.Kind >= 0 ? st.Kind : KindOf(t);
                    if (kind == 1) continue;
                    string s = GameInfo.Clean(t.text);
                    if (!GameInfo.HasLetters(s)) continue;
                    bool dup = false;
                    foreach (NewText x in list) if (x.Text == s) dup = true;
                    if (!dup) list.Add(new NewText { Text = s, Pos = t.transform.position });
                }
            }
            catch (Exception e) { Log.Error("ReadScreen", e); }
            list.Sort(delegate (NewText a, NewText b)
            {
                if (Mathf.Abs(a.Pos.y - b.Pos.y) > 1f) return b.Pos.y.CompareTo(a.Pos.y);
                return a.Pos.x.CompareTo(b.Pos.x);
            });
            List<string> parts = new List<string>();
            foreach (NewText n in list) parts.Add(n.Text);
            if (MenuActive) { string v; parts.Add(Loc.T("selected", FocusText(_focus, out v))); }
            string all = Join(parts);
            Speech.Say(all.Length > 0 ? all : Loc.T("screen_empty"), true);
        }
    }
}
