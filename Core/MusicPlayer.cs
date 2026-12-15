using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;

namespace StinkyMan.Core
{
    /// <summary>
    /// Musique de jeu procédurale : ambiance lente, sale et glauque.
    /// Drone grave en mineur, basse crade désaccordée, notes éparses.
    /// Rien de joyeux, rien d'agressant : ça doit sentir la fosse septique.
    /// </summary>
    public static class MusicPlayer
    {
        private static SoundEffectInstance instance;
        private static SoundEffectInstance fadingOut;
        private static bool initialized = false;
        private static string currentTheme = null;
        // Jalon 8 : chaque thème est généré une seule fois puis réutilisé.
        // Avant : régénération complète (16 s d'échantillons) et fuite du
        // SoundEffect à chaque changement de biome.
        private static readonly Dictionary<string, SoundEffect> themeCache =
            new Dictionary<string, SoundEffect>();

        private static void Initialize(string theme)
        {
            if (themeCache.TryGetValue(theme, out var cached))
            {
                StartInstance(cached);
                return;
            }
            const int sampleRate = 44100;
            const double duration = 16.0;
            int total = (int)(sampleRate * duration);
            byte[] buffer = new byte[total * 2];

            // Un thème par biome : racines, notes et caractère différents
            double[] roots; (double time, double freq)[] notes; double noteGain;
            switch (theme)
            {
                case "ruelle": // sombre, presque vide, gouttes d'eau
                    roots = new[] { 49.0, 46.25, 43.65, 41.20 };
                    notes = new[] { (2.0, 587.33), (6.5, 466.16), (11.0, 587.33), (14.5, 415.30) };
                    noteGain = 0.18; break;
                case "fromagerie": // industriel, froid, mécanique
                    roots = new[] { 65.41, 61.74, 58.27, 55.0 };
                    notes = new[] { (0.5, 130.81), (2.5, 155.56), (4.5, 130.81), (6.5, 196.0),
                                    (8.5, 130.81), (10.5, 155.56), (12.5, 174.61), (14.5, 146.83) };
                    noteGain = 0.22; break;
                case "village": // lent, sale, un peu mélancolique
                    roots = new[] { 73.42, 65.41, 58.27, 65.41 };
                    notes = new[] { (1.0, 293.66), (4.0, 349.23), (7.0, 293.66), (10.0, 261.63),
                                    (13.0, 233.08), (15.0, 293.66) };
                    noteGain = 0.26; break;
                case "egouts": // gouttes lentes, drone bas, eau croupie : sale et glauque
                    roots = new[] { 41.20, 38.89, 36.71, 34.65 };
                    notes = new[] { (1.5, 1046.5), (5.0, 880.0), (8.5, 1174.7),
                                    (12.0, 783.99), (15.0, 1046.5) };
                    noteGain = 0.13; break;
                case "decharge": // métal rouillé, drone grave, tintements lointains
                    roots = new[] { 36.71, 34.65, 32.70, 30.87 };
                    notes = new[] { (1.0, 392.0), (4.5, 311.13), (8.0, 466.16),
                                    (11.5, 349.23), (14.5, 261.63) };
                    noteGain = 0.16; break;
                case "marais": // gouttes lentes, nappes basses, eau acide
                    roots = new[] { 43.65, 41.20, 38.89, 36.71 };
                    notes = new[] { (2.0, 880.0), (6.0, 739.99), (10.0, 987.77),
                                    (13.5, 659.25) };
                    noteGain = 0.12; break;
                case "ville": // tic-tac froid désaccordé, drone stérile sale
                    roots = new[] { 58.27, 55.0, 51.91, 49.0 };
                    notes = new[] { (0.5, 932.33), (2.0, 932.33), (3.5, 830.61), (5.0, 932.33),
                                    (8.5, 739.99), (10.0, 932.33), (13.5, 698.46) };
                    noteGain = 0.10; break;
                case "usine": // électro-industriel lent, cuves qui suintent
                    roots = new[] { 43.65, 41.20, 38.89, 36.71 };
                    notes = new[] { (1.0, 174.61), (3.0, 164.81), (5.0, 174.61), (7.0, 220.0),
                                    (9.0, 174.61), (11.0, 155.56), (13.0, 146.83), (15.0, 164.81) };
                    noteGain = 0.18; break;
                case "tour": // orgue grave lent, glauque, sommet stérile
                    roots = new[] { 32.70, 30.87, 29.14, 27.50 };
                    notes = new[] { (2.0, 261.63), (6.0, 233.08), (10.0, 220.0), (14.0, 196.0) };
                    noteGain = 0.22; break;
                case "nord": // route du nord : vent froid, ferraille lointaine
                    roots = new[] { 49.0, 43.65, 41.20, 38.89 };
                    notes = new[] { (1.5, 349.23), (5.0, 311.13), (9.0, 349.23),
                                    (12.5, 261.63), (15.0, 293.66) };
                    noteGain = 0.17; break;
                case "station": // épuration : gouttes acides, pompes lentes
                    roots = new[] { 38.89, 36.71, 34.65, 36.71 };
                    notes = new[] { (1.0, 698.46), (4.0, 587.33), (7.5, 783.99),
                                    (11.0, 523.25), (14.5, 698.46) };
                    noteGain = 0.12; break;
                case "boss": // drone très bas, notes rares et fausses, jamais agressant
                    roots = new[] { 27.50, 26.96, 25.96, 24.50 };
                    notes = new[] { (2.0, 110.0), (6.0, 103.83), (10.0, 116.54),
                                    (14.0, 98.0) };
                    noteGain = 0.30; break;
                default: // route, cimetière
                    roots = new[] { 55.0, 43.65, 65.41, 41.20 };
                    notes = new[] { (1.0, 220.0), (3.5, 261.63), (6.0, 196.0), (8.5, 174.61),
                                    (11.0, 164.81), (13.5, 220.0), (15.0, 146.83) };
                    noteGain = 0.30; break;
            }

            for (int i = 0; i < total; i++)
            {
                double t = (double)i / sampleRate;
                int chord = (int)(t / 4.0) % 4;
                double root = roots[chord];

                double drone = Math.Sin(2 * Math.PI * root * t) * 0.42
                             + Math.Sin(2 * Math.PI * root * 1.5 * 1.003 * t) * 0.16
                             + Math.Sin(2 * Math.PI * root * 2.0 * 0.998 * t) * 0.10;

                double phase = (root * 2 * t) % 1.0;
                double saw = (phase * 2 - 1) * 0.12;
                double pulse = 0.6 + 0.4 * Math.Sin(2 * Math.PI * 0.25 * t);
                double bass = saw * pulse;

                double melody = 0;
                foreach (var (noteTime, freq) in notes)
                {
                    double dt = t - noteTime;
                    if (dt >= 0 && dt < 2.5)
                    {
                        double env = Math.Exp(-dt * 1.8);
                        melody += Math.Sin(2 * Math.PI * freq * t) * noteGain * env
                                + Math.Sin(2 * Math.PI * freq * 2.01 * t) * 0.04 * env;
                    }
                }

                double fade = Math.Min(1.0, Math.Min(t, duration - t) / 0.5);
                double sample = Math.Clamp((drone + bass + melody) * fade, -1.0, 1.0);
                short value = (short)(sample * short.MaxValue);
                buffer[i * 2] = (byte)(value & 0xFF);
                buffer[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }

            var effect = new SoundEffect(buffer, sampleRate, AudioChannels.Mono);
            themeCache[theme] = effect;
            StartInstance(effect);
        }

        private static void StartInstance(SoundEffect effect)
        {
            // Transitions rapprochées : l'ancien fondu est fermé proprement
            // au lieu d'être écrasé (fuite d'instance).
            if (fadingOut != null) { fadingOut.Stop(); fadingOut.Dispose(); }
            fadingOut = instance;
            instance = effect.CreateInstance();
            instance.IsLooped = true;
            instance.Volume = 0f;
            initialized = true;
        }

        private static float targetVolume = 0f;
        private const float MaxVolume = 0.65f;

        public static void Play(string theme = "route")
        {
            if (theme != currentTheme)
            {
                currentTheme = theme;
                Initialize(theme);
            }
            targetVolume = MaxVolume;
            if (instance.State != SoundState.Playing) { instance.Volume = 0f; instance.Play(); }
        }

        public static void Stop() => targetVolume = 0f;

        /// <summary>Fondu de 1,2 s vers le volume cible, jamais de coupure nette.</summary>
        public static void Update(float dt)
        {
            if (!initialized) return;
            float step = MaxVolume / 1.2f * dt;
            if (fadingOut != null && fadingOut.State == SoundState.Playing)
            {
                fadingOut.Volume = System.Math.Max(0f, fadingOut.Volume - step);
                if (fadingOut.Volume <= 0f) { fadingOut.Stop(); fadingOut.Dispose(); fadingOut = null; }
            }
            if (instance.Volume < targetVolume)
                instance.Volume = System.Math.Min(targetVolume, instance.Volume + step);
            else if (instance.Volume > targetVolume)
            {
                instance.Volume = System.Math.Max(targetVolume, instance.Volume - step);
                if (instance.Volume <= 0f && instance.State == SoundState.Playing) instance.Stop();
            }
        }
    }
}
