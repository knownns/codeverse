using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Systems;

namespace WorldDominion.Core.Simulation
{
    public class TurnReport
    {
        public int Turn;
        public int NewEvents;
        public int NewIntel;
        public int Verdicts;
        public List<string> Highlights = new List<string>();
    }

    /// <summary>
    /// Oyun sessiyası: yeni oyun, növbənin işlənməsi və UI üçün vahid giriş nöqtəsi.
    /// Bütün oyunçu əməliyyatları buradakı sistemlər vasitəsilə icra olunur.
    /// </summary>
    public class GameSession
    {
        public readonly World World;
        public readonly PersonnelSystem Personnel;
        public readonly SecuritySystem Security;
        public readonly InvestigationSystem Investigations;
        public readonly InterrogationSystem Interrogation;
        public readonly CourtSystem Courts;
        public readonly CoupSystem Coups;
        public readonly EventSystem Events;
        public readonly AISystem AI;

        public GameState State { get { return World.State; } }

        public GameSession(GameState state)
        {
            World = new World(state);
            Personnel = new PersonnelSystem(World);
            Security = new SecuritySystem(World);
            Investigations = new InvestigationSystem(World);
            Interrogation = new InterrogationSystem(World);
            Courts = new CourtSystem(World);
            Coups = new CoupSystem(World);
            Events = new EventSystem(World);
            AI = new AISystem(World);
        }

        public static GameSession NewGame(string countryCode, long seed)
        {
            var def = WorldCountries.Find(countryCode);
            if (def == null) throw new ArgumentException("Ölkə tapılmadı: " + countryCode);

            var state = new GameState
            {
                SessionId = seed.ToString("X"),
                PlayerCountryCode = countryCode,
                Turn = 0,
                Day = 0,
                RngState = seed == 0 ? 1 : seed
            };
            var session = new GameSession(state);
            var w = session.World;

            foreach (var d in WorldCountries.All)
            {
                var cs = new CountryState { Code = d.Code, LeaderName = NameGenerator.LeaderName(w.Rng, d.Code, d.Region) };
                float dev = d.Development, dem = d.Democracy;
                cs.Set(Indicator.Economy, 25 + dev * 0.6f + w.Rng.Range(-5f, 5f));
                cs.Set(Indicator.Stability, 40 + dev * 0.35f + w.Rng.Range(-8f, 8f));
                cs.Set(Indicator.PublicTrust, 35 + dev * 0.25f + dem * 0.1f + w.Rng.Range(-8f, 8f));
                cs.Set(Indicator.ArmyTrust, 50 + w.Rng.Range(-10f, 15f));
                cs.Set(Indicator.MilitaryLeadership, 55 + w.Rng.Range(-10f, 10f));
                cs.Set(Indicator.InstitutionPrestige, 25 + dev * 0.3f + dem * 0.25f + w.Rng.Range(-5f, 5f));
                cs.Set(Indicator.InternationalRelations, 35 + dem * 0.4f + w.Rng.Range(-5f, 5f));
                cs.Set(Indicator.GovernmentDurability, 50 + w.Rng.Range(-10f, 15f));
                state.Countries.Add(cs);
            }
            // Sandbox: oyunçunun ölkəsi stabil başlayır
            var pc = w.Player;
            pc.Set(Indicator.Stability, Math.Max(pc.Get(Indicator.Stability), 55));
            pc.Set(Indicator.ArmyTrust, Math.Max(pc.Get(Indicator.ArmyTrust), 55));
            pc.Set(Indicator.GovernmentDurability, Math.Max(pc.Get(Indicator.GovernmentDurability), 60));

            session.Personnel.GenerateFor(def);
            w.Log(LogCategory.System, "Yeni oyun", def.Name + " — Prezident və Ali Baş Komandan. Başlanğıc: " + Loc.Date(0));
            w.SyncRng();
            return session;
        }

        public bool CanAdvance(out string reason)
        {
            reason = null;
            if (State.GameOver) { reason = "Oyun bitib: " + State.GameOverReason; return false; }
            if (Events.HasBlockingEvent()) { reason = "Çevriliş cəhdinə cavab verilməlidir."; return false; }
            return true;
        }

        /// <summary>Bir həftəlik növbəni işləyir.</summary>
        public TurnReport NextTurn()
        {
            string reason;
            var report = new TurnReport();
            if (!CanAdvance(out reason)) { report.Highlights.Add(reason); return report; }

            State.Turn++;
            State.Day += 7;
            report.Turn = State.Turn;
            int eventsBefore = State.Events.Count, intelBefore = State.Intel.Count;

            World.TickPendingEffects();
            AI.TickPlayerIndicators();
            AI.TickPersons();
            AI.TickWorld();
            Security.Tick();

            // Yüksək etimadlı sui-qəsd məlumatları təcili hesabat kimi təqdim olunur
            for (int i = intelBefore; i < State.Intel.Count; i++)
            {
                var r = State.Intel[i];
                if (r.Topic == CaseType.CoupConspiracy && r.Confidence >= 55) Events.PushIntelAlert(r);
            }

            var ready = Coups.Tick();
            if (ready != null)
            {
                Events.PushCoupAttempt(ready);
                report.Highlights.Add("Hərbi çevriliş cəhdi!");
            }

            foreach (var c in Courts.Tick())
            {
                Events.PushCourtProcess(c);
                report.Verdicts++;
            }

            Events.ExpireOld();
            Events.Generate();

            var pc = World.Player;
            if (pc.Get(Indicator.GovernmentDurability) < 5 && pc.Get(Indicator.Stability) < 15 && !State.GameOver)
            {
                State.GameOver = true;
                State.GameOverReason = "Siyasi böhran nəticəsində hökumət istefa verməyə məcbur oldu.";
                World.Log(LogCategory.Event, "Hökumət istefası", State.GameOverReason);
            }

            report.NewEvents = State.Events.Count - eventsBefore;
            report.NewIntel = State.Intel.Count - intelBefore;
            World.SyncRng();
            return report;
        }

        // ------------------------------------------------------------ UI əməliyyatları

        public Investigation OpenInvestigation(Person p, CaseType t, string source)
        {
            var i = Investigations.Open(p, t, source);
            World.SyncRng();
            return i;
        }

        public CourtCase SendToCourt(Investigation inv)
        {
            var c = Investigations.SendToCourt(inv);
            if (c != null) Events.PushDisclosure(inv);
            World.SyncRng();
            return c;
        }

        public void CloseInvestigation(Investigation inv, string reason)
        {
            Investigations.Close(inv, reason);
            Events.PushDisclosure(inv);
            World.SyncRng();
        }

        public bool Choose(GameEvent e, int option)
        {
            bool ok = Events.Choose(e, option);
            World.SyncRng();
            return ok;
        }

        public string DateText { get { return Loc.Date(State.Day); } }
    }
}
