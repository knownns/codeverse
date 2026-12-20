using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;

namespace WorldDominion.Core.Simulation
{
    /// <summary>
    /// Sistemlərin paylaşdığı kontekst: vəziyyət, təsadüfi generator,
    /// ID yaradılması, jurnal, təsirlərin tətbiqi.
    /// </summary>
    public class World
    {
        public readonly GameState State;
        public readonly Rng Rng;

        public World(GameState state)
        {
            State = state;
            Rng = new Rng(state.RngState);
        }

        /// <summary>Generator vəziyyətini GameState-ə yazır (saxlamadan əvvəl).</summary>
        public void SyncRng() { State.RngState = Rng.State; }

        public string NewId(string prefix)
        {
            State.IdCounter++;
            return prefix + State.IdCounter.ToString("X5");
        }

        public int Year { get { return Loc.Year(State.Day); } }

        public CountryState Player { get { return Country(State.PlayerCountryCode); } }

        public CountryDefinition PlayerDef { get { return WorldCountries.Find(State.PlayerCountryCode); } }

        public CountryState Country(string code)
        {
            var list = State.Countries;
            for (int i = 0; i < list.Count; i++) if (list[i].Code == code) return list[i];
            return null;
        }

        public Person Person(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var list = State.Persons;
            for (int i = 0; i < list.Count; i++) if (list[i].Id == id) return list[i];
            return null;
        }

        public Investigation Investigation(string id)
        {
            foreach (var x in State.Investigations) if (x.Id == id) return x;
            return null;
        }

        public CourtCase Court(string id)
        {
            foreach (var x in State.CourtCases) if (x.Id == id) return x;
            return null;
        }

        public CoupPlot Plot(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var x in State.Plots) if (x.Id == id) return x;
            return null;
        }

        public GameEvent Event(string id)
        {
            foreach (var x in State.Events) if (x.Id == id) return x;
            return null;
        }

        public Person Holder(Position p)
        {
            foreach (var x in State.Persons) if (x.Position == p && x.IsInService) return x;
            return null;
        }

        public List<Person> InService(PersonCategory? category = null)
        {
            var r = new List<Person>();
            foreach (var x in State.Persons)
                if (x.IsInService && (category == null || x.Category == category.Value)) r.Add(x);
            return r;
        }

        public string NameOf(string personId)
        {
            var p = Person(personId);
            return p == null ? "naməlum şəxs" : p.FullName;
        }

        public string TitleOf(Person p)
        {
            if (p == null) return "";
            string s = p.Rank != Rank.None ? Loc.Name(p.Rank) + " " : "";
            return s + p.FullName;
        }

        // --------------------------------------------------------------- jurnal

        public void Log(LogCategory cat, string title, string text, string countryCode = null)
        {
            State.Log.Add(new LogEntry
            {
                Day = State.Day,
                Category = cat,
                Title = title,
                Text = text,
                CountryCode = countryCode ?? State.PlayerCountryCode
            });
            // Android yaddaşı üçün jurnalın ölçüsünü məhdudlaşdır
            if (State.Log.Count > 1500) State.Log.RemoveRange(0, State.Log.Count - 1500);
        }

        public void AddService(Person p, string text)
        {
            p.Service.Add(new ServiceEntry(State.Day, text));
        }

        // --------------------------------------------------------------- təsirlər

        public void Apply(string countryCode, Indicator i, float delta, string source)
        {
            var c = Country(countryCode);
            if (c == null) return;
            c.Add(i, delta);
        }

        public void ApplyPlayer(Indicator i, float delta) { Apply(State.PlayerCountryCode, i, delta, null); }

        /// <summary>
        /// Təsiri tətbiq edir: gecikməsiz və tək növbəlik olanlar dərhal,
        /// qalanları uzunmüddətli növbəyə əlavə olunur.
        /// </summary>
        public void Apply(string countryCode, Effect e, string source)
        {
            int duration = Math.Max(1, e.Duration);
            if (e.DelayTurns <= 0 && duration == 1)
            {
                Apply(countryCode, e.Indicator, e.Delta, source);
                return;
            }
            State.PendingEffects.Add(new PendingEffect
            {
                CountryCode = countryCode,
                Indicator = e.Indicator,
                DeltaPerTurn = e.Delta / duration,
                StartTurn = State.Turn + Math.Max(0, e.DelayTurns),
                TurnsLeft = duration,
                Source = source
            });
        }

        public void ApplyAll(IList<Effect> effects, string source)
        {
            foreach (var e in effects) Apply(State.PlayerCountryCode, e, source);
        }

        public void TickPendingEffects()
        {
            var list = State.PendingEffects;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                var pe = list[i];
                if (pe.StartTurn > State.Turn) continue;
                Apply(pe.CountryCode, pe.Indicator, pe.DeltaPerTurn, pe.Source);
                pe.TurnsLeft--;
                if (pe.TurnsLeft <= 0) list.RemoveAt(i);
            }
        }

        public void Record(string command, string a1 = null, string a2 = null, int value = 0)
        {
            State.Commands.Add(new CommandRecord { Turn = State.Turn, Command = command, Arg1 = a1, Arg2 = a2, Value = value });
            if (State.Commands.Count > 3000) State.Commands.RemoveRange(0, State.Commands.Count - 3000);
        }

        public static Effect Fx(Indicator i, float delta, int delay = 0, int duration = 1)
        {
            return new Effect { Indicator = i, Delta = delta, DelayTurns = delay, Duration = duration };
        }

        public static int Clamp(int v) { return Math.Max(0, Math.Min(100, v)); }
    }
}
