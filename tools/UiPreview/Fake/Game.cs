// Thin stand-ins for the 3D side of the game (cameras, views, sound, shop, photo mode): only what the UI calls.
using System;
using System.Collections.Generic;
using UnityEngine;
using Cafe.Core;

namespace Cafe.Unity
{
    public sealed class DebugHud : MonoBehaviour { public void ClosePanel() { } }
    public class StandView : MonoBehaviour { }

    public sealed class IsoCameraRig : MonoBehaviour
    {
        public bool Following { get; private set; }
        public void Follow(Func<Vector3?> where) { Following = true; }
        public void StopFollow() { Following = false; }
        public void BeginCinema() { }
        public void Cinema(Vector3 target, float yaw, float pitch, float zoom) { }
        public void EndCinema() { }
        public void LookAway(Vector3 area, Vector3 target, float zoom) { }
        public void LookHome() { }
    }

    /// <summary>Step 10.1: the start menu's camera; the preview has no 3D picture.</summary>
    public sealed class MenuCamera
    {
        public const float CurtainLead = 0.7f;
        public bool Closing { get { return false; } }
        public bool Over { get { return false; } }
        public void Restart() { }
        public void Next() { }
        public void CutShort() { }
        public void Step(float dt) { }
        public void Apply(IsoCameraRig rig) { }
    }

    public sealed class GuestView : MonoBehaviour
    {
        public static GuestView Instance { get { return null; } }
        public bool TryGetPosition(int id, out Vector3 pos) { pos = default; return false; }
        public static Vector3 Over(Guest g, float height) { return new Vector3((float)g.Pos.X, height, (float)g.Pos.Z); }
    }

    public static class OutfitArt
    {
        public static readonly string[] Patterns = { "stripes", "pinstripes", "dots", "gingham", "plaid", "flowers", "hearts", "zigzag" };
    }

    public sealed class StreetPeople : MonoBehaviour
    {
        public static StreetPeople Instance { get { return null; } }
        public string At(Vector2 gui) { return null; }
    }

    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; } = new AudioDirector();
        public float Master { get; set; } = 0.8f;
        public float MusicVolume { get; set; } = 0.5f;
        public float AmbienceVolume { get; set; } = 0.6f;
        public float EffectsVolume { get; set; } = 0.7f;
        public bool Muted { get; private set; }
        public void ToggleMute() { Muted = !Muted; }
        public void Play(string sfx, float vol = 1f) { }
    }

    public static class ViewToggles
    {
        public static bool RoofOn { get; private set; } = true;
        public static bool WallsOn { get; private set; } = true;
        public static void ToggleRoof() { RoofOn = !RoofOn; }
        public static void ToggleWalls() { WallsOn = !WallsOn; }
    }

    public static class TruckSceneView
    {
        public static bool Watching { get; private set; }
        public static void ToggleWatch() { Watching = !Watching; }
    }

    public static class HeatMapView
    {
        public static bool On { get; private set; }
        public static void Toggle() { On = !On; }
        public static Color Ramp(float share)
        {
            var blue = new Color(0.30f, 0.55f, 0.90f); var yellow = new Color(0.98f, 0.82f, 0.25f); var red = new Color(0.90f, 0.27f, 0.22f);
            return share < 0.5f ? Color.Lerp(blue, yellow, share / 0.5f) : Color.Lerp(yellow, red, (share - 0.5f) / 0.5f);
        }
    }

    public static class FurnitureView
    {
        public static Color Swatch(FurnitureDef d, int colour)
        {
            string name = d != null && colour >= 0 && colour < d.Colors ? d.ColorNames[colour] : "Natural";
            switch (name)
            {
                case "White": return new Color(0.95f, 0.96f, 0.97f);
                case "Teal": return new Color(0.50f, 0.82f, 0.77f);
                case "Warm": return new Color(1.00f, 0.85f, 0.54f);
                case "Pastel": return new Color(0.97f, 0.75f, 0.85f);
                case "Cream": return new Color(1.00f, 0.94f, 0.80f);
                case "Coral": return new Color(0.96f, 0.59f, 0.49f);
                case "Terracotta": return new Color(0.80f, 0.46f, 0.32f);
                default: return new Color(0.72f, 0.56f, 0.40f);   // close to the style colours
            }
        }
    }

    public static class StyleView
    {
        public static string TryingId { get; private set; }
        public static string TryingText { get { return TryingId == null ? "" : "Trying on " + TryingId; } }
        public static void Try(string id, int colour, string crew, string tab) { TryingId = id; }
        public static void StopTry() { TryingId = null; }
        public static StylePick UniformFor(string crew) { return new StylePick(StyleCatalog.Classic, 0); }
    }

    public sealed class PhotoMode
    {
        public static PhotoMode Instance { get; } = new PhotoMode();
        public static bool Active { get { return false; } }
        public bool CanEnter { get { return true; } }
        public int FilterIndex { get; private set; }
        public void SetFilter(int i) { FilterIndex = i; }
        public void Enter() { }
        public void Exit() { }
        public void TakePhoto() { }
    }

    public static class PhotoFilters
    {
        public static readonly string[] Ids = { "none", "warm", "film", "bw", "polaroid" };
        public static readonly string[] Names = { "None", "Warm", "Film", "Black & white", "Polaroid frame" };
        public static string NameOf(string id) { int i = Array.IndexOf(Ids, id); return Names[i < 0 ? 0 : i]; }
    }

    public static class PhotoStore
    {
        public static bool Exists(string file) { return true; }
        public static Texture2D Thumb(string file) { return null; }
        public static Texture2D Big(string file) { return null; }
        public static void Delete(string file) { }
        public static void Forget(string file) { }
    }

    /// <summary>The Shop with nothing in hand and nothing selected.</summary>
    public sealed class ShopMode
    {
        public static ShopMode Instance { get; } = new ShopMode();
        public static bool Active { get; set; }
        public bool CanEnter { get { return true; } }
        public string Hint = "Pick a card, then click the floor. T turns, right click or Esc lets go.";
        public bool HintBad, BuildOpen, Several, CursorOnGround;
        public FloorTool? Tool;
        public WallTool? WallToolInHand;
        public FloorPreview Preview;
        public WallPreview WallsPreview;
        public bool HasTool { get { return Tool != null || WallToolInHand != null; } }
        public FurnitureDef HoldDef;
        public bool Holding { get { return HoldDef != null; } }
        public bool Moving;
        public int SelectedUid { get { return Selected.Count == 1 ? Selected[0] : 0; } }
        public IList<int> Selected { get; } = new List<int>();
        public string PickedUpgrade;
        public bool PendingWarn;
        public int PlanIndex = -1;
        public LayoutPlan Plan;
        public void Enter() { Active = true; }
        public void EnterBuild() { Active = true; }
        public void Exit() { Active = false; }
        public void Toggle() { Active = !Active; }
        public void TryExit()
        {
            if (UiRoot.Instance.Sim.ShopPending > 0) PendingWarn = true; else Exit();
        }
        public void CancelHold() { HoldDef = null; }
        // the preview has no mouse: picking a card buys one at the first free spot, so the bar can be seen
        public void BeginPlace(FurnitureDef d, int colour)
        {
            HoldDef = d;
            Simulation sim = UiRoot.Instance.Sim;
            if (!sim.InShop && !sim.EnterShop()) return;
            for (double x = -8; x <= 12; x += 0.5)
                for (double z = -8; z <= 8; z += 0.5)
                    if (sim.Place(d.Id, x, z, 0) != 0) { HoldDef = null; return; }
        }
        public void BeginMove(int uid) { Moving = true; }
        public void BeginGroupMove() { }
        public void BeginCopy() { }
        public void Select(int uid) { Selected.Clear(); if (uid != 0) Selected.Add(uid); }
        public int Stamp(Simulation sim) { return 0; }
        public void ShowPlan(int i) { PlanIndex = i; }
        public void ClosePlan() { PlanIndex = -1; Plan = null; }
        public void ConfirmPlan() { }
        public void PickTool(FloorTool? t) { Tool = t; }
        public void PickWallTool(WallTool? t) { WallToolInHand = t; }
        public void DoUndo() { }
        public void DoRedo() { }
        public void DoTurn(int uid) { }
        public void DoNextColour(int uid) { }
        public void DoSellSelected() { }
        public bool ScreenAbove(double x, double z, out Vector2 gui) { gui = default; return false; }
    }
}

// Only so that the real StyleLooks.cs and CharacterLooks.cs compile.
namespace Cafe.Unity
{
    public sealed class CharacterRig : MonoBehaviour
    {
        public string Model, Current;
        public void SetLook(CharacterLook l) { }
        public static CharacterRig Create(string name, Transform parent, CharacterLook look) { return null; }
        public void Play(string anim, bool loop, float fade) { }
        public void TakeOver(CharacterRig old) { }
    }
}
