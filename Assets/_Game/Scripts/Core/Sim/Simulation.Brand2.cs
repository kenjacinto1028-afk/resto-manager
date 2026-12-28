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
            KeepBrand();
            return true;
        }

        /// <summary>Show the brand at a place (BrandCatalog.Places) or bring back what was there. False when nothing changed.</summary>
        public bool SetBrandUse(string place, bool on)
        {
            if (!State.Brand.Set || System.Array.IndexOf(BrandCatalog.Places, place) < 0) return false;
            if (!(on ? State.Brand.Off.Remove(place) : State.Brand.Off.Add(place))) return false;
            KeepBrand();
            return true;
        }

        /// <summary>The "Give your place a name" card: from the second day, not in Challenges, until it is opened or closed or a brand is made.</summary>
        public bool BrandInviteOpen { get { return !State.Brand.Set && !State.BrandInviteClosed && !Mode.IsChallenge && State.DaysPlayed >= 2; } }

        /// <summary>The player opened or closed the invitation: it does not come back.</summary>
        public void CloseBrandInvite()
        {
            if (!BrandInviteOpen) return;
            State.BrandInviteClosed = true;
            KeepBrand();
        }

        /// <summary>Put an item on where the brand shows: the brand gives way there, and says so.</summary>
        private void BrandGivesWay(string place, string what)
        {
            if (!State.Brand.Shows(place)) return;
            State.Brand.Off.Add(place);
            Events.RaiseNotice(what + " instead of your brand.");
        }

        /// <summary>The brand is free and can change at any time, so this morning's save takes it too.</summary>
        private void KeepBrand()
        {
            if (MorningSnapshot == null) return;
            MorningSnapshot.Brand = State.Brand.Write();
            MorningSnapshot.BrandInviteClosed = State.BrandInviteClosed && !State.Brand.Set;
        }
    }
}
