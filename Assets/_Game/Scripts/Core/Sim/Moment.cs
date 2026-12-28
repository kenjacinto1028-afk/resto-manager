using System;
using System.Collections.Generic;

namespace Cafe.Core
{
    /// <summary>One choice in a manager moment.</summary>
    public sealed class MomentOption
    {
        public string Label;
        public string Detail;
        /// <summary>Null when the choice can be picked, otherwise a short reason why not.</summary>
        public string DisabledReason;
    }

    /// <summary>
    /// A small choice that pauses the game (RULES §15 "Manager moments"): for example Marco stopping by.
    /// The Unity side shows <see cref="Title"/>, <see cref="Text"/> and the options, and calls
    /// <see cref="Simulation.ChooseMoment"/> with the index the player picked.
    /// </summary>
    public sealed class Moment
    {
        public string Id;
        public string Title;
        public string Text;
        /// <summary>Who the moment is about (a staff id, a guest name or a regular id), if anyone.</summary>
        public string Subject;
        public readonly List<MomentOption> Options = new List<MomentOption>();
    }

    public static class MomentIds
    {
        public const string RivalVisit = "rival_visit";
        public const string StaffLate = "late";
        public const string Complaint = "complaint";
        public const string Butcher = "butcher";
        public const string Musician = "busker";
        public const string Sweep = "sweep";
        public const string Idea = "wish";
        public const string TrickOrTreat = "trick_or_treat";   // step 1.2: Harvest & Halloween
        public const string Gifts = "holiday_gifts";           // step 1.2: Winter holidays
        public const string BadBatch = "bad_batch";            // step 2.3: a delivery line looks off (morning, before the first guest)
        // step 4.5: random ones (from Chapter 4)
        public const string Raise = "raise", Influencer = "influencer", Noise = "noise", LostWallet = "lost_wallet", Charity = "charity";
        public const string FilmCrew = "film_crew", TourGroup = "tour_group", SickStaff = "sick_staff", Birthday = "birthday", SupplierSample = "supplier_sample";
        public const string RegularNews = "regular_news", Umbrellas = "umbrellas", StreetCat = "street_cat", OfficeOrder = "office_order", InspectorTip = "inspector_tip";
        // step 4.5: tied to an event (the first moment slot)
        public const string RoadSign = "road_sign", Generator = "generator", LionDance = "lion_dance";
    }
}
