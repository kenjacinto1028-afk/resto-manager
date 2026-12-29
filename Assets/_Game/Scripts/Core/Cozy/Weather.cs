using System;

namespace Cafe.Core
{
    /// <summary>
    /// Today's rain (RULES §11). On a "Rain forecast" day it rains from 09:00 until 16:00-20:30. On other
    /// days (not heat waves) there is a 10% chance of a short shower some time between 11:00 and 16:30,
    /// lasting 60-140 game minutes. During the first 25 minutes of a shower people duck in for a bite.
    /// The plan (<see cref="Start"/>, <see cref="End"/>, <see cref="Shower"/>) is saved with the morning;
    /// the rest is live and recalculated while the day runs.
    /// </summary>
    public sealed class Weather
    {
        /// <summary>Game minute the rain starts (0 together with End = no rain today).</summary>
        public double Start { get; internal set; }
        /// <summary>Game minute the rain stops.</summary>
        public double End { get; internal set; }
        /// <summary>True for a passing shower (people duck in), false for a rain-forecast day.</summary>
        public bool Shower { get; internal set; }

        /// <summary>It is raining right now.</summary>
        public bool On { get; internal set; }
        /// <summary>Passersby duck in until this game minute (first 25 min of a shower that started while open).</summary>
        public double DuckUntil { get; internal set; }
        /// <summary>0..1 how hard it rains, easing in and out (for the view).</summary>
        public double Intensity { get; internal set; }

        public bool AnyRainToday { get { return End > Start; } }

        /// <summary>True in the first 25 minutes of a shower.</summary>
        public bool Ducking(double minute) { return On && minute < DuckUntil; }

        internal void Clear()
        {
            Start = End = 0;
            Shower = false;
            ResetLive();
        }

        internal void ResetLive()
        {
            On = false;
            DuckUntil = 0;
            Intensity = 0;
        }

        internal void CopyPlan(Weather other)
        {
            Start = other.Start;
            End = other.End;
            Shower = other.Shower;
            ResetLive();
        }

        /// <summary>
        /// Plan the rain for a day with this event (RULES §11). Uses its own dice so the main game is not disturbed.
        /// The shower chance depends on the season (step 1.2: spring 15%, summer 10%, autumn 20%, winter none). No showers on heat-wave or snow days.
        /// </summary>
        internal void Plan(EventDef ev, Rng rng, double showerChance = Balance.Weather.ShowerChance)
        {
            Clear();
            if (ev.Rain)
            {
                Start = Balance.Weather.ForecastStartMinute;
                End = rng.Range(Balance.Weather.ForecastEndMinHour, Balance.Weather.ForecastEndMaxHour) * 60.0;
            }
            else if (!ev.HeatWave && !ev.Snow && rng.Chance(showerChance))
            {
                Start = rng.Range(Balance.Weather.ShowerStartMinHour, Balance.Weather.ShowerStartMaxHour) * 60.0;
                End = Start + rng.Range(Balance.Weather.ShowerMinMinutes, Balance.Weather.ShowerMaxMinutes);
                Shower = true;
            }
        }

        /// <summary>Walkers multiplier from a shower: x1.7 while ducking in, x0.7 after (rain-forecast days use the event's x0.6 instead).</summary>
        public double WalkerMultiplier(double minute)
        {
            if (!On || !Shower) return 1.0;
            return minute < DuckUntil ? Balance.Weather.DuckWalkers : Balance.Weather.AfterDuckWalkers;
        }

        internal void Save(SaveState s)
        {
            s.Weather = AnyRainToday ? new WeatherSave { Start = Start, End = End, Shower = Shower } : null;
        }

        internal void Load(SaveState s)
        {
            Clear();
            if (s.Weather == null) return;
            double st = Math.Max(0, Math.Min(Balance.Time.MidnightMinute, s.Weather.Start));
            double en = Math.Max(st, Math.Min(Balance.Time.MidnightMinute, s.Weather.End));
            Start = st;
            End = en;
            Shower = s.Weather.Shower;
        }
    }
}
