using UnityEngine;

namespace ChromaHide
{
    public struct CamoResult
    {
        public float Match;
        public float Score;
        public int Visible;
        public float Coverage;
        public float PoseFactor;
    }

    public class Camouflage
    {
        public static float PoseFactor(PoseName pose)
        {
            switch (pose)
            {
                case PoseName.Stand: return 0.8f;
                case PoseName.Crouch: return 0.9f;
                case PoseName.Curl: return 0.97f;
                case PoseName.Lie: return 0.97f;
                case PoseName.Sit: return 0.9f;
                default: return 0.8f;
            }
        }

        public CamoResult Evaluate(Character character, PaintSystem paint, Vector3 eye, WorldQuery query)
        {
            PoseName pose = character.GetPose();
            float poseFactor = PoseFactor(pose);
            var points = character.GetSamplePoints();
            float sum = 0f;
            int count = 0;

            foreach (CamoSample sample in points)
            {
                Vector3 dir = sample.World - eye;
                float dist = dir.magnitude;
                if (dist < 0.2f) continue;
                dir /= dist;
                if (query.Blocked(eye, sample.World, 0.12f)) continue;

                Vector3 bgOrigin = sample.World + dir * 0.03f;
                Color bgColor = query.SampleSurface(bgOrigin, dir, 18f, new Color(0.04f, 0.04f, 0.04f));
                Color paintColor = paint.SamplePart(sample.Part, sample.U, sample.V);
                float dE = MathX.LabDistance(paintColor, bgColor);
                float match = 1f - Mathf.Min(1f, dE / 62f);
                sum += match;
                count++;
            }

            float coverage = Mathf.Min(1f, count / Mathf.Max(1f, points.Count));
            if (count < 2)
            {
                return new CamoResult { Match = 1f, Score = 1f, Visible = count, Coverage = coverage, PoseFactor = poseFactor };
            }
            float m = sum / count;
            return new CamoResult { Match = m, Score = m * poseFactor, Visible = count, Coverage = coverage, PoseFactor = poseFactor };
        }
    }
}
