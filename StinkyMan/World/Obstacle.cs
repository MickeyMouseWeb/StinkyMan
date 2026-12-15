using Microsoft.Xna.Framework;

namespace StinkyMan.World
{
    /// <summary>
    /// Un élément de décor solide d'une pièce : maison, arbre, voiture,
    /// étal, puits... Chaque objet du monde a un nom et une boîte de
    /// collision qui correspond à ce qu'on voit à l'écran.
    /// </summary>
    public class Obstacle
    {
        public string Name { get; }
        public Rectangle Bounds { get; }
        public bool Solid { get; set; } = true;

        public Obstacle(string name, int x, int y, int width, int height)
        {
            Name = name;
            Bounds = new Rectangle(x, y, width, height);
        }
    }
}
