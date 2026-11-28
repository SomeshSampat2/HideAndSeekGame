using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public enum LevelId
    {
        Mansion = 0,
        Toymaker = 1
    }

    public class LevelDefinition
    {
        public readonly LevelId Id;
        public readonly string Name;
        public readonly string MenuTitle;
        public readonly string MenuSubtitle;
        public readonly string MapNumber;
        public readonly string PlayHider;
        public readonly string PlayHunter;
        public readonly string LoadingLine;
        public readonly string EnteringLine;
        public readonly string PrepToast;
        public readonly string HunterToast;
        public readonly string SeekerName;

        public LevelDefinition(
            LevelId id, string name, string menuTitle, string menuSubtitle, string mapNumber,
            string playHider, string playHunter, string loadingLine, string enteringLine,
            string prepToast, string hunterToast, string seekerName)
        {
            Id = id;
            Name = name;
            MenuTitle = menuTitle;
            MenuSubtitle = menuSubtitle;
            MapNumber = mapNumber;
            PlayHider = playHider;
            PlayHunter = playHunter;
            LoadingLine = loadingLine;
            EnteringLine = enteringLine;
            PrepToast = prepToast;
            HunterToast = hunterToast;
            SeekerName = seekerName;
        }
    }

    public interface ILevelWorld
    {
        LevelDefinition Definition { get; }
        void Build();
        void Update(float dt);
        void ResetBarrier();
        void RemoveBarrier();
        void SetAtmosphere(bool on);
        void SetShadowQuality(string level);
        string SurfaceAt(float x, float z);
        string ZoneLabelAt(float x, float z);
        List<BoxCollider3D> GetColliders();
        NavGrid GetNav();
        List<Vector3> GetWaypoints();
        Vector3 GetPlayerSpawn();
        Vector3 GetSeekerSpawn();
        Vector3 GetHunterSpawn();
        HiderPlan[] GetHiderPlans();
        HidingSpot[] GetAlternateSpots();
    }

    public static class LevelCatalog
    {
        public static readonly LevelDefinition Mansion = new LevelDefinition(
            LevelId.Mansion,
            "The Grand Mansion",
            "GRAND MANSION",
            "Marble halls and candlelit rooms",
            "MAP 01",
            "ENTER THE MANSION",
            "BEGIN THE HUNT",
            "Polishing the marble…",
            "Entering the mansion…",
            "PREPARATION  ·  Find your surface",
            "THE HOUSE IS CLOSING",
            "The Curator");

        public static readonly LevelDefinition Toymaker = new LevelDefinition(
            LevelId.Toymaker,
            "Toymaker's Workshop",
            "TOYMAKER'S WORKSHOP",
            "A cluttered attic of painted toys",
            "MAP 02",
            "ENTER THE WORKSHOP",
            "BEGIN THE SEARCH",
            "Winding the toys…",
            "Entering the workshop…",
            "PREPARATION  ·  Hide among the toys",
            "THE WORKSHOP IS WAKING",
            "The Toymaker");

        public static readonly LevelDefinition[] All = { Mansion, Toymaker };

        public static LevelId Sanitize(int raw)
        {
            return raw == (int)LevelId.Toymaker ? LevelId.Toymaker : LevelId.Mansion;
        }

        public static LevelDefinition Get(LevelId id)
        {
            return id == LevelId.Toymaker ? Toymaker : Mansion;
        }

        public static ILevelWorld Create(LevelId id, MaterialLibrary materials, Transform root)
        {
            if (id == LevelId.Toymaker) return new ToymakerWorkshop(materials, root);
            return new Mansion(materials, root);
        }
    }
}
