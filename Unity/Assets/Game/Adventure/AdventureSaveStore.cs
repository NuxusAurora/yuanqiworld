using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using YuanQi.StowawayBeach;

namespace YuanQi3D.Adventure
{
    [Serializable]
    public sealed class AdventureSaveData
    {
        public string format;
        public int version, slot;
        public string savedUtc;
        public bool hasPosition;
        public Vector3 position;
        public Quaternion rotation;
        public Vector2 viewAngles;
        public float viewDistance;
        public int capacity, health, energy, reserve, bullets, bladeUses, shotMode;
        public float recovery;
        public List<AdventureGuardData> guards;

        public static AdventureSaveData Capture(AdventureSession session)
        {
            var r = session.Resources;
            var data = new AdventureSaveData { format = "yuanqi-3d-adventure", version = 1, slot = session.Slot,
                savedUtc = DateTime.UtcNow.ToString("O"), hasPosition = session.HasPosition,
                position = session.Position, rotation = session.Rotation, viewAngles = session.ViewAngles,
                viewDistance = session.ViewDistance, capacity = r.Capacity, health = r.Health, energy = r.Energy,
                reserve = r.Reserve, bullets = r.Bullets, bladeUses = r.BladeUses, shotMode = (int)r.ShotMode,
                recovery = r.RecoveryProgress, guards = new List<AdventureGuardData>() };
            foreach (var pair in session.Guards) data.guards.Add(AdventureGuardData.Capture(pair.Key, pair.Value));
            return data;
        }
        public AdventureSession Restore(int expectedSlot)
        {
            if (format != "yuanqi-3d-adventure" || version != 1 || slot != expectedSlot ||
                !DateTimeOffset.TryParse(savedUtc, out _) || guards == null || guards.Count > 256)
                throw new InvalidDataException("存档格式、版本或槽位不正确");
            var session = new AdventureSession(); session.AssignSlot(slot);
            try { session.Resources.Restore(new AdventureResourceSnapshot(capacity, energy, reserve, health,
                bullets, bladeUses, (ShotResource)shotMode), recovery); }
            catch (ArgumentException e) { throw new InvalidDataException("存档资源无效", e); }
            if (hasPosition)
            {
                CheckPosition(position); CheckRotation(rotation);
                if (!Finite(viewAngles.x) || !Finite(viewAngles.y) || !Finite(viewDistance) || viewDistance < .1f || viewDistance > 30)
                    throw new InvalidDataException("存档镜头无效");
                session.SavePlayer(position, rotation, viewAngles, viewDistance);
            }
            foreach (var guard in guards)
            {
                if (guard == null || string.IsNullOrWhiteSpace(guard.id) || session.Guards.ContainsKey(guard.id))
                    throw new InvalidDataException("存档守卫标识无效");
                session.Guards.Add(guard.id, guard.Restore());
            }
            return session;
        }
        internal static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);
        internal static void CheckPosition(Vector3 p)
        {
            if (!Finite(p.x) || !Finite(p.y) || !Finite(p.z) || Mathf.Abs(p.x) > 120 || Mathf.Abs(p.z) > 120 || p.y < 5.6f || p.y > 200)
                throw new InvalidDataException("存档位置无效");
        }
        internal static void CheckRotation(Quaternion q)
        {
            float length = q.x*q.x + q.y*q.y + q.z*q.z + q.w*q.w;
            if (!Finite(length) || Mathf.Abs(length - 1) > .01f) throw new InvalidDataException("存档朝向无效");
        }
    }

    [Serializable]
    public sealed class AdventureGuardData
    {
        public string id;
        public Vector3 position, investigation;
        public Quaternion rotation;
        public int health, energy, shots, next, loops;
        public float fireRemaining, lostTime, pause, distance;
        public bool alert;
        public static AdventureGuardData Capture(string id, GuardSnapshot s) => new AdventureGuardData {
            id = id, position = s.Position, rotation = s.Rotation, health = s.Health, energy = s.Energy,
            shots = s.MagazineShots, fireRemaining = s.FireRemaining, alert = s.Alert, lostTime = s.LostTime,
            investigation = s.InvestigationPoint, next = s.Patrol.Next, pause = Mathf.Max(0,s.Patrol.Pause),
            loops = s.Patrol.Loops, distance = s.Patrol.Distance };
        public GuardSnapshot Restore()
        {
            AdventureSaveData.CheckPosition(position); AdventureSaveData.CheckRotation(rotation);
            if (health < 0 || health > 1 || energy < 0 || energy > 100000 || shots < 0 || shots > 9 || next < 0 || next >= 6 || loops < 0 ||
                !ValidTime(fireRemaining) || fireRemaining > 5 || !ValidTime(lostTime) || !ValidTime(pause) || !ValidTime(distance) ||
                !AdventureSaveData.Finite(investigation.x) || !AdventureSaveData.Finite(investigation.y) || !AdventureSaveData.Finite(investigation.z))
                throw new InvalidDataException("存档守卫进度无效");
            return new GuardSnapshot { Position = position, Rotation = rotation, Health = health, Energy = energy,
                MagazineShots = shots, FireRemaining = fireRemaining, Alert = alert, LostTime = lostTime,
                InvestigationPoint = investigation, Patrol = new PortGuardPatrol.Progress(next,pause,loops,distance) };
        }
        private static bool ValidTime(float n) => AdventureSaveData.Finite(n) && n >= 0;
    }

    public sealed class AdventureSaveStore
    {
        public const int SlotCount = 3;
        public static string DefaultDirectory
        {
            get
            {
                var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args,"-adventureSaveDirectory");
                return index >= 0 && index+1 < args.Length ? Path.GetFullPath(args[index+1]) :
                    Path.Combine(Application.persistentDataPath, "Adventure3D");
            }
        }
        private readonly string directory;
        public AdventureSaveStore(string directory) { this.directory = Path.GetFullPath(directory); }
        public string PathFor(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(directory, $"beach-slot-{slot}-v1.json");
        }
        public AdventureSaveData Read(int slot)
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;
            if (new FileInfo(path).Length > 1024*1024) throw new InvalidDataException("存档过大");
            AdventureSaveData data;
            try { data = JsonUtility.FromJson<AdventureSaveData>(File.ReadAllText(path)); }
            catch (ArgumentException e) { throw new InvalidDataException("存档无法解析", e); }
            if (data == null) throw new InvalidDataException("存档为空或已损坏");
            data.Restore(slot);
            return data;
        }
        public AdventureSession Open(int slot)
        {
            var data = Read(slot);
            if (data != null) return data.Restore(slot);
            var session = new AdventureSession(); session.AssignSlot(slot); return session;
        }
        public void Save(AdventureSession session)
        {
            var data = AdventureSaveData.Capture(session); data.Restore(session.Slot);
            string path = PathFor(session.Slot), temporary = path + ".tmp";
            Directory.CreateDirectory(directory);
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
                if (File.Exists(path)) File.Replace(temporary, path, path + ".bak");
                else File.Move(temporary, path);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
