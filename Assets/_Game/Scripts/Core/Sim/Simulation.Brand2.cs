namespace Cafe.Core
{
    /// <summary>
    /// Step 6.10: your own brand: name, logo and colours. Free, any time, looks only: no money, guests or dice.
    /// Not to be mixed up with SetBrand in Simulation.Franchise.cs, which is the franchise MENU and costs quality when it changes.
    /// </summary>
    public sealed partial class Simulation
    {
        public BrandState Brand { get { return State.Brand; } }

        /// <summary>The name of your business, or "Your place" while it has none.</summary>
        public string BrandName { get { return State.Brand.Set ? State.Brand.Name : "Your place"; } }

        /// <summary>Why this draft cannot be used, or null.</summary>
        public string BrandBlockReason(BrandState draft)
        {
            if (draft == null || BrandCatalog.CleanName(draft.Name).Length == 0) return "Give it a name first.";
            return null;
        }

        /// <summary>Put a draft in use everywhere. The draft itself is not changed or kept.</summary>
        public bool UseBrand(BrandState draft)
        {
            if (BrandBlockReason(draft) != null) return false;
            BrandState b = draft.Copy();
            b.Clean();
            State.Brand.TakeFrom(b);
            return true;
        }

        /// <summary>Show the brand at a place (BrandCatalog.Places) or bring back what was there. False when nothing changed.</summary>
        public bool SetBrandUse(string place, bool on)
        {
            if (!State.Brand.Set || System.Array.IndexOf(BrandCatalog.Places, place) < 0) return false;
            return on ? State.Brand.Off.Remove(place) : State.Brand.Off.Add(place);
        }
    }
}
