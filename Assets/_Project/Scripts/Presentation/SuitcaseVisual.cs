using UnityEngine;

namespace LyokhaVR
{
    /// <summary>World-space briefcase assembled from the courtyard's shared trim and fabric.</summary>
    internal sealed class SuitcaseVisual
    {
        public const float Width = .86f;
        public const float Depth = .51f;
        public readonly Transform Root;
        public readonly Transform Lid;

        public SuitcaseVisual(Transform parent)
        {
            Root = Node("InventorySuitcase", parent, Vector3.zero);
            Lid = Node("HingedLid", Root, new Vector3(0, .047f, Depth * .5f));
            var tray = Node("LowerShell", Root, Vector3.zero);
            var cover = Node("UpperShell", Lid, Vector3.back * (Depth * .5f));

            Shell(tray, -.040f, .087f, .067f);
            Shell(cover, .027f, -.045f, .051f);
            Part(tray, "Lining", new Vector3(0, .009f, 0), new Vector3(.788f, .025f, .438f), "Fabric");
            Part(cover, "LidLining", new Vector3(0, -.002f, 0), new Vector3(.78f, .025f, .44f), "Fabric");
            Part(cover, "FlatPocket", new Vector3(0, -.023f, -.055f), new Vector3(.68f, .023f, .24f), "CaseOlive");
            Part(cover, "PocketSeam", new Vector3(0, -.038f, .065f), new Vector3(.65f, .009f, .012f), "Screw");
            Part(tray, "Handle", new Vector3(0, -.035f, -.312f), new Vector3(.20f, .041f, .042f), "Rubber");

            for (int side = -1; side <= 1; side += 2)
            {
                Part(tray, "HandleMount", new Vector3(side * .084f, -.033f, -.275f), new Vector3(.042f, .045f, .068f), "TerminalMetal");
                Part(tray, "Hinge", new Vector3(side * .27f, .039f, .26f), new Vector3(.102f, .05f, .034f), "Screw");
                Part(tray, "Latch", new Vector3(side * .26f, -.006f, -.263f), new Vector3(.062f, .059f, .029f), "Screw");
                Part(cover, "LidLatch", new Vector3(side * .26f, .019f, -.254f), new Vector3(.060f, .034f, .027f), "TerminalMetal");
            }
            TactileGeometry.Combine(tray);
            TactileGeometry.Combine(cover);

            var lamp = Node("CaseLight", Root, new Vector3(0, .43f, -.30f)).gameObject.AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 1.12f;
            lamp.intensity = .85f;
            lamp.color = new Color(1f, .89f, .71f);
            lamp.shadows = LightShadows.None;
            Root.gameObject.SetActive(false);
        }

        static void Shell(Transform parent, float floor, float rise, float rim)
        {
            Part(parent, "OuterShell", new Vector3(0, floor, 0), new Vector3(Width, .052f, Depth), "CaseOlive");
            float edge = floor + rise * .56f;
            for (int side = -1; side <= 1; side += 2)
            {
                Part(parent, "SideRail", new Vector3(side * .419f, edge, 0), new Vector3(.025f, rim, .494f), "Rubber");
                Part(parent, "EndRail", new Vector3(0, edge, side * .243f), new Vector3(.824f, rim, .028f), "Rubber");
                for (int end = -1; end <= 1; end += 2)
                    Part(parent, "CornerGuard", new Vector3(side * .410f, floor, end * .239f),
                        new Vector3(.062f, .072f, .056f), "TerminalMetal");
            }
        }

        internal static Transform Node(string name, Transform parent, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        internal static MeshRenderer Part(Transform parent, string name, Vector3 position, Vector3 size, string material)
            => TactileGeometry.Part(name, parent, position, size, material);
    }
}
