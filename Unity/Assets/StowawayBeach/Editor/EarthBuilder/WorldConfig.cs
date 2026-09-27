// Adapted from local earth-builder; see PROVENANCE.json.
using System;
using UnityEngine;

namespace YuanQi.StowawayBeach.EarthBuilder
{
    [Serializable] public class Point2 { public float x; public float z; public Vector2 Value => new Vector2(x, z); }
    [Serializable] public class PathConfig { public float width; public Point2[] points; }
    [Serializable] public class TerrainConfig
    {
        public int size;
        public int height;
        public int resolution;
        public float waterHeight;
        public float noiseScale;
        public float islandRadius;
        public string heightmapAssetPath;
    }
    [Serializable] public class BuildingConfig { public int count; public float width; public float depth; public int floors; }
    [Serializable] public class VegetationConfig { public int treeCount; }
    [Serializable] public class LakeConfig { public float x; public float z; public float radius; }

    [Serializable]
    public class WorldConfig
    {
        public int schemaVersion;
        public string name;
        public int seed;
        public TerrainConfig terrain;
        public PathConfig road;
        public PathConfig river;
        public LakeConfig[] lakes;
        public BuildingConfig buildings;
        public VegetationConfig vegetation;

        public static WorldConfig Parse(string json)
        {
            var config = JsonUtility.FromJson<WorldConfig>(json);
            if (config == null || config.schemaVersion != 1) throw new ArgumentException("WorldConfig schemaVersion must be 1.");
            if (string.IsNullOrWhiteSpace(config.name) || !System.Text.RegularExpressions.Regex.IsMatch(config.name, "^[A-Za-z0-9_-]+$"))
                throw new ArgumentException("WorldConfig name must use A-Z, 0-9, _ or -.");
            if (config.terrain == null || config.terrain.size < 64 || config.terrain.height <= 0 ||
                !IsValidResolution(config.terrain.resolution) || config.terrain.noiseScale <= 0 ||
                config.terrain.waterHeight <= 0 || config.terrain.waterHeight >= config.terrain.height ||
                config.terrain.islandRadius <= 0 || config.terrain.islandRadius > 1.2f)
                throw new ArgumentException("Invalid terrain configuration.");
            if (!string.IsNullOrEmpty(config.terrain.heightmapAssetPath) &&
                (!config.terrain.heightmapAssetPath.StartsWith("Assets/StowawayBeach/Inputs/", StringComparison.Ordinal) ||
                 !config.terrain.heightmapAssetPath.EndsWith(".png", StringComparison.OrdinalIgnoreCase)))
                throw new ArgumentException("heightmapAssetPath must be a PNG inside Assets/StowawayBeach/Inputs.");
            CheckPath(config.road, "road");
            CheckPath(config.river, "river");
            if (config.lakes != null)
                foreach (var lake in config.lakes)
                    if (lake == null || lake.radius <= 0 || lake.radius > config.terrain.size * 0.25f ||
                        Mathf.Abs(lake.x) + lake.radius > config.terrain.size * 0.5f ||
                        Mathf.Abs(lake.z) + lake.radius > config.terrain.size * 0.5f)
                        throw new ArgumentException("Invalid lake configuration.");
            if (config.buildings == null || config.buildings.count < 0 || config.buildings.count > 2000 ||
                config.buildings.width <= 0 || config.buildings.depth <= 0 || config.buildings.floors < 1 || config.buildings.floors > 8)
                throw new ArgumentException("Invalid buildings configuration.");
            if (config.vegetation == null || config.vegetation.treeCount < 0 || config.vegetation.treeCount > 20000)
                throw new ArgumentException("Invalid vegetation configuration.");
            return config;
        }

        static bool IsValidResolution(int n)
        {
            int x = n - 1;
            return n >= 33 && n <= 4097 && (x & (x - 1)) == 0;
        }

        static void CheckPath(PathConfig path, string label)
        {
            if (path == null || path.width <= 0 || path.points == null || path.points.Length < 2)
                throw new ArgumentException("Invalid " + label + " path.");
            foreach (var point in path.points)
                if (point == null || float.IsNaN(point.x) || float.IsNaN(point.z))
                    throw new ArgumentException("Invalid " + label + " point.");
        }
    }
}
