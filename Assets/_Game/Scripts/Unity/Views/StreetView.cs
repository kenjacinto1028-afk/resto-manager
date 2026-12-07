using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>
    /// Builds the static scenery: grass, the lot the stand stands on, the sidewalk the guests walk
    /// along, the road, a few houses in the background and lamp posts. Pure decoration, made from
    /// coloured boxes by <see cref="PlaceholderFactory"/>. Positions use the same metres as the
    /// game brain (x east, z south; the sidewalk runs along x at z 4.6 to 8).
    /// When the real scene (<see cref="SceneDressing"/>) is loaded it already contains all of this, so
    /// nothing is built here; the boxes are only the fallback.
    /// </summary>
    public sealed class StreetView : MonoBehaviour
    {
        public void Build(SceneDressing dressing)
        {
            if (dressing != null && dressing.Loaded) return;   // ground, road, houses, lamps all come from the dressing
            BuildPlaceholder();
        }

        private void BuildPlaceholder()
        {
            Transform root = transform;
            PlaceholderFactory.Ground("Ground", root, new Vector3(0f, 0f, 0f), 160f, 120f, new Color(0.47f, 0.66f, 0.35f));
            PlaceholderFactory.Box("Lot floor", root, new Vector3(1.75f, 0.025f, 1.5f), new Vector3(12.5f, 0.05f, 6.4f), new Color(0.72f, 0.60f, 0.42f));
            PlaceholderFactory.Box("Sidewalk", root, new Vector3(0f, 0.03f, 6.3f), new Vector3(60f, 0.06f, 3.4f), new Color(0.80f, 0.80f, 0.78f));
            PlaceholderFactory.Box("Curb", root, new Vector3(0f, 0.05f, 8.1f), new Vector3(60f, 0.10f, 0.2f), new Color(0.65f, 0.65f, 0.63f));
            PlaceholderFactory.Box("Road", root, new Vector3(0f, 0.02f, 11.6f), new Vector3(60f, 0.04f, 6.6f), new Color(0.24f, 0.25f, 0.27f));
            for (int i = -6; i <= 6; i++)
            {
                PlaceholderFactory.Box("Road line " + i, root, new Vector3(i * 4.5f, 0.045f, 11.6f), new Vector3(2.0f, 0.02f, 0.18f), new Color(0.92f, 0.88f, 0.55f));
            }
            PlaceholderFactory.Box("Far sidewalk", root, new Vector3(0f, 0.03f, 16.2f), new Vector3(60f, 0.06f, 2.4f), new Color(0.80f, 0.80f, 0.78f));

            // houses behind the stand
            Color[] walls = { new Color(0.86f, 0.74f, 0.62f), new Color(0.72f, 0.78f, 0.86f), new Color(0.88f, 0.82f, 0.66f), new Color(0.78f, 0.66f, 0.66f) };
            for (int i = 0; i < 6; i++)
            {
                float x = -15f + i * 6.5f;
                float h = 3.5f + (i % 3) * 1.4f;
                PlaceholderFactory.Box("House " + i, root, new Vector3(x, h * 0.5f, -7f), new Vector3(5.2f, h, 4f), walls[i % walls.Length]);
                PlaceholderFactory.Box("Roof " + i, root, new Vector3(x, h + 0.2f, -7f), new Vector3(5.6f, 0.4f, 4.4f), new Color(0.55f, 0.30f, 0.26f));
            }

            // lamp posts along the sidewalk
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 8f + 4f;
                PlaceholderFactory.Cylinder("Lamp post " + i, root, new Vector3(x, 1.6f, 7.9f), 0.06f, 3.2f, new Color(0.2f, 0.2f, 0.22f));
                PlaceholderFactory.Box("Lamp " + i, root, new Vector3(x, 3.25f, 7.9f), new Vector3(0.3f, 0.2f, 0.3f), new Color(1.0f, 0.93f, 0.7f));
            }
        }
    }
}
