# AOSTA-Access – Accessibility mod for Asterix & Obelix: Slap Them All!

English first · [Deutsch weiter unten](#deutsch)

**AOSTA-Access** (internal name "AOSTAccess") makes **Asterix & Obelix: Slap Them All!** (part 1) accessible for blind and visually impaired players. Menus, dialogs and results are spoken, an echo sounder tells you where the enemies are and when to hit, and on request your hero walks to the next fight by himself.

Version 0.2.0 · **Pre-release** · Windows · English and German, following the language of the game

**[Download](https://github.com/grybyx/AOSTA-Access/releases)** · [Installation](#installation) · [The game on Steam](https://store.steampowered.com/app/1492310/)

> **Please note:** this is a preview. Earlier versions were tested in the game for menus, dialogs, enemies and fights. The new parts of 0.2.0 – automatic walking, boss locator, special missions, assists, scene description – have been compiled and the way finding has been checked in a simulation, but they have not been played through in the game yet.

## About the game

[**Asterix & Obelix: Slap Them All!** on Steam](https://store.steampowered.com/app/1492310/) – by Mr. Nutz Studio, published by Microids, on Steam since December 2021.

A hand-drawn beat 'em up in the style of the comics. As Asterix and Obelix you fight your way through six acts, from Gaul via Britain, Spain, Corsica and Egypt to Rome, slapping Romans, pirates, Normans and bandits. You move left and right and also into the depth of the picture, use special attacks, grab and throw enemies, and in single player switch between the two heroes at any time. In between there are races, boar hunts and missions in which you have to destroy things against the clock. Two players can play together on one device.

This mod is for part 1 only, not for "Slap Them All! 2".

## Features

- **Spoken menus:** every entry with value and position, save files, act and mission selection, difficulty, hero selection, options.
- **Reading:** comic dialogs with the speaker's name, mission titles, questions, results, tutorials, subtitles. Buttons are spoken by name.
- **Echo sounder:** the nearest enemy beeps from its side, faster as it comes closer. Low = not on your line, high = on your line, very high and short = within reach, hit now.
- **Boss locator:** bosses have a rough double tone of their own; health in steps of 25 percent.
- **Fight areas:** start, waves and end are announced, defeated enemies with a falling triad.
- **Automatic walking:** the hero walks to the next fight area, climbs ladders and smashes obstacles. Your own input gives you back control at once.
- **Guidance with a tone:** the same way, but you walk yourself.
- **Special missions:** races, boar hunts and destruction missions are explained and accompanied by announcements.
- **Health, energy, dizziness, items, hero switch, time limit:** tones and announcements, each can be switched off.
- **Assists**, each a separate switch and off by default: invulnerable, half damage, double strength, unlimited energy, never dizzy, stop the time limit, hold a button in races.
- **Controls announcement** at the first level, read from the current button layout of the game.
- **Scene description on demand** (optional, off): see [below](#scene-description-on-demand).
- **Mod menu** with submenus, help for every entry and a preview of every sound. It opens before the game on the first start.

## Requirements

- Asterix & Obelix: Slap Them All! for Windows (Steam)
- Windows 10 or 11, 64 bit
- A voice in the language of the game: Windows OneCore (recommended) or SAPI, or a running screen reader such as NVDA or JAWS
- Recommended: an Xbox-compatible controller

## Installation

1. Download `AOSTAccess_0.2.0.zip` from the [releases](https://github.com/grybyx/AOSTA-Access/releases).
2. Open the game folder: in your Steam library choose "Manage", then "Browse local files". `AsterixSlapThemAll.exe` is there.
3. Unpack the whole content of the ZIP into this folder and replace existing files.
4. Start the game. The mod says "AOSTAccess 0.2.0 loaded" and opens its menu. "Save and close" starts the game.

**Uninstall:** delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, the folders `BepInEx` and `AOSTAccess` and the files `AOSTAccess_*` from the game folder.

## Keys of the mod

| Key | Action |
|---|---|
| F1 | help and controls |
| F2 | read the screen |
| F3 | repeat the selected menu entry |
| F5 / Shift+F5 | status / list of enemies |
| F6 / Shift+F6 | goal and way / sound test |
| F7 / Shift+F7 | speak faster / slower |
| F8 | walk to the next fight area automatically |
| Ctrl+F8 | guidance with a tone |
| F9 | repeat the last announcement |
| F10 or Ctrl alone | stop speech |
| F11 | mod menu |
| Shift+F11 | describe the scene, if switched on |
| F12 | marker in the log |

| Controller | Action |
|---|---|
| View button | mod menu |
| Left stick pressed / held | walk automatically / list of enemies |
| Right stick pressed / held | guidance with a tone / status |
| Right stick up / down / left / right | goal and way / stop speech / list of enemies / status |
| Both sticks, then LB and RB | describe the scene, if switched on |

The stick functions can be changed in the mod menu. **The game itself** uses by default: Y slap, X special attack, A grab and pick up, B jump, RB block, LB switch hero, Start pause.

## Scene description on demand

An AI on your own PC describes the picture; no picture is sent to the internet. When you switch it on, you choose a model (about 1.3 or 3.3 GB), accept its license, and it is downloaded once from huggingface.co and github.com. All mods by Grybyx share it. The description can be wrong. The model catalog comes from [grybyx/SceneAI](https://github.com/grybyx/SceneAI).

## Limits and online play

- The game has no online multiplayer. It has local co-op and online leaderboards.
- Assists and automatic walking make the game easier and can affect your scores. **Please do not use them for leaderboard entries.**
- In co-op the mod helps player 1 only; co-op has not been tested.
- For game languages other than German the mod's own texts are in English.
- The mod is unofficial. Use it at your own risk; a game update can break it.

## Reporting problems

Press F12 in the game when something goes wrong. After playing, start `AOSTAccess_Daten_sammeln.bat` in the game folder. It puts a ZIP with logs and settings on your desktop. Please have a look at what is inside before you attach it to a public [issue](https://github.com/grybyx/AOSTA-Access/issues): logs can contain folder names of your PC.

## Building

`build.sh` compiles the plugin and the speech servers with Roslyn from PowerShell 7. Set `GAME_MANAGED` (the game's `AsterixSlapThemAll_Data/Managed`), `BEPINEX_CORE` and `PWSH`. `tools/navtest` checks the way finding offline against level files that you extract from your own copy of the game. `scene` is the source of the scene description helper. No game files are included here.

## Support

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [More Accessibility Mods by Grybyx](https://github.com/grybyx/)

## License

GNU General Public License v3.0, see [LICENSE](LICENSE). The scene description helper in `scene` is under AGPL-3.0. Bundled components keep their own licenses, see [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Asterix & Obelix: Slap Them All! is by Mr. Nutz Studio and Microids; Asterix® and Obelix® are trademarks of Les Éditions Albert René. This unofficial fan project is not affiliated with them.

---

<a id="deutsch"></a>

# Deutsch

**AOSTA-Access** (intern „AOSTAccess“) macht **Asterix & Obelix: Slap Them All!** (Teil 1) für blinde und sehbehinderte Menschen zugänglich. Menüs, Dialoge und Ergebnisse werden gesprochen, ein Echolot sagt dir, wo die Gegner sind und wann du zuschlagen sollst, und auf Wunsch läuft dein Held selbst zum nächsten Kampf.

Version 0.2.0 · **Vorabversion** · Windows · Deutsch und Englisch, passend zur Sprache des Spiels

**[Download](https://github.com/grybyx/AOSTA-Access/releases)** · [Installation](#installation-1) · [Das Spiel bei Steam](https://store.steampowered.com/app/1492310/)

> **Bitte beachten:** Das ist eine Vorabversion. Frühere Fassungen wurden im Spiel getestet, was Menüs, Dialoge, Gegner und Kämpfe angeht. Die neuen Teile von 0.2.0 – automatisches Laufen, Boss-Ortung, Sondermissionen, Erleichterungen, Szenenbeschreibung – sind übersetzt, und der Wegfinder wurde in einer Simulation geprüft, im Spiel durchgespielt sind sie aber noch nicht.

## Über das Spiel

[**Asterix & Obelix: Slap Them All!** bei Steam](https://store.steampowered.com/app/1492310/) – von Mr. Nutz Studio, veröffentlicht von Microids, bei Steam seit Dezember 2021.

Ein handgezeichneter Prügler im Stil der Comics. Als Asterix und Obelix kämpfst du dich durch sechs Akte, von Gallien über Britannien, Spanien, Korsika und Ägypten bis nach Rom, und ohrfeigst Römer, Piraten, Normannen und Räuber. Du läufst nach links und rechts und auch in die Tiefe des Bildes, setzt Spezialangriffe ein, packst und wirfst Gegner und wechselst im Einzelspieler jederzeit zwischen den beiden Helden. Dazwischen gibt es Wettrennen, Wildschweinjagden und Missionen, in denen du gegen die Uhr Dinge zerstörst. Zu zweit spielt man an einem Gerät.

Der Mod ist nur für Teil 1, nicht für „Slap Them All! 2“.

## Funktionen

- **Gesprochene Menüs:** jeder Eintrag mit Wert und Position, Speicherdateien, Akt- und Missionsauswahl, Schwierigkeit, Heldenauswahl, Optionen.
- **Vorlesen:** Comic-Dialoge mit dem Namen der Figur, Missionstitel, Fragen, Ergebnisse, Tutorials, Untertitel. Tasten werden beim Namen genannt.
- **Echolot:** Der nächste Gegner piept von seiner Seite, je näher, desto schneller. Tief = nicht auf deiner Linie, hoch = auf deiner Linie, sehr hoch und kurz = in Schlagweite, jetzt zuschlagen.
- **Boss-Ortung:** Bosse haben einen eigenen rauen Doppelton; Energie in Schritten von 25 Prozent.
- **Kampfbereiche:** Beginn, Wellen und Ende werden angesagt, besiegte Gegner mit fallendem Dreiklang.
- **Automatisch laufen:** Der Held läuft zum nächsten Kampfbereich, klettert Leitern und zerschlägt Hindernisse. Sobald du selbst etwas drückst, steuerst du wieder.
- **Führung mit Ton:** derselbe Weg, aber du läufst selbst.
- **Sondermissionen:** Wettrennen, Wildschweinjagd und Zerstörungsmissionen werden erklärt und mit Ansagen begleitet.
- **Gesundheit, Energie, Benommenheit, Gegenstände, Heldenwechsel, Zeitlimit:** Töne und Ansagen, einzeln abschaltbar.
- **Erleichterungen**, jede ein eigener Schalter und zunächst aus: unverwundbar, halber Schaden, doppelte Schlagkraft, unendliche Energie, nie benommen, Zeitlimit anhalten, Taste halten im Rennen.
- **Steuerungsansage** beim ersten Level, gelesen aus der aktuellen Tastenbelegung des Spiels.
- **Szenenbeschreibung auf Abruf** (freiwillig, aus): siehe [unten](#szenenbeschreibung-auf-abruf).
- **Mod-Menü** mit Untermenüs, Hilfe zu jedem Eintrag und Hörprobe zu jedem Ton. Beim ersten Start öffnet es sich vor dem Spiel.

## Voraussetzungen

- Asterix & Obelix: Slap Them All! für Windows (Steam)
- Windows 10 oder 11, 64 Bit
- Eine Stimme in der Sprache des Spiels: Windows OneCore (empfohlen) oder SAPI, oder ein laufender Screenreader wie NVDA oder JAWS
- Empfohlen: ein Xbox-kompatibler Controller

## Installation

1. `AOSTAccess_0.2.0.zip` bei den [Releases](https://github.com/grybyx/AOSTA-Access/releases) herunterladen.
2. Den Spielordner öffnen: in der Steam-Bibliothek „Verwalten“, dann „Lokale Dateien durchsuchen“. Dort liegt `AsterixSlapThemAll.exe`.
3. Den ganzen Inhalt der ZIP in diesen Ordner entpacken und vorhandene Dateien ersetzen.
4. Das Spiel starten. Der Mod sagt „AOSTAccess 0.2.0 geladen“ und öffnet sein Menü. „Speichern und schließen“ startet das Spiel.

**Deinstallation:** `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, die Ordner `BepInEx` und `AOSTAccess` und die Dateien `AOSTAccess_*` aus dem Spielordner löschen.

## Tasten des Mods

| Taste | Funktion |
|---|---|
| F1 | Hilfe und Steuerung |
| F2 | Bildschirm vorlesen |
| F3 | gewählten Menüeintrag wiederholen |
| F5 / Umschalt+F5 | Status / Gegnerliste |
| F6 / Umschalt+F6 | Ziel und Weg / Tontest |
| F7 / Umschalt+F7 | schneller / langsamer sprechen |
| F8 | automatisch zum nächsten Kampfbereich laufen |
| Strg+F8 | Führung mit Ton |
| F9 | letzte Ansage wiederholen |
| F10 oder Strg allein | Sprache stoppen |
| F11 | Mod-Menü |
| Umschalt+F11 | Szene beschreiben, wenn eingeschaltet |
| F12 | Markierung im Protokoll |

| Controller | Funktion |
|---|---|
| Ansicht-Taste | Mod-Menü |
| Linker Stick gedrückt / gehalten | automatisch laufen / Gegnerliste |
| Rechter Stick gedrückt / gehalten | Führung mit Ton / Status |
| Rechter Stick hoch / runter / links / rechts | Ziel und Weg / Sprache stoppen / Gegnerliste / Status |
| Beide Sticks, dann LB und RB | Szene beschreiben, wenn eingeschaltet |

Die Funktionen der Sticks lassen sich im Mod-Menü ändern. **Das Spiel selbst** benutzt als Standard: Y schlagen, X Spezialangriff, A packen und aufheben, B springen, RB blocken, LB Held wechseln, Start Pause.

## Szenenbeschreibung auf Abruf

Eine KI auf deinem eigenen PC beschreibt das Bild; es geht kein Bild ins Internet. Beim Einschalten wählst du ein Modell (etwa 1,3 oder 3,3 GB), nimmst seine Lizenz an, und es wird einmal von huggingface.co und github.com geladen. Alle Mods by Grybyx benutzen es gemeinsam. Die Beschreibung kann falsch sein. Der Modell-Katalog kommt aus [grybyx/SceneAI](https://github.com/grybyx/SceneAI).

## Einschränkungen und Online-Spiel

- Das Spiel hat keinen Online-Mehrspieler. Es hat Koop an einem Gerät und Online-Bestenlisten.
- Erleichterungen und automatisches Laufen machen das Spiel leichter und können deine Punkte beeinflussen. **Bitte nicht für Einträge in Bestenlisten verwenden.**
- Im Koop hilft der Mod nur Spieler 1; Koop ist nicht getestet.
- Bei anderen Spielsprachen als Deutsch sind die eigenen Texte des Mods englisch.
- Der Mod ist inoffiziell. Nutzung auf eigenes Risiko; ein Spiel-Update kann ihn unbrauchbar machen.

## Fehler melden

Im Spiel F12 drücken, wenn etwas schiefgeht. Nach dem Spielen `AOSTAccess_Daten_sammeln.bat` im Spielordner starten. Sie legt eine ZIP mit Protokollen und Einstellungen auf den Desktop. Bitte vor dem Anhängen an ein öffentliches [Issue](https://github.com/grybyx/AOSTA-Access/issues) kurz hineinsehen: Protokolle können Ordnernamen deines PCs enthalten.

## Unterstützen

- [Donation (Buy me a coffee)](https://buymeacoffee.com/blindretrogamer/)
- [Weitere Accessibility Mods by Grybyx](https://github.com/grybyx/)

## Lizenz

GNU General Public License v3.0, siehe [LICENSE](LICENSE). Das Hilfsprogramm der Szenenbeschreibung in `scene` steht unter AGPL-3.0. Mitgelieferte Teile behalten ihre eigenen Lizenzen, siehe [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md). Asterix & Obelix: Slap Them All! ist von Mr. Nutz Studio und Microids; Asterix® und Obelix® sind Marken von Les Éditions Albert René. Dieses inoffizielle Fan-Projekt steht in keiner Verbindung zu ihnen.
