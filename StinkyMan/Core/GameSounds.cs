using System;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace StinkyMan.Core
{
    public static class GameSounds
    {
        public static SoundEffect KeyPickup { get; private set; }
        public static SoundEffect GateOpen { get; private set; }
        public static SoundEffect DoorOpen { get; private set; }
        public static SoundEffect PowerUnlock { get; private set; }
        public static SoundEffect PlayerHurt { get; private set; }
        public static SoundEffect Footstep { get; private set; }
        public static SoundEffect MenuClick { get; private set; }

        public static SoundEffect EnemyHit { get; private set; }
        public static SoundEffect EnemyDie { get; private set; }
        public static SoundEffect ParfumSpray { get; private set; }
        public static SoundEffect ParfumGirlEw { get; private set; }
        public static SoundEffect VacuumMove { get; private set; }
        public static SoundEffect VacuumSuck { get; private set; }
        public static SoundEffect CleanManShoot { get; private set; }
        public static SoundEffect CleanManHurt { get; private set; }
        public static SoundEffect DashFart { get; private set; }

        public static void Load(ContentManager content)
        {
            KeyPickup = LoadOrFallback(content, "keyPickup", () => CreateTone(new[] { 880f, 1320f }, 0.07f, 0.5f, false));
            GateOpen = LoadOrFallback(content, "gateOpen", () => CreateTone(new[] { 220f, 165f, 290f }, 0.09f, 0.6f, true));
            DoorOpen = LoadOrFallback(content, "doorOpen", () => CreateTone(new[] { 180f, 240f }, 0.08f, 0.5f, true));
            PowerUnlock = LoadOrFallback(content, "powerUnlock", () => CreateTone(new[] { 440f, 554f, 659f, 880f }, 0.11f, 0.6f, false));
            PlayerHurt = LoadOrFallback(content, "playerHurt", () => CreateTone(new[] { 240f, 150f, 95f }, 0.08f, 0.65f, true));
            Footstep = LoadOrFallback(content, "footstep", () => CreateNoise(0.045f, 0.25f));
            MenuClick = CreateTone(new[] { 330f, 262f }, 0.06f, 0.10f, false); // doux, bas, discret

            EnemyHit = LoadOrFallback(content, "enemyHit", () => CreateTone(new[] { 300f, 420f }, 0.04f, 0.45f, true));
            EnemyDie = LoadOrFallback(content, "enemyDie", () => CreateTone(new[] { 380f, 260f, 140f, 70f }, 0.07f, 0.6f, true));
            ParfumSpray = LoadOrFallback(content, "parfumSpray", () => CreateNoise(0.22f, 0.5f));
            ParfumGirlEw = LoadOrFallback(content, "parfumGirlEw", () => CreateTone(new[] { 620f, 480f, 340f }, 0.08f, 0.55f, false));
            VacuumMove = LoadOrFallback(content, "vacuumMove", () => CreateTone(new[] { 85f, 92f }, 0.09f, 0.28f, true));
            VacuumSuck = LoadOrFallback(content, "vacuumSuck", () => CreateTone(new[] { 110f, 145f, 180f }, 0.06f, 0.5f, true));
            CleanManShoot = LoadOrFallback(content, "cleanManShoot", () => CreateTone(new[] { 520f, 780f, 390f }, 0.05f, 0.5f, false));
            CleanManHurt = LoadOrFallback(content, "cleanManHurt", () => CreateTone(new[] { 190f, 130f }, 0.08f, 0.6f, true));
            DashFart = CreateFart(); // pet propulsif : bruit filtré descendant, gratuit et fier
        }

        private static SoundEffect LoadOrFallback(ContentManager content, string assetName, Func<SoundEffect> fallback)
        {
            try { return content.Load<SoundEffect>(assetName); }
            catch { return fallback(); }
        }

        private static SoundEffect CreateTone(float[] freqs, float noteDuration, float volume, bool squareWave)
        {
            int sampleRate = 22050;
            int samplesPerNote = (int)(sampleRate * noteDuration);
            byte[] buffer = new byte[samplesPerNote * freqs.Length * 2];

            for (int n = 0; n < freqs.Length; n++)
            {
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = 1f - ((float)i / samplesPerNote);
                    double wave = Math.Sin(2.0 * Math.PI * freqs[n] * t);
                    if (squareWave) wave = wave >= 0 ? 1.0 : -1.0;

                    short sample = (short)(wave * env * volume * short.MaxValue);
                    int idx = (n * samplesPerNote + i) * 2;
                    buffer[idx] = (byte)(sample & 0xFF);
                    buffer[idx + 1] = (byte)((sample >> 8) & 0xFF);
                }
            }
            return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
        }

        private static SoundEffect CreateFart()
        {
            int sampleRate = 22050;
            int total = (int)(sampleRate * 0.32f);
            byte[] buffer = new byte[total * 2];
            Random rng = new Random(42);
            double last = 0, phase = 0;
            for (int i = 0; i < total; i++)
            {
                float p = (float)i / total;
                double freq = 130 - 75 * p; // descente glorieuse
                phase += 2 * Math.PI * freq / sampleRate;
                double buzz = Math.Sin(phase) > 0 ? 0.55 : -0.55;
                last = (last + (rng.NextDouble() * 2 - 1) * 0.6) * 0.72;
                double env = Math.Sin(Math.PI * Math.Min(1f, p * 1.15f));
                short v = (short)((buzz * 0.5 + last * 0.8) * env * 0.75 * short.MaxValue);
                buffer[i * 2] = (byte)(v & 0xFF);
                buffer[i * 2 + 1] = (byte)((v >> 8) & 0xFF);
            }
            return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
        }

        private static SoundEffect CreateNoise(float duration, float volume)
        {
            int sampleRate = 22050;
            int totalSamples = (int)(sampleRate * duration);
            byte[] buffer = new byte[totalSamples * 2];
            Random rng = new Random();
            double lastVal = 0;

            for (int i = 0; i < totalSamples; i++)
            {
                float progress = (float)i / totalSamples;
                float env = (progress < 0.15f) ? (progress / 0.15f) : (1f - progress);
                lastVal = (lastVal + (rng.NextDouble() * 2.0 - 1.0)) * 0.5;
                short sample = (short)(lastVal * env * volume * short.MaxValue);
                buffer[i * 2] = (byte)(sample & 0xFF);
                buffer[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
            }
            return new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
        }
    }
}
