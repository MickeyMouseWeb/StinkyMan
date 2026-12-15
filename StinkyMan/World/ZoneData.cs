using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace StinkyMan.World
{
    public class ZoneObjectData
    {
        public string CatalogId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public int Width { get; set; } = 80;
        public bool Solid { get; set; } = true;
        public bool BlocksFully { get; set; }
        public bool IsLockedGate { get; set; }
        public string WorldId { get; set; }
        public float Rotation { get; set; }
        public string Kind { get; set; }
        public bool Pushable { get; set; }
    }

    public class ZoneObstacleData
    {
        public string Name { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
    }

    public class ZoneData
    {
        public string Id { get; set; }
        public List<ZoneObjectData> Objects { get; set; } = new List<ZoneObjectData>();
        public List<ZoneObstacleData> Obstacles { get; set; } = new List<ZoneObstacleData>();
    }

    /// <summary>
    /// Zones en JSON externe : les objets d'une pièce vivent dans
    /// Content/Data/Zones/&lt;id&gt;.json, éditables en jeu avec F2.
    /// Si le fichier existe, il remplace les objets codés dans Rooms.cs.
    /// </summary>
    public static class ZoneLoader
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        public static string ZonePath(string id) =>
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content", "Data", "Zones", id + ".json");

        public static bool TryLoad(Room room)
        {
            string path = ZonePath(room.Id);
            if (!File.Exists(path)) return false;
            try
            {
                var data = JsonSerializer.Deserialize<ZoneData>(File.ReadAllText(path));
                if (data == null) return false;
                // Props spéciaux codés (table du labo selon l'histoire) conservés
                var specials = room.Props.FindAll(p => p.WorldId != null && p.WorldId.EndsWith(":table"));
                room.Props.Clear();
                room.Props.AddRange(specials);
                foreach (var o in data.Objects)
                {
                    if (o.WorldId != null && WorldState.OpenedGates.Contains(o.WorldId) &&
                        o.Kind != "brazier" && o.Kind != "lever" && o.Kind != "valve") continue;
                    if (o.Kind != null && o.Kind.StartsWith("chest") && o.WorldId != null &&
                        WorldState.CollectedObjects.Contains(o.WorldId)) continue;
                    var prop = new Prop(o.CatalogId, o.X, o.Y, o.Width)
                    {
                        Solid = o.Solid,
                        BlocksFully = o.BlocksFully,
                        IsLockedGate = o.IsLockedGate,
                        WorldId = o.WorldId, Rotation = o.Rotation, Kind = o.Kind, Pushable = o.Pushable,
                    };
                    if (o.Kind == "brazier" && o.WorldId != null && WorldState.OpenedGates.Contains(o.WorldId)) prop.Lit = true;
                    room.Props.Add(prop);
                }
                room.Obstacles.Clear();
                foreach (var o in data.Obstacles)
                    room.Obstacles.Add(new Obstacle(o.Name, o.X, o.Y, o.Width, o.Height));
                return true;
            }
            catch { return false; }
        }

        public static string Save(Room room)
        {
            var data = new ZoneData { Id = room.Id };
            foreach (var p in room.Props)
                data.Objects.Add(new ZoneObjectData
                {
                    CatalogId = p.SpriteName, X = p.Position.X, Y = p.Position.Y,
                    Width = p.Width, Solid = p.Solid, BlocksFully = p.BlocksFully,
                    IsLockedGate = p.IsLockedGate, WorldId = p.WorldId, Rotation = p.Rotation, Kind = p.Kind, Pushable = p.Pushable,
                });
            foreach (var o in room.Obstacles)
                data.Obstacles.Add(new ZoneObstacleData
                {
                    Name = o.Name, X = o.Bounds.X, Y = o.Bounds.Y,
                    Width = o.Bounds.Width, Height = o.Bounds.Height,
                });
            string path = ZonePath(room.Id);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonSerializer.Serialize(data, Options));
            return path;
        }
    }
}
