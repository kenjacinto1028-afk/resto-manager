using System.Collections.Generic;
using UnityEngine;

namespace Cafe.Unity
{
    /// <summary>Written by tools/CharacterMaker/moves.py together with Cafe_Moves.fbx: do not edit by hand. step 9.1.</summary>
    public static class MoveTable
    {
        public const string File = "Art/Own/Moves/Cafe_Moves";

        /// <summary>How a thing sits in the hand: metres and Unity axes, from the bone ("" = from the character itself).</summary>
        public struct Grip { public string Bone; public Vector3 Pos; public Quaternion Rot; public Grip(string b, Vector3 p, Quaternion r) { Bone = b; Pos = p; Rot = r; } }

        /// <summary>Metres per second the feet of a grown-up cover when the clip plays at speed 1.</summary>
        public static readonly Dictionary<string, float> WalkSpeed = new Dictionary<string, float>
        {
            { "Walk_A", 1.1721f },
            { "Walk_B", 1.1163f },
            { "Walk_C", 1.1163f },
            { "Walk_Hurry", 2.2222f },
            { "Walk_Tray", 1.1721f },
            { "Walk_Bag", 1.1721f },
            { "Walk_Narrow", 1.1721f },
            { "Walk_Umbrella", 1.1721f },
            { "Walk_Food", 1.1721f },
            { "Walk_Leash", 1.1721f },
        };

        public static readonly Dictionary<string, Grip> Grips = new Dictionary<string, Grip>
        {
            { "Fork", new Grip("hand.r", new Vector3(-0f, 0.04f, 0f), new Quaternion(-0f, -0.9831f, -0f, 0.183f)) },
            { "Cup", new Grip("hand.r", new Vector3(-0.08f, 0.0526f, -0.0811f), new Quaternion(-0.4614f, -0.4614f, -0.5358f, 0.5358f)) },
            { "Jug", new Grip("hand.r", new Vector3(-0.016f, 0.0419f, -0.0099f), new Quaternion(-0.4614f, -0.4614f, -0.5358f, 0.5358f)) },
            { "Snack", new Grip("hand.r", new Vector3(-0.0259f, 0.0692f, -0.0504f), new Quaternion(-0.3449f, -0.3746f, -0.5257f, 0.6815f)) },
            { "Phone", new Grip("hand.r", new Vector3(-0.0014f, 0.0692f, -0.0615f), new Quaternion(-0.7182f, -0.0298f, -0.2186f, 0.66f)) },
            { "PhoneUp", new Grip("hand.r", new Vector3(0.0117f, 0.0873f, -0.0799f), new Quaternion(-0.223f, -0.5282f, -0.4166f, 0.7055f)) },
            { "Paper", new Grip("hand.r", new Vector3(-0.0752f, 0.1196f, -0.2082f), new Quaternion(-0.3907f, -0.4167f, -0.3534f, 0.7408f)) },
            { "Spatula", new Grip("hand.r", new Vector3(-0f, 0.04f, -0f), new Quaternion(0.0146f, -0.9682f, -0.0262f, 0.2485f)) },
            { "Ladle", new Grip("hand.r", new Vector3(0.0325f, 0.0333f, 0.0034f), new Quaternion(0.1393f, -0.8926f, 0.1873f, 0.3858f)) },
            { "Knife", new Grip("hand.r", new Vector3(0.0068f, 0.0425f, -0.0001f), new Quaternion(-0.0301f, 0.9041f, 0.0454f, 0.4239f)) },
            { "Basket", new Grip("hand.r", new Vector3(0.0085f, 0.0515f, -0.0344f), new Quaternion(-0.4697f, -0.4744f, -0.5735f, 0.4748f)) },
            { "Umbrella", new Grip("hand.r", new Vector3(-1.0077f, -0.1167f, 0.0913f), new Quaternion(-0.3426f, -0.3429f, -0.5501f, 0.68f)) },
            { "Tray", new Grip("", new Vector3(0f, 0.8f, 0.424f), new Quaternion(0f, 0f, 0f, 1f)) },
            { "Bag", new Grip("", new Vector3(0f, 0.536f, 0.36f), new Quaternion(0f, 0f, 0f, 1f)) },
            { "Guitar", new Grip("chest", new Vector3(0.08f, -0.1221f, 0.32f), new Quaternion(0f, 0f, -0.1564f, 0.9877f)) },
            { "Shamisen", new Grip("chest", new Vector3(0.08f, -0.1221f, 0.32f), new Quaternion(0f, 0f, -0.1564f, 0.9877f)) },
            { "Accordion", new Grip("chest", new Vector3(0f, -0.0485f, 0.352f), new Quaternion(0f, 0f, -0f, 1f)) },
            { "Notepad", new Grip("hand.l", new Vector3(0.0278f, 0.0879f, -0.0244f), new Quaternion(-0.8604f, -0.2991f, 0.0916f, 0.4023f)) },
            { "Clipboard", new Grip("hand.l", new Vector3(0.0482f, 0.1409f, -0.0151f), new Quaternion(-0.8341f, -0.466f, 0.0319f, 0.2935f)) },
        };

        /// <summary>From..to part (0..1) of a clip during which the thing is in the hand. Not listed = the whole clip.</summary>
        public static readonly Dictionary<string, Vector2> Held = new Dictionary<string, Vector2>
        {
            { "Sit_Drink", new Vector2(0.18f, 0.81f) },
            { "Walk_Food", new Vector2(0f, 1f) },
        };
    }
}
