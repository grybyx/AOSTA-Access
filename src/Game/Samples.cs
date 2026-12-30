namespace AOSTAccess
{
    /// <summary>All sounds of the mod with their parameters, played in the game, in the mod menu on the entries they
    /// belong to and in the tone test. Same tone profiles as RCGAccess.</summary>
    public static class Samples
    {
        public const float LowPitch = 220f, HighPitch = 740f;

        private static float KV { get { return Settings.KnockVolume / 100f; } }

        /// <summary>Echo sounder, one tone per beat: low = enemy not on your line, high = on your line (hit now).
        /// big = heavy enemy (triangle), boss = a little lower.</summary>
        public static void Knock(float pan, bool line, int heightDir, bool big, bool boss, float delay)
        {
            float pitch = line ? HighPitch : LowPitch;
            if (!line && Settings.RadarHeight && heightDir != 0) pitch *= heightDir > 0 ? 1.22f : 0.8f;
            if (boss) pitch *= 0.85f;
            float vol = KV * (line ? 0.8f * Settings.LineVolume / 100f : 1f);
            Speech.RawTone(pitch, line ? 45 : 60, pan, vol, big ? 1 : 0, line ? pitch : pitch * 0.85f, delay);
        }

        /// <summary>Echo sounder: enemy within reach in front of you, hit now.</summary>
        public static void Hit(float pan, bool boss, float delay)
        {
            Speech.RawTone(boss ? 930f : 1100f, 30, pan, KV * 0.75f * Settings.LineVolume / 100f, 0, boss ? 930f : 1100f, delay);
        }

        public static void HitDemo(float d)
        {
            for (int i = 0; i < 3; i++) Knock(0.5f, true, 0, false, false, d + i * 200);
            for (int i = 0; i < 6; i++) Hit(0.3f, false, d + 700 + i * 120);
        }

        /// <summary>Boss: rough double pulse, low = not on your line, higher = on your line, square = within reach.</summary>
        public static void BossPulse(float pan, bool line, bool reach, float d)
        {
            float f = reach ? 660f : line ? 330f : 150f;
            int w = reach ? 2 : 4;
            float v = 0.7f * Settings.BossVolume / 100f;
            Speech.RawTone(f, 45, pan, v, w, f, d);
            Speech.RawTone(f, 45, pan, v, w, f, d + 75);
        }

        public static void BossBeaconDemo(float d)
        {
            for (int i = 0; i < 3; i++) BossPulse(-0.6f, false, false, d + i * 550);
            for (int i = 0; i < 3; i++) BossPulse(-0.5f, true, false, d + 1800 + i * 400);
            for (int i = 0; i < 3; i++) BossPulse(-0.2f, true, true, d + 3150 + i * 300);
        }

        /// <summary>Something that can be smashed is in the way: two dull knocks.</summary>
        public static void Obstacle(float pan, float d)
        {
            Speech.Tone(Snd.Nav, 170, 55, pan, 0.8f, 2, 140, d);
            Speech.Tone(Snd.Nav, 170, 55, pan, 0.8f, 2, 140, d + 120);
        }

        public static void ObstacleDemo(float d) { Obstacle(0.6f, d); Obstacle(0.6f, d + 700); }

        /// <summary>Echo sounder demo: enemy off your line (slow, then faster), then on your line (high).</summary>
        public static void Radar(float d)
        {
            float[] at = { 0, 700, 1250, 1650, 1950, 2170 };
            foreach (float a in at) Knock(-0.6f, false, 0, false, false, d + a);
            for (int i = 0; i < 6; i++) Knock(-0.6f, true, 0, false, false, d + 2700 + i * 160);
        }

        public static void Line(float d)
        {
            Knock(0.5f, false, 0, false, false, d);
            Knock(0.5f, false, 0, false, false, d + 400);
            Knock(0.5f, true, 0, false, false, d + 800);
            Knock(0.5f, true, 0, false, false, d + 1100);
        }

        public static void LineHigh(float d)
        {
            for (int i = 0; i < 4; i++) Knock(0.3f, true, 0, false, false, d + i * 180);
        }

        public static void Height(float d)
        {
            bool old = Settings.RadarHeight;
            Settings.RadarHeight = true;
            Knock(0f, false, 1, false, false, d);
            Knock(0f, false, 1, false, false, d + 350);
            Knock(0f, false, -1, false, false, d + 900);
            Knock(0f, false, -1, false, false, d + 1250);
            Settings.RadarHeight = old;
        }

        public static void Big(float d)
        {
            Knock(0.6f, false, 0, true, false, d);
            Knock(0.6f, false, 0, true, false, d + 400);
            Knock(0.6f, true, 0, true, false, d + 800);
        }

        // ---------------- health ----------------
        public static void Damage(float d) { Speech.Tone(Snd.Health, 180, 140, 0, 0.8f, 2, 120, d); }
        public static void Heal(float d) { Speech.Tone(Snd.Health, 500, 220, 0, 0.7f, 0, 900, d); }

        public static void LowHealth(float d)
        {
            Speech.Tone(Snd.Health, 110, 160, 0, 0.8f, 0, 100, d);
            Speech.Tone(Snd.Health, 110, 160, 0, 0.6f, 0, 100, d + 260);
        }

        public static void KO(float d) { Speech.Tone(Snd.Health, 400, 600, 0, 0.9f, 1, 100, d); }

        /// <summary>Dizzy: wobbling tone.</summary>
        public static void Daze(float d)
        {
            Speech.Tone(Snd.Health, 620, 140, -0.4f, 0.55f, 1, 480, d);
            Speech.Tone(Snd.Health, 480, 140, 0.4f, 0.55f, 1, 620, d + 150);
            Speech.Tone(Snd.Health, 620, 140, -0.4f, 0.55f, 1, 480, d + 300);
        }

        public static void Health(float d)
        {
            Damage(d);
            Heal(d + 600);
            LowHealth(d + 1300);
        }

        // ---------------- fight ----------------
        /// <summary>Falling major triad from the enemy's side: enemy defeated.</summary>
        public static void Defeat(float pan, float d)
        {
            Speech.Tone(Snd.Fight, 784, 90, pan, 0.8f, 1, 784, d);
            Speech.Tone(Snd.Fight, 659, 90, pan, 0.8f, 1, 659, d + 95);
            Speech.Tone(Snd.Fight, 523, 180, pan, 0.8f, 1, 523, d + 190);
        }

        /// <summary>Fight area begins: two hard low tones.</summary>
        public static void ZoneStart(float d)
        {
            Speech.Tone(Snd.Fight, 300, 120, 0, 0.7f, 2, 300, d);
            Speech.Tone(Snd.Fight, 300, 120, 0, 0.7f, 2, 300, d + 160);
        }

        /// <summary>Fight area cleared: rising.</summary>
        public static void ZoneEnd(float d)
        {
            Speech.Tone(Snd.Fight, 523, 120, 0, 0.7f, 0, 523, d);
            Speech.Tone(Snd.Fight, 784, 200, 0, 0.7f, 0, 1046, d + 130);
        }

        public static void Fight(float d)
        {
            Defeat(-0.5f, d);
            ZoneStart(d + 900);
            ZoneEnd(d + 1700);
        }

        public static void Boss(float d)
        {
            Speech.Tone(Snd.Boss, 196, 160, 0, 0.7f, 2, 196, d);
            Speech.Tone(Snd.Boss, 147, 260, 0, 0.7f, 2, 140, d + 180);
        }

        // ---------------- items and way ----------------
        public static void Pickup(float d)
        {
            Speech.Tone(Snd.Pickup, 880, 70, 0, 0.6f, 1, 880, d);
            Speech.Tone(Snd.Pickup, 1175, 70, 0, 0.6f, 1, 1175, d + 75);
            Speech.Tone(Snd.Pickup, 1760, 110, 0, 0.6f, 1, 1760, d + 150);
        }

        /// <summary>Item lying nearby that has to be picked up, from its side.</summary>
        public static void ItemNear(float pan, float d) { Speech.Tone(Snd.Item, 1046, 80, pan, 0.6f, 0, 1568, d); }

        public static void Item(float d) { ItemNear(0.5f, d); }

        /// <summary>The game shows GO: three rising tones from the side to continue to (0 = up or down).</summary>
        public static void Go(float pan, float d)
        {
            Speech.Tone(Snd.Go, 523, 70, pan, 0.6f, 0, 523, d);
            Speech.Tone(Snd.Go, 659, 70, pan, 0.6f, 0, 659, d + 90);
            Speech.Tone(Snd.Go, 784, 140, pan, 0.6f, 0, 880, d + 180);
        }

        public static void GoDemo(float d) { Go(0.8f, d); }

        /// <summary>Guidance: waypoint to the right on your depth, then to the right and further up, then very close.</summary>
        public static void Nav(float d)
        {
            for (int i = 0; i < 3; i++) Speech.Tone(Snd.Nav, 520, 70, 0.7f, 0.6f, 0, 520, d + i * 450);
            for (int i = 0; i < 3; i++) Speech.Tone(Snd.Nav, 780, 70, 0.4f, 0.6f, 0, 780, d + 1500 + i * 450);
            for (int i = 0; i < 4; i++) Speech.Tone(Snd.Nav, 520, 70, 0.1f, 0.6f, 0, 520, d + 3000 + i * 250);
        }

        /// <summary>Scene description: picture taken / finished, continue with any key.</summary>
        public static void SceneStart()
        {
            Speech.Tone(1200, 35, 0, 0.5f, 1, 1200, 0);
            Speech.Tone(1600, 50, 0, 0.5f, 1, 1600, 60);
        }
        public static void SceneDone() { Speech.Tone(1047, 220, 0, 0.6f, 0, 1047, 0); }

        /// <summary>All sounds in a row (Shift+F6 and the mod menu entry "Listen to all sounds").</summary>
        public static void All()
        {
            Speech.Say(Loc.T("tonetest"), true);
            float d = 4200;
            Radar(d); d += 3900;
            HitDemo(d); d += 1700;
            Height(d); d += 1800;
            Big(d); d += 1400;
            Boss(d); d += 900;
            BossBeaconDemo(d); d += 4400;
            Health(d); d += 2000;
            KO(d); d += 900;
            Daze(d); d += 800;
            Fight(d); d += 2300;
            Pickup(d); d += 700;
            Item(d); d += 600;
            GoDemo(d); d += 700;
            Nav(d); d += 4300;
            ObstacleDemo(d);
        }
    }
}
