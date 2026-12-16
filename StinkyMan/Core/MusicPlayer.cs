using System.Collections.Generic;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;

namespace StinkyMan.Core
{
    /// <summary>
    /// Musique par zone : un fichier audio par biome dans Content
    /// (music-&lt;theme&gt;.wav, boucle de 24 s générée hors-ligne, chantier C).
    /// Ambiance lente, sale et glauque, jamais joyeuse ni agressante.
    /// Aucune synthèse à l'exécution. Transitions en fondu croisé.
    /// </summary>
    public static class MusicPlayer
    {
        // Thèmes demandés par Game1 (un par biome + boss + route par défaut).
        private static readonly string[] Themes =
        {
            "ruelle", "fromagerie", "village", "egouts", "decharge", "marais",
            "ville", "usine", "tour", "nord", "station", "boss", "route",
        };

        private static readonly Dictionary<string, SoundEffect> themeCache =
            new Dictionary<string, SoundEffect>();

        private static SoundEffectInstance instance;
        private static SoundEffectInstance fadingOut;
        private static bool initialized = false;
        private static string currentTheme = null;
        private static float targetVolume = 0f;
        private const float MaxVolume = 0.65f;

        /// <summary>Chargé depuis GameSounds.Load, seul point d'accès au ContentManager.</summary>
        public static void Load(ContentManager content)
        {
            foreach (string theme in Themes)
            {
                try { themeCache[theme] = content.Load<SoundEffect>("music-" + theme); }
                catch { /* thème absent : silence plutôt que synthèse */ }
            }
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

        public static void Play(string theme = "route")
        {
            if (theme != currentTheme)
            {
                currentTheme = theme;
                // Thème inconnu ou fichier absent : repli sur la route,
                // sinon on garde l'instance courante (pas de coupure).
                if (!themeCache.TryGetValue(theme, out SoundEffect effect))
                    themeCache.TryGetValue("route", out effect);
                if (effect != null) StartInstance(effect);
            }
            targetVolume = MaxVolume;
            // Reprise sans remettre le volume à zéro : Play() est appelé à
            // chaque frame, un état transitoire != Playing (pause, fondu
            // sortant terminé) ne doit pas épingler le volume à 0. Le fondu
            // d'Update gère la montée ; une instance neuve démarre déjà à 0
            // (StartInstance) et une instance arrêtée par fondu est à 0.
            if (instance != null && instance.State != SoundState.Playing)
                instance.Play();
        }

        public static void Stop() => targetVolume = 0f;

        /// <summary>Fondu de 1,2 s vers le volume cible, jamais de coupure nette.</summary>
        public static void Update(float dt)
        {
            if (!initialized || instance == null) return;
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
