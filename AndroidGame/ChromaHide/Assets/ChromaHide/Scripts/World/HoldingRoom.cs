using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// A sealed waiting room parked far outside the arena. The hunter spends the hiding phase in
    /// here, with solid walls and a ceiling between him and the map, and is moved into the arena
    /// only when the hunt starts.
    /// </summary>
    public static class HoldingRoom
    {
        public static readonly Vector3 Origin = new Vector3(240f, 0f, 0f);
        public const float Size = 8f;
        public const float Height = 3.2f;
        public const float Thickness = 0.3f;

        public static Vector3 Spawn => Origin + new Vector3(0f, 0f, -0.6f);
        public static float SpawnYaw => 0f;

        public static void Build(Builder b, MaterialLibrary m, Material wall, Material floor, Material ceiling, Color lampColor)
        {
            string previous = b.Chunk;
            b.Chunk = "holding";
            float half = Size * 0.5f;
            float ox = Origin.x;
            float oz = Origin.z;

            b.Box(floor, new Vector3(ox, -0.06f, oz), new Vector3(Size + Thickness * 2f, 0.12f, Size + Thickness * 2f), 2.4f);
            b.Box(ceiling, new Vector3(ox, Height + 0.06f, oz), new Vector3(Size + Thickness * 2f, 0.12f, Size + Thickness * 2f), 2f);
            b.AddCollider(ox - half - Thickness, ox + half + Thickness, Height, Height + 0.4f, oz - half - Thickness, oz + half + Thickness, "ceiling");

            float c = half + Thickness * 0.5f;
            b.Box(wall, new Vector3(ox, Height * 0.5f, oz + c), new Vector3(Size + Thickness * 2f, Height, Thickness), 2f);
            b.Box(wall, new Vector3(ox, Height * 0.5f, oz - c), new Vector3(Size + Thickness * 2f, Height, Thickness), 2f);
            b.Box(wall, new Vector3(ox + c, Height * 0.5f, oz), new Vector3(Thickness, Height, Size), 2f);
            b.Box(wall, new Vector3(ox - c, Height * 0.5f, oz), new Vector3(Thickness, Height, Size), 2f);
            b.AddCollider(ox - half - Thickness, ox + half + Thickness, 0f, Height, oz + half, oz + half + Thickness, "wall");
            b.AddCollider(ox - half - Thickness, ox + half + Thickness, 0f, Height, oz - half - Thickness, oz - half, "wall");
            b.AddCollider(ox + half, ox + half + Thickness, 0f, Height, oz - half, oz + half, "wall");
            b.AddCollider(ox - half - Thickness, ox - half, 0f, Height, oz - half, oz + half, "wall");

            // skirting and a picture rail so the box reads as a finished room
            foreach (float s in new[] { -1f, 1f })
            {
                b.Box(m.WoodDark, new Vector3(ox, 0.1f, oz + s * (half - 0.04f)), new Vector3(Size, 0.2f, 0.08f), 1f);
                b.Box(m.WoodDark, new Vector3(ox + s * (half - 0.04f), 0.1f, oz), new Vector3(0.08f, 0.2f, Size), 1f);
                b.Box(m.WoodDark, new Vector3(ox, 2.7f, oz + s * (half - 0.03f)), new Vector3(Size, 0.07f, 0.06f), 1f);
                b.Box(m.WoodDark, new Vector3(ox + s * (half - 0.03f), 2.7f, oz), new Vector3(0.06f, 0.07f, Size), 1f);
            }

            // a shut door in the north wall, a worn rug, a bench and a lantern
            b.Box(m.WoodWalnut, new Vector3(ox, 1.2f, oz + half - 0.06f), new Vector3(1.5f, 2.4f, 0.1f), 1.2f);
            b.Box(m.WoodDark, new Vector3(ox, 1.2f, oz + half - 0.1f), new Vector3(1.8f, 2.55f, 0.06f), 1.2f);
            b.Box(m.Brass, new Vector3(ox + 0.5f, 1.15f, oz + half - 0.13f), new Vector3(0.05f, 0.18f, 0.05f), 1f);
            Props.Rug(b, m.RugRed, ox, oz + 0.4f, 3.6f, 2.8f);
            Props.Bench(b, m, ox - 2.2f, oz + half - 0.6f, 0f, m.LeatherBrown);
            Props.Bench(b, m, ox + 2.2f, oz - half + 0.6f, Mathf.PI, m.LeatherBrown);
            Props.RoundTable(b, m, ox + 2.4f, oz + 2.4f, m.VelvetCream);
            Props.Candelabra(b, m, ox + 2.4f, 0.79f, oz + 2.4f, 0.6f);
            Props.Plant(b, m, ox - half + 0.8f, oz - half + 0.8f, 1f);

            GameObject lamp = new GameObject("Holding Room Lamp");
            lamp.transform.SetParent(b.Root, false);
            lamp.transform.position = new Vector3(ox, Height - 0.7f, oz);
            lamp.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = lampColor;
            light.intensity = 8f;
            light.range = 10f;
            light.spotAngle = 150f;
            light.innerSpotAngle = 70f;
            light.shadows = LightShadows.None;

            GameObject fill = new GameObject("Holding Room Fill");
            fill.transform.SetParent(b.Root, false);
            fill.transform.position = new Vector3(ox, 1.2f, oz);
            Light fillLight = fill.AddComponent<Light>();
            fillLight.type = LightType.Point;
            fillLight.color = lampColor;
            fillLight.intensity = 1.8f;
            fillLight.range = 7f;
            fillLight.shadows = LightShadows.None;

            Collision.Zones.Add(new Rect(ox - half + 0.02f, oz - half + 0.02f, Size - 0.04f, Size - 0.04f));
            b.Chunk = previous;
        }
    }
}
