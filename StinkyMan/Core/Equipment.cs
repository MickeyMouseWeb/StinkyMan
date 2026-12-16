namespace StinkyMan.Core
{
    /// <summary>Outil actif équipé sur le CLIC DROIT (demande Michael
    /// 2026-12-15 : « on équipe un objet/compétence active et c'est le
    /// clic droit qui l'utilise, fini les touches multiples »).
    /// Le rot reste l'attaque de base au clic gauche maintenu (Espace/J
    /// en secours) : il ne fait pas partie du cycle.
    /// Sélection de l'actif : molette souris (les deux sens), Tab ou
    /// clic molette pour avancer. Utilisation : clic droit, ou touche
    /// X en secours clavier unique. Les anciennes touches directes
    /// (Maj/K pet, F charge, G aura, C coca) sont retirées.</summary>
    public enum ActiveTool
    {
        None,
        Pet,      // Pet Propulsif (dash)
        Grappin,  // Grappin-Liane de Moisissure
        Charge,   // Bottes Roquefort Sismiques (10 s)
        Bombes,   // Bombes Camembert
        Aura,     // Aura Camouflage de Poubelle
        Coca,     // Canette de soda (boost du rot)
    }

    /// <summary>Équipement porté par StinkyMan (demande Michael 2026-12-15).
    /// 4 emplacements passifs : gants, pelle, bottes, amulette. Posséder
    /// ne suffit pas : l'effet ne s'applique que si la pièce est ÉQUIPÉE
    /// (onglet Inventaire de la pause, Entrée sur l'objet pour
    /// équiper/retirer). Par défaut tout est équipé dès l'obtention,
    /// pour ne pas casser les parties existantes.
    ///
    /// En plus : l'OUTIL ACTIF du clic droit (voir ActiveTool). C'est un
    /// état runtime seulement, volontairement NON sauvegardé : au
    /// chargement, Player ré-équipe automatiquement le premier outil
    /// possédé, et tout nouvel outil débloqué s'équipe tout seul. La
    /// sauvegarde existante n'a donc pas à changer.</summary>
    public static class Equipment
    {
        public static bool HasBoots { get; set; } = false;
        public static bool HasAmulet { get; set; } = false;
        public static bool GlovesEquipped { get; set; } = true;
        public static bool PelleEquipped { get; set; } = true;
        public static bool BootsEquipped { get; set; } = true;
        public static bool AmuletEquipped { get; set; } = true;

        public static bool BootsActive => HasBoots && BootsEquipped;
        public static bool AmuletActive => HasAmulet && AmuletEquipped;

        /// <summary>Outil actuellement équipé sur le clic droit.</summary>
        public static ActiveTool ActiveTool { get; set; } = ActiveTool.None;

        // ---- Requêtes vers Room -------------------------------------------------
        // Le grappin et les bombes ont leurs effets dans Room (poteaux,
        // ennemis, murs fissurés, liste des bombes posées) : Player ne
        // peut pas les exécuter lui-même. Au clic droit, Player dépose
        // donc une requête ici, consommée le MÊME frame par
        // Room.UpdateJalon6 (player.Update tourne juste avant).
        // Intégration Room.cs (2 lignes) :
        //   else if (Equipment.ConsumeGrappleRequest() && player.HasGrapple)
        //   if (Equipment.ConsumeBombRequest() && player.HasBombes)
        // en remplacement de Pressed(Keys.L) / Pressed(Keys.B).
        // La requête expire vite : si elle n'est pas consommée (dialogue,
        // cinématique), elle ne part pas en retard dans la figure du joueur.
        private static float grappleRequestTimer = 0f;
        private static float bombRequestTimer = 0f;
        private const float RequestLifetime = 0.25f;

        public static void RequestGrapple() => grappleRequestTimer = RequestLifetime;
        public static void RequestBomb() => bombRequestTimer = RequestLifetime;

        public static bool ConsumeGrappleRequest()
        {
            if (grappleRequestTimer <= 0f) return false;
            grappleRequestTimer = 0f;
            return true;
        }

        public static bool ConsumeBombRequest()
        {
            if (bombRequestTimer <= 0f) return false;
            bombRequestTimer = 0f;
            return true;
        }

        /// <summary>À appeler chaque frame de jeu (Player.Update) pour
        /// faire expirer les requêtes non consommées.</summary>
        public static void TickRequests(float dt)
        {
            if (grappleRequestTimer > 0f) grappleRequestTimer -= dt;
            if (bombRequestTimer > 0f) bombRequestTimer -= dt;
        }

        /// <summary>Nom court affiché dans le HUD sous la case clic droit.</summary>
        public static string ToolLabel(ActiveTool tool) => tool switch
        {
            ActiveTool.Pet => "PET PROPULSIF",
            ActiveTool.Grappin => "GRAPPIN-LIANE",
            ActiveTool.Charge => "BOTTES ROQUEFORT",
            ActiveTool.Bombes => "BOMBES CAMEMBERT",
            ActiveTool.Aura => "AURA POUBELLE",
            ActiveTool.Coca => "CANETTE COCA",
            _ => "",
        };

        public static void Reset()
        {
            HasBoots = HasAmulet = false;
            GlovesEquipped = PelleEquipped = BootsEquipped = AmuletEquipped = true;
            ActiveTool = ActiveTool.None;
            grappleRequestTimer = 0f;
            bombRequestTimer = 0f;
        }
    }
}
