using System;
using System.Collections.Generic;
using UnityEngine;

namespace AOSTAccess
{
    /// <summary>Mod texts in German and English. Game languages other than German use English mod texts.</summary>
    public static class Loc
    {
        private static readonly Dictionary<string, string[]> _t = new Dictionary<string, string[]>();

        public static bool IsGerman
        {
            get
            {
                if (Settings.ModLang == 1) return true;
                if (Settings.ModLang == 2) return false;
                if (GameInfo.LanguageKnown) return GameInfo.Language == SystemLanguage.German;
                try
                {
                    // before the game language is known: the Windows display language
                    return System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de";
                }
                catch { return true; }
            }
        }

        private static void A(string key, string de, string en) { _t[key] = new string[] { de, en }; }

        public static string TryT(string key)
        {
            string[] v;
            if (!_t.TryGetValue(key, out v)) return null;
            return IsGerman ? v[0] : v[1];
        }

        public static string T(string key, params object[] args)
        {
            string s = TryT(key);
            if (s == null) return key;
            if (args != null && args.Length > 0)
            {
                try { return string.Format(s, args); } catch { return s; }
            }
            return s;
        }

        static Loc()
        {
            // ---------------- general ----------------
            A("start", "AOSTAccess {0} geladen.", "AOSTAccess {0} loaded.");
            A("on", "an", "on");
            A("off", "aus", "off");
            A("pos", "{0} von {1}", "{0} of {1}");
            A("view_main", "Hauptmenü", "Main menu");
            A("view_keys", "Hoch/Runter: wählen   ·   Links/Rechts: ändern   ·   A/Enter: auslösen   ·   B/Rücktaste: zurück   ·   Y/F1: Hilfe   ·   Start, Ansicht oder F11: speichern und schließen", "Up/Down: select   ·   Left/Right: change   ·   A/Enter: activate   ·   B/Backspace: back   ·   Y/F1: help   ·   Start, View or F11: save and close");
            A("lang_auto", "automatisch wie das Spiel", "automatic, like the game");
            A("voice_auto", "automatisch", "automatic");
            A("unit_m", "Meter", "meters");
            A("unit_px", "Pixel", "pixels");
            A("lang_de", "Deutsch", "German");
            A("lang_en", "Englisch", "English");
            A("lang_fr", "Französisch", "French");
            A("lang_changed", "Sprache des Spiels: {0}.", "Game language: {0}.");
            A("submenu", "Untermenü", "submenu");
            A("rate", "Tempo {0}", "Rate {0}");
            A("meters", "{0} Meter", "{0} meters");
            A("meter1", "1 Meter", "1 meter");
            A("dir_left", "links", "left");
            A("dir_right", "rechts", "right");
            A("dir_back", "nach oben", "up");
            A("dir_front", "nach unten", "down");
            A("dir_here", "direkt bei dir", "right next to you");
            A("side_left", "links", "left");
            A("side_right", "rechts", "right");
            A("side_center", "vor dir", "in front of you");
            A("btn_view", "Ansicht-Taste", "View button");
            A("btn_up", "hoch", "up");
            A("btn_down", "runter", "down");
            A("btn_left", "links", "left");
            A("btn_right", "rechts", "right");
            A("btn_stick", "Stick", "stick");
            A("key_space", "Leertaste", "Space");
            A("key_enter", "Eingabe", "Enter");
            A("no_player", "Gerade nicht im Spiel.", "Not in a level right now.");
            A("marked", "Markiert.", "Marked.");

            // ---------------- mod menu ----------------
            A("menu_first", "Willkommen bei AOSTAccess, dem Zugänglichkeits-Mod für Asterix und Obelix: Slap Them All! Bitte stelle hier die Funktionen ein. Pfeiltasten oder Steuerkreuz hoch und runter wählen, links und rechts ändern, Eingabe oder A schaltet oder öffnet ein Untermenü, B oder Rücktaste geht zurück, F1 oder Y erklärt den Eintrag. Speichern und schließen startet das Spiel. Später öffnest du dieses Menü mit F11 oder der Ansicht-Taste.",
              "Welcome to AOSTAccess, the accessibility mod for Asterix and Obelix: Slap Them All! Please set up the features here. Arrow keys or d-pad up and down select, left and right change, Enter or A toggles or opens a submenu, B or Backspace goes back, F1 or Y explains the entry. Save and close starts the game. Later you open this menu with F11 or the View button.");
            A("menu_updated", "AOSTAccess wurde aktualisiert. Neu: Der Mod kann dich automatisch zum nächsten Kampfbereich laufen lassen. Neu sind auch einzelne Erleichterungen, ein Ton für Gegner in Schlagweite, eine eigene Boss-Ortung und die Szenenbeschreibung auf Abruf. Speichern und schließen setzt das Spiel fort.", "AOSTAccess was updated. New: the mod can walk you to the next fight area automatically. Also new are separate assists, a tone for enemies within reach, a boss locator and scene description on demand. Save and close continues the game.");
            A("menu_open", "Mod-Menü. Das Spiel ist angehalten.", "Mod menu. The game is paused.");
            A("menu_saved", "Gespeichert. Weiter im Spiel.", "Saved. Back to the game.");
            A("menu_discarded", "Änderungen verworfen. Weiter im Spiel.", "Changes discarded. Back to the game.");
            A("url_opened", "Öffne {0} im Browser. Mit Alt und Tab kommst du zurück ins Spiel.", "Opening {0} in the browser. Use Alt and Tab to return to the game.");
            A("url_failed", "Der Browser ließ sich nicht öffnen. Die Adresse steht in der Anleitung: {0}", "The browser could not be opened. The address is in the manual: {0}");

            A("m_sub_speech", "Sprache und Stimme", "Speech and voice");
            A("m_sub_texts", "Vorlesen", "Reading");
            A("m_sub_fight", "Gegner und Kampf", "Enemies and fighting");
            A("m_sub_nav", "Weg, Orientierung und Gegenstände", "Way, orientation and items");
            A("m_sub_sound", "Töne und Lautstärke", "Sounds and volume");
            A("m_sub_pad", "Controller", "Controller");
            A("m_sub_more", "Erweitert", "Advanced");
            A("m_back", "Zurück", "Back");
            A("m_back_help", "Zurück zum Hauptmenü. Auch mit B oder Rücktaste.", "Back to the main menu. Also with B or Backspace.");

            A("m_modlang", "Sprache des Mods", "Mod language");
            A("m_modlang_help", "Automatisch spricht der Mod die Sprache des Spiels mit einer passenden Stimme. Deutsch oder English legt die Sprache fest.", "Automatic follows the game language with a matching voice. Deutsch or English fixes the language.");
            A("m_speech", "Sprachausgabe", "Speech output");
            A("m_speech_help", "OneCore: die modernen Windows-Stimmen, empfohlen. SAPI: klassische SAPI-Stimmen. Screenreader: dein laufender Screenreader wie NVDA oder JAWS spricht, mit seiner Stimme und seinem Tempo, auch auf der Braillezeile. Läuft kein Screenreader, spricht OneCore. Die Änderung gilt sofort.", "OneCore: the modern Windows voices, recommended. SAPI: classic SAPI voices. Screen reader: your running screen reader such as NVDA or JAWS speaks, with its own voice and rate, also on the braille display. If no screen reader is running, OneCore speaks. The change applies immediately.");
            A("speech_onecore", "OneCore, Windows-Stimmen", "OneCore, Windows voices");
            A("speech_sapi", "SAPI", "SAPI");
            A("speech_reader", "Screenreader", "Screen reader");
            A("speech_noreader", "Kein Screenreader gefunden, es spricht {0}.", "No screen reader found, {0} speaks.");
            A("speech_fallback", "Gewählte Sprachausgabe nicht verfügbar, es spricht {0}.", "Chosen speech output not available, {0} speaks.");
            A("m_voice", "Stimme für {0}", "Voice for {0}");
            A("m_voice_help", "Stimme für die Sprache, in der der Mod gerade spricht, also die Sprache des Spiels oder die fest eingestellte Mod-Sprache. Automatisch nimmt die erste passende Stimme. Beim Screenreader gilt dessen Stimme.", "Voice for the language the mod speaks now, that is the game language or the fixed mod language. Automatic picks the first matching voice. With a screen reader its own voice is used.");
            A("m_rate", "Sprechtempo", "Speech rate");
            A("m_rate_help", "Tempo der Stimme von minus 5 bis 10. Im Spiel auch mit F7 und Umschalt plus F7. Nicht beim Screenreader.", "Speech rate from minus 5 to 10. In game also with F7 and Shift plus F7. Not with a screen reader.");
            A("m_speechvol", "Lautstärke der Sprache", "Speech volume");
            A("m_speechvol_help", "Lautstärke der Mod-Stimme.", "Volume of the mod voice.");

            A("m_menus", "Menüs vorlesen", "Read menus");
            A("m_menus_help", "Liest den gewählten Menüeintrag mit Wert und Position, zum Beispiel: Musik: 8. 3 von 6. Auch Akt- und Missionsauswahl.", "Reads the selected menu entry with value and position, for example: Music: 8. 3 of 6. Also the act and mission selection.");
            A("m_screentexts", "Bildschirmtexte vorlesen", "Read screen texts");
            A("m_screentexts_help", "Liest Titel, Beschreibungen, Hinweise, Fragen, Missionstitel und Ergebnisse, sobald sie erscheinen.", "Reads titles, descriptions, hints, questions, mission titles and results as soon as they appear.");
            A("m_dialogs", "Dialoge vorlesen", "Read dialogs");
            A("m_dialogs_help", "Liest die Comic-Dialoge zwischen den Missionen mit dem Namen der Figur. Weiter mit A.", "Reads the comic dialogs between missions with the speaker's name. Continue with A.");
            A("m_subtitles", "Untertitel vorlesen", "Read subtitles");
            A("m_subtitles_help", "Liest Untertitel von Videos. Das Spiel zeigt sie nur, wenn Text- und Sprachausgabe des Spiels verschiedene Sprachen haben.", "Reads video subtitles. The game only shows them when text and voice language of the game differ.");

            A("m_radar", "Gegner-Echolot", "Enemy echo sounder");
            A("m_radar_help", "Der nächste Gegner piept wie ein Echolot aus seiner Richtung: langsam, wenn er weit weg ist, immer schneller, je näher er kommt. Tiefer Ton: nicht auf deiner Linie. Hoher Ton: auf deiner Linie. Sehr hoher, kurzer Ton: in Schlagweite, jetzt zuschlagen. Dreieck-Klang: schwerer Gegner.", "The nearest enemy beeps like an echo sounder from its side: slow when far away, faster and faster as it comes closer. Low tone: not on your line. High tone: on your line. Very high, short tone: within reach, hit now. Triangle sound: heavy enemy.");
            A("m_knockvol", "Lautstärke des Echolots", "Echo sounder volume");
            A("m_knockvol_help", "0 bis 200 Prozent, damit das Echolot im Kampflärm hörbar bleibt. Jede Änderung spielt es vor.", "0 to 200 percent so the echo sounder stays audible in combat. Each change plays a preview.");
            A("m_linetone", "Hoher Ton auf deiner Linie", "High tone on your line");
            A("m_linetone_help", "An: Das Echolot wechselt vom tiefen zum hohen Ton, sobald der nächste Gegner auf deiner Linie steht, also weder weiter oben noch weiter unten im Bild. Dann treffen deine Schläge. Aus: immer der tiefe Ton.", "On: the echo sounder switches from the low to the high tone as soon as the nearest enemy stands on your line, neither further up nor further down on screen. Then your punches hit. Off: always the low tone.");
            A("m_vol_line", "Lautstärke des hohen Tons", "Volume of the high tone");
            A("m_radarheight", "Echolot: oben oder unten", "Echo sounder: up or down");
            A("m_radarheight_help", "Aus: Abseits deiner Linie immer derselbe tiefe Ton. An: Der tiefe Ton ist etwas höher, wenn der Gegner weiter oben im Bild steht, also mit dem Stick nach oben, und etwas tiefer, wenn er weiter unten steht.", "Off: away from your line always the same low tone. On: the low tone is a bit higher when the enemy is further up on screen, that is stick up, and a bit lower when further down.");
            A("m_radarrange", "Reichweite des Echolots", "Echo sounder range");
            A("m_radarrange_help", "Bis zu dieser Entfernung piept der nächste Gegner. Ein Meter sind etwa 100 Bildpunkte, der Bildschirm ist etwa 19 Meter breit.", "The nearest enemy beeps up to this distance. One meter is about 100 pixels, the screen is about 19 meters wide.");
            A("m_enemyannounce", "Gegner und Kampfbereiche ansagen", "Announce enemies and fight areas");
            A("m_enemyannounce_help", "Sagt neue Gegner mit Richtung an, Beginn und Ende von Kampfbereichen mit Ton, neue Gegnerwellen und Bosse.", "Announces new enemies with direction, start and end of fight areas with a sound, new enemy waves and bosses.");
            A("m_defeattone", "Ton bei besiegtem Gegner", "Sound when an enemy is defeated");
            A("m_defeattone_help", "Fallender Dreiklang aus der Richtung des besiegten Gegners.", "Falling triad from the side of the defeated enemy.");
            A("m_vol_fight", "Lautstärke der Kampftöne", "Volume of fight sounds");
            A("m_boss", "Boss-Energie ansagen", "Announce boss health");
            A("m_boss_help", "Sagt an, wenn ein Boss erscheint, und seine Energie in Schritten von 25 Prozent.", "Announces when a boss appears and its health in steps of 25 percent.");
            A("m_vol_boss", "Lautstärke des Boss-Tons", "Volume of the boss sound");
            A("m_health", "Gesundheitstöne", "Health sounds");
            A("m_health_help", "Quietschender tiefer Ton bei Schaden, steigender Ton bei Heilung, tiefer Puls bei weniger als 30 Prozent Gesundheit.", "Squeaky low sound on damage, rising sound on healing, low pulse below 30 percent health.");
            A("m_vol_health", "Lautstärke der Gesundheitstöne", "Volume of health sounds");
            A("m_daze", "Benommen ansagen", "Announce dizziness");
            A("m_daze_help", "Nach vielen Treffern ist dein Held benommen. Der Mod sagt es an, mit Ton. Schnell Tasten drücken befreit dich.", "After many hits your hero is dizzy. The mod announces it with a sound. Pressing buttons quickly frees you.");
            A("dmg_none", "unverwundbar", "invulnerable");

            A("m_gohint", "Weiter-Pfeil ansagen", "Announce the GO arrow");
            A("m_gohint_help", "Das Spiel zeigt einen blinkenden Pfeil, wenn es weitergeht. Der Mod sagt die Richtung an, mit drei steigenden Tönen von dieser Seite.", "The game shows a blinking arrow when it is time to move on. The mod announces the direction, with three rising tones from that side.");
            A("m_vol_go", "Lautstärke des Weiter-Tons", "Volume of the GO sound");
            A("m_pickupspeak", "Eingesammeltes ansagen", "Announce pick-ups");
            A("m_pickupspeak_help", "Ton bei jedem eingesammelten Gegenstand. Gesundheit, Energie und Kraft werden auch angesagt, Münzen und Helme nur mit Ton.", "Sound for every item picked up. Health, energy and power are also announced, coins and helmets only with the sound.");
            A("m_vol_pickup", "Lautstärke des Einsammel-Tons", "Volume of the pick-up sound");
            A("m_lootnav", "Gegenstände zum Aufheben ansagen", "Announce items to pick up");
            A("m_lootnav_help", "Liegt ein Gegenstand in der Nähe, den man mit A aufheben muss, spielt der Mod einen hellen Ton von seiner Seite und sagt die Richtung an.", "When an item that must be picked up with A lies nearby, the mod plays a bright sound from its side and announces the direction.");
            A("m_vol_item", "Lautstärke des Gegenstand-Tons", "Volume of the item sound");
            A("m_heroswap", "Heldenwechsel ansagen", "Announce hero switch");
            A("m_heroswap_help", "Im Einzelspieler wechselst du mit LB zwischen Asterix und Obelix. Der Mod sagt an, wen du jetzt spielst.", "In single player you switch between Asterix and Obelix with LB. The mod announces who you play now.");
            A("m_vol_help", "Lautstärke dieses Tons von 0 bis 200 Prozent, zusätzlich zur Lautstärke aller Töne. Jede Änderung spielt den Ton vor.", "Volume of this sound from 0 to 200 percent, on top of the volume of all sounds. Each change plays the sound.");

            A("m_tonevol", "Lautstärke aller Töne", "Volume of all sounds");
            A("m_tonevol_help", "Grundlautstärke aller Töne außer dem Echolot. Die einzelnen Lautstärken in den anderen Untermenüs gelten zusätzlich.", "Base volume of all sounds except the echo sounder. The single volumes in the other submenus apply on top.");
            A("m_duckspeech", "Spiel leiser bei Sprache", "Duck game during speech");
            A("m_duckspeech_help", "Das Spiel wird leiser, solange die Mod-Stimme spricht.", "The game gets quieter while the mod voice speaks.");
            A("m_ducktones", "Spiel leiser bei Tönen", "Duck game during tones");
            A("m_ducktones_help", "Das Spiel wird auch bei Orientierungstönen leiser.", "The game also gets quieter during orientation tones.");
            A("m_ducklevel", "Lautstärke des Spiels beim Leiserwerden", "Game volume while ducked");
            A("m_ducklevel_help", "So laut bleibt das Spiel, während der Mod spricht.", "How loud the game stays while the mod speaks.");
            A("m_menusamples", "Töne im Mod-Menü vorspielen", "Play sounds in the mod menu");
            A("m_menusamples_help", "Steht die Auswahl im Mod-Menü auf einer Funktion mit eigenem Ton, spielt der Mod diesen Ton nach der Ansage vor, damit du ihn lernst.", "When the mod menu selection is on a feature with its own sound, the mod plays that sound after the announcement so you can learn it.");
            A("m_tonetest", "Alle Töne anhören", "Listen to all sounds");
            A("m_tonetest_help", "Spielt alle Töne des Mods nacheinander mit Erklärung, wie Umschalt+F6 im Spiel.", "Plays all sounds of the mod in a row with explanations, like Shift+F6 in the game.");

            A("m_padkeys", "Mod-Funktionen am Controller", "Mod functions on the controller");
            A("m_padkeys_help", "Schaltet alle Mod-Funktionen am Controller: linker Stick drücken, rechter Stick drücken und bewegen, Ansicht-Taste für das Mod-Menü. Das Spiel benutzt diese Tasten nicht.", "Switches all mod functions on the controller: pressing the left stick, pressing and moving the right stick, View button for the mod menu. The game does not use these buttons.");
            
            A("m_linedepth", "Toleranz für deine Linie", "Tolerance for your line");
            A("m_linedepth_help", "Bis zu diesem Tiefenabstand gilt ein Gegner als auf deiner Linie und das Echolot wird hoch. Standard 100. Das Spiel lässt Schläge bis 130 zu; im ersten Test lagen 86 Prozent aller Treffer innerhalb von 100.", "Up to this depth difference an enemy counts as on your line and the echo sounder goes high. Default 100. The game accepts punches up to 130; in the first test 86 percent of all hits were within 100.");
            A("m_verbose", "Ausführliches Protokoll", "Verbose log");
            A("m_verbose_help", "Schreibt mehr Daten in das Protokoll. Nur zur Fehlersuche einschalten.", "Writes more data to the log. Only for troubleshooting.");
            A("m_everystart", "Mod-Menü bei jedem Start zeigen", "Show mod menu on every start");
            A("m_everystart_help", "Öffnet dieses Menü bei jedem Spielstart vor dem Spiel.", "Opens this menu before the game on every start.");
            A("m_donation", "Donation", "Donation");
            A("m_donation_help", "Öffnet die Spendenseite im Browser.", "Opens the donation page in the browser.");
            A("m_grybyx", "Accessibility Mods by Grybyx", "Accessibility Mods by Grybyx");
            A("m_grybyx_help", "Öffnet die Seite mit weiteren Zugänglichkeits-Mods.", "Opens the page with more accessibility mods.");
            A("m_save", "Speichern und schließen", "Save and close");
            A("m_save_help", "Speichert alle Einstellungen und setzt das Spiel fort. Auch mit F11, Start oder der Ansicht-Taste.", "Saves all settings and resumes the game. Also with F11, Start or the View button.");
            A("m_discard", "Verwerfen und schließen", "Discard and close");
            A("m_discard_help", "Stellt alle Werte wie beim Öffnen wieder her. Auch mit Rücktaste oder B.", "Restores all values as they were when opening. Also with Backspace or B.");

            // ---------------- game menus ----------------
            A("locked", "gesperrt", "locked");
            A("no_focus", "Kein Menüeintrag gewählt.", "No menu entry selected.");
            A("selected", "Gewählt: {0}", "Selected: {0}");
            A("screen_empty", "Kein Text auf dem Bildschirm.", "No text on screen.");
            A("mission_n", "Mission {0}", "Mission {0}");
            A("mission_open", "noch nicht geschafft", "not completed yet");
            A("mission_done", "geschafft auf {0}", "completed on {0}");
            A("top_score", "Bestwert {0} Punkte", "best score {0} points");
            A("top_time", "Bestzeit {0},{1:00} Sekunden", "best time {0}.{1:00} seconds");
            A("difficulty", "Schwierigkeit: {0}", "Difficulty: {0}");
            A("act_hint", "LB und RB wechseln den Akt, Steuerkreuz wählt die Mission, Y ändert die Schwierigkeit, A startet.", "LB and RB switch the act, the d-pad selects the mission, Y changes the difficulty, A starts.");
            A("dialog_hint", "Weiter mit A.", "Continue with A.");

            // ---------------- fight ----------------
            A("enemy", "Gegner", "Enemy");
            A("boss", "Boss", "Boss");
            A("enemy_new", "{0} {1}", "{0} {1}");
            A("enemies_n", "{0} Gegner, nächster: {1} {2}", "{0} enemies, nearest: {1} {2}");
            A("enemies_count", "{0} Gegner im Bild", "{0} enemies on screen");
            A("boss_appears", "Boss: {0}{1}", "Boss: {0}{1}");
            A("boss_defeated", "{0} besiegt!", "{0} defeated!");
            A("boss_hp", "{0}: noch {1} Prozent", "{0}: {1} percent left");
            A("energy", "Energie {0} Prozent", "energy {0} percent");
            A("zone_start", "Kampf!", "Fight!");
            A("zone_waves", "{0} Wellen.", "{0} waves.");
            A("zone_explain", "Der Bildschirm ist gesperrt, bis alle Gegner besiegt sind.", "The screen is locked until all enemies are defeated.");
            A("zone_end", "Kampfbereich geschafft.", "Fight area cleared.");
            A("wave_new", "Neue Welle, danach noch {0}.", "New wave, {0} more after this.");
            A("wave_last", "Letzte Welle.", "Last wave.");
            A("hero_ko", "{0} ist K.O.!", "{0} is knocked out!");
            A("dazed_long", "Benommen! Drücke schnell beliebige Tasten, um dich zu befreien.", "Dizzy! Press any buttons quickly to free yourself.");
            A("dazed", "Benommen!", "Dizzy!");
            A("no_energy", "Zu wenig Energie.", "Not enough energy.");

            // ---------------- orientation and items ----------------
            A("go_right", "Weiter nach rechts.", "Move on to the right.");
            A("go_left", "Weiter nach links.", "Move on to the left.");
            A("go_up", "Weiter nach oben.", "Move on upwards.");
            A("go_down", "Weiter nach unten.", "Move on downwards.");
            A("where_fight", "Kampfbereich: Besiege erst alle Gegner.", "Fight area: defeat all enemies first.");
            A("pick_food", "Gesundheit!", "Health!");
            A("pick_food_full", "Essen, Gesundheit war schon voll.", "Food, health was already full.");
            A("pick_energy", "Energie!", "Energy!");
            A("pick_power", "Kraft!", "Power!");
            A("loot_near", "Gegenstand {0}, mit A aufheben.", "Item {0}, pick up with A.");
            A("time_left", "Noch {0} Sekunden.", "{0} seconds left.");

            A("zone_end_nav", "Kampfbereich geschafft. Die Führung geht weiter.", "Fight area cleared. Guidance continues.");
            A("loading_done", "Geladen. Weiter mit {0}.", "Loaded. Continue with {0}.");
            A("hero_choice", "Held: {0}", "Hero: {0}");
            A("hero_p2", "Spieler 2: {0}", "player 2: {0}");
            A("hero_hint", "Links und rechts wechselt den Helden.", "Left and right switch the hero.");

            // ---------------- guidance ----------------
            A("nav_on", "Führung an.", "Guidance on.");
            A("nav_off", "Führung aus.", "Guidance off.");
            A("nav_in_fight", "Kampfbereich: Besiege erst alle Gegner.", "Fight area: defeat all enemies first.");
            A("nav_no_target", "Kein weiterer Kampfbereich bekannt. Folge dem Weiter-Pfeil.", "No further fight area known. Follow the GO arrow.");
            A("nav_target", "Nächster Kampfbereich: {0}.", "Next fight area: {0}.");
            A("nav_waylen", "Weg {0}.", "Way {0}.");
            A("nav_first", "Zuerst {0}.", "First {0}.");
            A("nav_partial_short", "Ich finde nur einen Teil des Weges.", "I only find part of the way.");
            A("nav_partial", "Weiter komme ich nicht. Bitte mit F12 markieren und melden.", "I cannot get further. Please mark with F12 and report it.");
            A("blocked_long", "Hier geht es nach {0} nicht weiter, ein Rand. Der linke Stick, gedrückt, oder F8 läuft den richtigen Weg.", "You cannot go further {0} here, an edge. Pressing the left stick or F8 walks the right way.");
            A("blocked", "Blockiert, {0}.", "Blocked, {0}.");
            A("nav_noway", "Ich finde keinen Weg dorthin.", "I find no way there.");
            A("nav_has_ladder", "Mit {0} Leitern.", "With {0} ladders.");
            A("nav_has_jump", "Mit {0} Sprüngen.", "With {0} jumps.");
            A("nav_jump", "Hindernis: Sprung nach {0}.", "Obstacle: jump {0}.");
            A("nav_drop", "Hinunter, {0}.", "Down, {0}.");
            A("nav_ladder_up", "Zur Leiter nach oben, {0}.", "To the ladder up, {0}.");
            A("nav_ladder_down", "Zur Leiter nach unten, {0}.", "To the ladder down, {0}.");
            A("nav_now_jump", "Jetzt springen und dabei nach {0} drücken.", "Jump now while pushing {0}.");
            A("nav_now_ladder_up", "Leiter: Stick nach oben halten.", "Ladder: hold the stick up.");
            A("nav_now_ladder_down", "Leiter: Stick nach unten halten.", "Ladder: hold the stick down.");
            A("nav_on_ladder_up", "Du kletterst. Stick oben halten.", "You are climbing. Keep the stick up.");
            A("nav_on_ladder_down", "Du kletterst. Stick unten halten.", "You are climbing. Keep the stick down.");
            A("nav_has_smash", "{0} Hindernisse zum Zerschlagen.", "{0} obstacles to smash.");
            A("nav_smash", "{1} {0}: zerschlagen, dann weiter.", "{1} {0}: smash it, then go on.");
            A("nav_now_smash", "{1} direkt {0}. Schlag zu.", "{1} right {0}. Smash it.");
            A("nav_step", "{0}.", "{0}.");
            A("nav_step_last", "Gleich da, {0}.", "Almost there, {0}.");
            A("m_navauto", "Führung mit Ton bei jedem Levelstart", "Guidance with a tone at every level start");
            A("m_navauto_help", "Die Führung leitet dich mit einem Ton zum nächsten Kampfbereich, du läufst selbst. Der Ton kommt von der Seite des nächsten Wegpunkts, höher heißt weiter oben im Bild, schneller heißt nah. In Kämpfen und bei Gegnern in der Nähe schweigt sie. Ein- und ausschalten mit dem rechten Stick (R3) oder Strg F8. Dieser Schalter schaltet sie bei jedem Levelstart ein.", "Guidance leads you with a tone to the next fight area, you walk yourself. The tone comes from the side of the next waypoint, higher means further up on screen, faster means close. It is silent in fights and with enemies nearby. Switch on and off with the right stick (R3) or Control F8. This switch turns it on at every level start.");
            A("m_navspeech", "Führung: Wegpunkte ansagen", "Guidance: announce waypoints");
            A("m_navspeech_help", "Sagt zu jedem neuen Wegpunkt Richtung und Entfernung an, zum Beispiel: rechts 6 Meter, 2 Meter nach oben.", "Announces direction and distance of every new waypoint, for example: right 6 meters, 2 meters up.");
            A("m_vol_nav", "Lautstärke des Führungstons", "Volume of the guidance tone");

            // ---------------- status ----------------
            A("st_hero", "{0}, Gesundheit {1} Prozent", "{0}, health {1} percent");
            A("st_energy", "Energie {0} Prozent", "energy {0} percent");
            A("st_score", "{0} Punkte", "{0} points");
            A("st_time", "Noch {0} Sekunden", "{0} seconds left");
            A("st_noenemies", "Keine Gegner im Bild", "No enemies on screen");
            A("st_enemies", "{0} Gegner im Bild, nächster: {1} {2}", "{0} enemies on screen, nearest: {1} {2}");
            A("st_zone", "Kampfbereich, danach noch {0} Wellen", "Fight area, {0} more waves after this one");

            A("help_keys", "Tasten des Mods. F1 diese Hilfe. F2 Bildschirm vorlesen. F3 gewählten Menüeintrag wiederholen. F5 Status, Umschalt F5 Gegnerliste. F6 Ziel und Weg. Umschalt F6 Tontest. F7 und Umschalt F7 Sprechtempo. F8 automatisch hinlaufen, Strg F8 Führung mit Ton. F9 letzte Ansage wiederholen. F10 oder Strg Sprache stoppen. F11 Mod-Menü. F12 Markierung im Protokoll. Am Controller: Ansicht-Taste Mod-Menü, die übrigen Tasten stehen im Mod-Menü unter Controller.", "Mod keys. F1 this help. F2 read the screen. F3 repeat the selected menu entry. F5 status, Shift F5 list of enemies. F6 goal and way. Shift F6 sound test. F7 and Shift F7 speech rate. F8 walk there automatically, Control F8 guidance with a tone. F9 repeat the last announcement. F10 or Control stop speech. F11 mod menu. F12 marker in the log. On the controller: View button mod menu, the other buttons are listed in the mod menu under Controller.");
            A("tonetest", "Tontest. Echolot: Gegner nicht auf deiner Linie, langsam, dann immer schneller, dann auf deiner Linie hoch. In Schlagweite: sehr hoch und kurz. Mit Höhe: Gegner weiter oben, weiter unten. Schwerer Gegner. Boss erscheint. Boss-Ortung: abseits, auf deiner Linie, in Schlagweite. Schaden, Heilung, wenig Gesundheit. K.O. Benommen. Gegner besiegt, Kampfbereich beginnt, Kampfbereich geschafft. Eingesammelt. Gegenstand zum Aufheben. Weiter-Pfeil. Führung: Wegpunkt rechts, dann rechts und weiter oben, dann ganz nah. Hindernis zum Zerschlagen.", "Sound test. Echo sounder: enemy not on your line, slow, then faster and faster, then on your line high. Within reach: very high and short. With height: enemy further up, further down. Heavy enemy. Boss appears. Boss locator: off your line, on your line, within reach. Damage, healing, low health. Knocked out. Dizzy. Enemy defeated, fight area begins, fight area cleared. Picked up. Item to pick up. GO arrow. Guidance: waypoint to the right, then to the right and further up, then very close. Obstacle to smash.");

            // ---------------- 0.2.0 ----------------
            A("menu_moved", "Geänderte Tasten: Linken Stick drücken läuft automatisch hin. Sprache stoppen liegt jetzt auf dem rechten Stick nach unten, der Status auf dem rechten Stick nach rechts. Im Untermenü Controller kannst du das ändern.", "Changed buttons: pressing the left stick walks there automatically. Stopping speech is now right stick down, status is right stick right. You can change this in the submenu Controller.");
            A("m_sub_help", "Erleichterungen", "Assists");
            A("m_h_invul", "Unverwundbar", "Invulnerable");
            A("m_h_invul_help", "Treffer kosten keine Gesundheit. Du hörst sie trotzdem, etwas leiser.", "Hits cost no health. You still hear them, a bit softer.");
            A("m_h_half", "Halber Schaden", "Half damage");
            A("m_h_half_help", "Jeder Treffer kostet nur die Hälfte. Bei Unverwundbar ohne Wirkung.", "Every hit costs only half. No effect with Invulnerable.");
            A("m_h_strong", "Doppelte Schlagkraft", "Double strength");
            A("m_h_strong_help", "Deine Schläge richten bei Gegnern und Bossen doppelten Schaden an.", "Your punches do double damage to enemies and bosses.");
            A("m_h_energy", "Unendliche Energie", "Unlimited energy");
            A("m_h_energy_help", "Spezialangriffe, Sturmangriff und Blocken verbrauchen keine Energie.", "Special attacks, charging and blocking use no energy.");
            A("m_h_daze", "Nie benommen", "Never dizzy");
            A("m_h_daze_help", "Dein Held wird nach vielen Treffern nicht mehr benommen.", "Your hero no longer gets dizzy after many hits.");
            A("m_h_time", "Zeitlimit anhalten", "Stop the time limit");
            A("m_h_time_help", "In Missionen mit Zeitlimit bleibt die Uhr eine Sekunde vor dem Ende stehen. Betrifft die beiden Zerstörungsmissionen und die Verfolgung von Claudius Musculus.", "In missions with a time limit the clock stops one second before the end. This affects the two destruction missions and the pursuit of Gluteus Maximus.");
            A("m_h_race", "Rennen: Taste halten genügt", "Races: holding a button is enough");
            A("m_h_race_help", "In den Wettrennen musst du sonst sehr schnell auf eine Taste hämmern. An: Es genügt, die Taste gedrückt zu halten.", "In the races you normally have to press a button very quickly. On: holding the button is enough.");
            A("m_hittone", "Ton in Schlagweite", "Tone within reach");
            A("m_hittone_help", "Dritte Stufe des Echolots: ein kurzer, sehr hoher Ton, wenn der nächste Gegner auf deiner Linie, vor dir und in Schlagweite ist. Jetzt zuschlagen. Die Schlagweite lernt der Mod aus deinen Treffern.", "Third stage of the echo sounder: a short, very high tone when the nearest enemy is on your line, in front of you and within reach. Hit now. The mod learns the reach from your hits.");
            A("m_bossbeacon", "Eigener Ton für den Boss", "Separate tone for the boss");
            A("m_bossbeacon_help", "Der Boss hat einen rauen Doppelton: tief abseits deiner Linie, höher auf deiner Linie, hell und hart in Schlagweite. Das Echolot folgt dann den übrigen Gegnern. Aus: Das Echolot folgt auch dem Boss.", "The boss has a rough double tone: low away from your line, higher on your line, bright and hard within reach. The echo sounder then follows the other enemies. Off: the echo sounder follows the boss too.");
            A("m_walksmash", "Automatisch laufen: Hindernisse zerschlagen", "Automatic walking: smash obstacles");
            A("m_walksmash_help", "An: Der Held zerschlägt beim automatischen Laufen Fässer, Barrikaden und Felsen selbst, die den Weg versperren. Aus: Er bleibt davor stehen und du schlägst zu.", "On: while walking automatically the hero smashes barrels, barricades and rocks that block the way by himself. Off: he stops in front of them and you hit.");
            A("m_walktone", "Automatisch laufen: leiser Ton", "Automatic walking: quiet tone");
            A("m_walktone_help", "Ein leiser Ton etwa jede Sekunde zeigt, dass der Held läuft und wohin.", "A quiet tone about every second shows that the hero is walking and where to.");
            A("m_missioninfo", "Sondermissionen ansagen", "Announce special missions");
            A("m_missioninfo_help", "Erklärt Wettrennen, Wildschweinjagd und Zerstörungsmissionen, sagt im Rennen Vorsprung oder Rückstand mit Tönen an, warnt bei der Jagd vor Hindernissen und zählt, was noch zu zerstören ist.", "Explains races, boar hunts and destruction missions, tells your lead or gap in races with tones, warns of obstacles in hunts and counts what is left to destroy.");
            A("m_p_l3", "Linken Stick drücken", "Press the left stick");
            A("m_p_l3hold", "Linken Stick lange drücken", "Hold the left stick down");
            A("m_p_r3", "Rechten Stick drücken", "Press the right stick");
            A("m_p_r3hold", "Rechten Stick lange drücken", "Hold the right stick down");
            A("m_p_up", "Rechter Stick nach oben", "Right stick up");
            A("m_p_down", "Rechter Stick nach unten", "Right stick down");
            A("m_p_left", "Rechter Stick nach links", "Right stick left");
            A("m_p_right", "Rechter Stick nach rechts", "Right stick right");
            A("m_p_help", "Wähle mit links und rechts, was diese Taste tut.", "Choose with left and right what this button does.");
            A("act_walk", "automatisch hinlaufen", "walk there automatically");
            A("act_guide", "Führung mit Ton", "guidance with a tone");
            A("act_stop", "Sprache stoppen", "stop speech");
            A("act_status", "Status", "status");
            A("act_enemies", "Gegnerliste", "list of enemies");
            A("act_where", "Ziel und Weg", "goal and way");
            A("act_repeat", "letzte Ansage wiederholen", "repeat the last announcement");
            A("act_controls", "Steuerung ansagen", "tell the controls");
            A("act_screen", "Bildschirm vorlesen", "read the screen");
            A("m_controls", "Steuerung ansagen", "Tell the controls");
            A("m_controls_help", "Liest die Tasten des Spiels, wie sie gerade eingestellt sind, und die wichtigsten Tasten des Mods vor.", "Reads the buttons of the game as they are set now and the most important keys of the mod.");
            A("m_controls_when", "Steuerung zu Beginn ansagen", "Tell the controls at the start");
            A("m_controls_when_help", "Beim ersten Level hält das Spiel an und der Mod erklärt die Steuerung. Eine beliebige Taste setzt das Spiel fort.", "At the first level the game pauses and the mod explains the controls. Any key continues the game.");
            A("ctl_first", "nur beim ersten Mal", "only the first time");
            A("ctl_always", "bei jedem Spielstart", "at every game start");
            A("zone_end_hint", "Kampfbereich geschafft. Linken Stick drücken läuft zum nächsten.", "Fight area cleared. Press the left stick to walk to the next one.");
            A("walk_on", "Ich laufe hin.", "Walking there.");
            A("walk_off", "Automatik aus.", "Automatic walking off.");
            A("walk_own", "Du steuerst.", "You steer.");
            A("walk_enemy_no", "Gegner in der Nähe, besiege sie zuerst. Drücke noch einmal, um trotzdem zu laufen.", "Enemies nearby, defeat them first. Press again to walk anyway.");
            A("walk_enemy", "Gegner! Ich warte.", "Enemy! Waiting.");
            A("walk_again", "Weiter geht's.", "Moving on.");
            A("walk_unavailable", "Automatisches Laufen ist hier nicht möglich.", "Automatic walking is not possible here.");
            A("walk_ladder_up", "Leiter hoch.", "Up the ladder.");
            A("walk_ladder_down", "Leiter runter.", "Down the ladder.");
            A("walk_jump", "Sprung.", "Jump.");
            A("walk_smash", "{0} im Weg, ich schlage zu.", "{0} in the way, smashing it.");
            A("walk_smash_fail", "Das Hindernis geht nicht kaputt. Du steuerst.", "The obstacle does not break. You steer.");
            A("walk_stuck", "Ich komme hier nicht weiter. Du steuerst.", "I am stuck here. You steer.");
            A("walk_nothing", "Am Ziel, aber es beginnt kein Kampf. Folge dem Weiter-Pfeil.", "At the goal, but no fight begins. Follow the GO arrow.");
            A("nav_target_obj", "{0}: {1}.", "{0}: {1}.");
            A("nav_has_ladder1", "Mit einer Leiter.", "With one ladder.");
            A("nav_has_jump1", "Mit einem Sprung.", "With one jump.");
            A("nav_has_smash1", "Ein Hindernis zum Zerschlagen.", "One obstacle to smash.");
            A("blocked_obj_long", "{0} {1} im Weg. Schlag es kaputt.", "{0} {1} in the way. Smash it.");
            A("blocked_obj", "{0} {1}.", "{0} {1}.");
            A("obj_barrel", "Fass", "Barrel");
            A("obj_barricade", "Barrikade", "Barricade");
            A("obj_rock", "Felsen", "Rock");
            A("obj_catapult", "Katapult", "Catapult");
            A("obj_stonedoor", "Steintür", "Stone door");
            A("obj_celldoor", "Zellentür", "Cell door");
            A("obj_gate", "Lagertor", "Camp gate");
            A("obj_mast", "Mast", "Mast");
            A("obj_any", "Hindernis", "Obstacle");
            A("race_explain", "Wettrennen. Nach Drei, zwei, eins, los: Drücke so schnell du kannst immer wieder dieselbe Taste, zum Beispiel A. Der Held läuft von selbst nach rechts. Hoher Ton: du führst. Tiefer Ton: du liegst zurück. Schneller Ton: knapp.", "Race. After three, two, one, go: press the same button again and again as fast as you can, for example A. The hero runs to the right by himself. High tone: you lead. Low tone: you are behind. Fast tone: close.");
            A("race_pursuit", "Verfolgung. Hole Claudius Musculus ein, bevor die Zeit um ist. Nach Drei, zwei, eins, los: Drücke so schnell du kannst immer wieder dieselbe Taste, zum Beispiel A. Tiefer Ton: du liegst zurück, je schneller, desto näher bist du.", "Pursuit. Catch up with Gluteus Maximus before time runs out. After three, two, one, go: press the same button again and again as fast as you can, for example A. Low tone: you are behind, the faster, the closer you are.");
            A("race_go", "Los!", "Go!");
            A("race_ahead", "{0} vor {1}.", "{0} ahead of {1}.");
            A("race_behind", "{0} hinter {1}.", "{0} behind {1}.");
            A("race_left", "Noch {0} bis zum Ziel.", "{0} to the finish.");
            A("race_now_ahead", "Du führst!", "You lead!");
            A("race_now_behind", "{0} überholt!", "{0} overtakes!");
            A("hunt_explain", "Wildschweinjagd. Der Held läuft von selbst nach rechts. Schlage mit der Schlagtaste die Tiere vor dir, der sehr hohe Ton sagt, wann. Stick hoch und runter wechselt die Linie, rechts läuft schneller, mit der Sprungtaste springst du über Hindernisse.", "Boar hunt. The hero runs to the right by himself. Hit the animals in front of you with the slap button, the very high tone tells when. Stick up and down changes the line, right runs faster, the jump button jumps over obstacles.");
            A("hunt_obstacle_long", "{0} voraus. Ausweichen, springen oder zerschlagen.", "{0} ahead. Dodge, jump or smash it.");
            A("hunt_obstacle", "{0}!", "{0}!");
            A("destroy_explain", "Zerstörungsmission: {0} Ziele in {1} Sekunden. Der linke Stick, gedrückt, läuft von Ziel zu Ziel, du schlägst zu.", "Destruction mission: {0} targets in {1} seconds. Pressing the left stick walks from target to target, you hit.");
            A("destroy_left", "Noch {0}.", "{0} left.");
            A("destroy_done", "Alles zerstört!", "Everything destroyed!");
        }
    }
}
