using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StinkyMan.Core;
using StinkyMan.World;

namespace StinkyMan.Tools
{
    /// <summary>
    /// Éditeur de zones intégré (F2) : placer, déplacer, supprimer des
    /// objets du catalogue, sauvegarder la zone en JSON sans recompiler.
    /// Tab : objet suivant · Clic : placer/sélectionner · Glisser : déplacer
    /// Suppr : retirer · Ctrl+S : sauvegarder · F2 : quitter
    /// </summary>
    public class ZoneEditor
    {
        public bool IsActive { get; private set; }
        private readonly List<string> catalog = new List<string>();
        private int catalogIndex = 0;
        private Prop selected;
        private Vector2 dragOffset;
        private MouseState prevMouse;
        private KeyboardState prevKeys;
        private string message = "";

        public ZoneEditor()
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "Content", "Data", "prop_catalog.json");
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                foreach (var e in doc.RootElement.EnumerateArray())
                    catalog.Add(e.GetProperty("id").GetString());
            }
            catch { }
            if (catalog.Count == 0) catalog.Add("baril");
        }

        public void Toggle() { IsActive = !IsActive; selected = null; }

        public void Update(Room room, Matrix scaleMatrix)
        {
            var keys = Keyboard.GetState();
            var mouse = Mouse.GetState();
            Vector2 pos = Vector2.Transform(new Vector2(mouse.X, mouse.Y),
                Matrix.Invert(scaleMatrix));

            if (keys.IsKeyDown(Keys.Tab) && prevKeys.IsKeyUp(Keys.Tab))
                catalogIndex = (catalogIndex + 1) % catalog.Count;

            bool click = mouse.LeftButton == ButtonState.Pressed &&
                         prevMouse.LeftButton == ButtonState.Released;
            if (click)
            {
                selected = null;
                for (int i = room.Props.Count - 1; i >= 0; i--)
                {
                    var p = room.Props[i];
                    if (new Rectangle((int)p.Position.X, (int)p.Position.Y, p.Width, p.Height)
                            .Contains(pos))
                    {
                        selected = p;
                        dragOffset = p.Position - pos;
                        break;
                    }
                }
                if (selected == null)
                {
                    selected = new Prop(catalog[catalogIndex], pos.X - 40, pos.Y - 40, 80);
                    room.Props.Add(selected);
                    dragOffset = selected.Position - pos;
                }
            }
            if (selected != null && mouse.LeftButton == ButtonState.Pressed)
                selected.Position = pos + dragOffset;

            if (selected != null && keys.IsKeyDown(Keys.Delete) && prevKeys.IsKeyUp(Keys.Delete))
            {
                room.Props.Remove(selected);
                selected = null;
            }
            if ((keys.IsKeyDown(Keys.LeftControl) || keys.IsKeyDown(Keys.RightControl)) &&
                keys.IsKeyDown(Keys.S) && prevKeys.IsKeyUp(Keys.S))
            {
                ZoneLoader.Save(room);
                message = "Zone " + room.Id + " sauvegardee en JSON";
            }

            prevMouse = mouse;
            prevKeys = keys;
        }

        public void Draw(SpriteBatch sb, Room room)
        {
            sb.Draw(Assets.Pixel, new Rectangle(0, 0, Game1.VirtualWidth, 26), Color.Black * 0.8f);
            sb.DrawString(Assets.GameFont,
                $"EDITEUR {room.Id} · Tab: {catalog[catalogIndex]} · Clic: placer · Suppr: retirer · Ctrl+S: sauver",
                new Vector2(8, 4), Color.Yellow);
            if (message.Length > 0)
                sb.DrawString(Assets.GameFont, message, new Vector2(8, 30), Color.Lime);
            if (selected != null)
            {
                var r = new Rectangle((int)selected.Position.X, (int)selected.Position.Y,
                    selected.Width, selected.Height);
                sb.Draw(Assets.Pixel, new Rectangle(r.Left, r.Top, r.Width, 2), Color.Yellow);
                sb.Draw(Assets.Pixel, new Rectangle(r.Left, r.Bottom, r.Width, 2), Color.Yellow);
                sb.Draw(Assets.Pixel, new Rectangle(r.Left, r.Top, 2, r.Height), Color.Yellow);
                sb.Draw(Assets.Pixel, new Rectangle(r.Right, r.Top, 2, r.Height), Color.Yellow);
                sb.Draw(Assets.Pixel, selected.Collider, Color.Red * 0.5f);
            }
        }
    }
}
