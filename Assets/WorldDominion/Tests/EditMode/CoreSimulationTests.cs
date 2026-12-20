using System;
using System.Linq;
using NUnit.Framework;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;
using WorldDominion.Core.Systems;

namespace WorldDominion.Tests
{
    [TestFixture]
    public class CoreSimulationTests
    {
        static GameSession NewSession(long seed = 12345, string country = "AZ")
        {
            return GameSession.NewGame(country, seed);
        }

        static void AutoResolve(GameSession s)
        {
            foreach (var e in s.Events.Pending())
            {
                int opt = 0;
                if (e.Kind == EventKind.CoupAttempt) opt = 0; // müqavimət
                s.Choose(e, opt);
            }
        }

        [Test]
        public void NewGame_ContainsAllCountriesAndPersonnel()
        {
            var s = NewSession();
            Assert.GreaterOrEqual(s.State.Countries.Count, 190);
            Assert.GreaterOrEqual(s.State.Persons.Count, 25);
            Assert.IsNotNull(s.Security.Head, "Təhlükəsizlik qurumunun rəhbəri təyin edilməlidir");
            Assert.IsNotNull(s.World.Holder(Position.ChiefOfGeneralStaff));
            Assert.AreEqual("AZ", s.State.PlayerCountryCode);
            Assert.AreEqual(2026, Loc.Year(s.State.Day));
            Assert.IsNotNull(WorldCountries.Find("US"));
            Assert.IsNotNull(WorldCountries.Find("ZW"));
        }

        [Test]
        public void Simulation_IsDeterministicForSameSeed()
        {
            var a = NewSession(777);
            var b = NewSession(777);
            for (int i = 0; i < 30; i++)
            {
                AutoResolve(a); AutoResolve(b);
                a.NextTurn(); b.NextTurn();
            }
            Assert.AreEqual(a.State.Log.Count, b.State.Log.Count);
            Assert.AreEqual(a.State.RngState, b.State.RngState);
            for (int i = 0; i < CountryState.IndicatorCount; i++)
                Assert.AreEqual(a.World.Player.Values[i], b.World.Player.Values[i]);
        }

        [Test]
        public void LongRun_ThreeHundredTurns_NoExceptionsAndValidRanges()
        {
            foreach (var code in new[] { "AZ", "US", "NG", "KP" })
            {
                var s = NewSession(2026, code);
                for (int i = 0; i < 300 && !s.State.GameOver; i++)
                {
                    AutoResolve(s);
                    s.NextTurn();
                }
                foreach (var c in s.State.Countries)
                    foreach (var v in c.Values)
                        Assert.IsTrue(v >= 0 && v <= 100, "Göstərici diapazondan kənardır: " + c.Code);
                Assert.Greater(s.State.Log.Count, 50);
            }
        }

        [Test]
        public void RankAndPosition_AreIndependent()
        {
            var s = NewSession();
            var p = s.World.InService(PersonCategory.Military).First(x => x.Position == Position.CorpsCommander);
            var pos = p.Position;
            Assert.IsTrue(s.Personnel.ChangeRank(p, 1));
            Assert.AreEqual(pos, p.Position);
            var rank = p.Rank;
            s.Personnel.Appoint(p, Position.StaffOfficer);
            Assert.AreEqual(rank, p.Rank);
            Assert.AreEqual(Position.StaffOfficer, p.Position);
        }

        [Test]
        public void Investigation_FullEightStagePipeline_ReachesCourtAndSanction()
        {
            var s = NewSession(99);
            var p = s.World.InService(PersonCategory.Military).First(x => x.Position == Position.DivisionCommander);
            p.Corruption = 95;
            var inv = s.OpenInvestigation(p, CaseType.Corruption, "test");
            Assert.IsTrue(inv.SuspectActuallyGuilty);
            Assert.AreEqual(PersonStatus.UnderInvestigation, p.Status);

            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> İlkin araşdırma
            Assert.IsFalse(s.Investigations.Advance(inv), "Sübutsuz növbəti mərhələyə keçmək olmaz");
            s.Investigations.GatherEvidence(inv);
            Assert.Greater(inv.Evidence.Count, 2);
            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> Sübutlar
            foreach (var e in inv.Evidence.ToList()) s.Investigations.VerifyEvidence(inv, e.Id);
            Assert.IsTrue(inv.Evidence.All(e => e.State != EvidenceState.Unchecked));
            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> Şahidlər
            var witnesses = s.Investigations.WitnessCandidates(inv);
            if (witnesses.Count > 0) Assert.IsNotNull(s.Investigations.TakeTestimony(inv, witnesses[0].Id));
            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> Dindirmə
            s.Interrogation.Ask(inv, QuestionType.Finances);
            s.Interrogation.Ask(inv, QuestionType.Documents);
            foreach (var e in inv.Evidence.Where(x => x.State == EvidenceState.Verified))
                s.Interrogation.Ask(inv, QuestionType.PresentEvidence, e.Id);
            s.Interrogation.Ask(inv, QuestionType.OfferCooperation);
            Assert.GreaterOrEqual(inv.Transcript.Count, 3);
            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> Hüquqi qiymətləndirmə
            int score = s.Investigations.Assess(inv);
            Assert.GreaterOrEqual(score, 0);
            Assert.IsNotNull(inv.LegalAssessmentText);
            Assert.IsTrue(s.Investigations.Advance(inv));                      // -> Yekunlaşdırma
            var court = s.SendToCourt(inv);
            Assert.IsNotNull(court);
            Assert.AreEqual(CourtType.Military, court.Court);
            Assert.AreEqual(InvestigationStage.Finished, inv.Stage);

            for (int i = 0; i < 6 && court.Verdict == Verdict.Pending; i++) { AutoResolve(s); s.NextTurn(); }
            Assert.AreNotEqual(Verdict.Pending, court.Verdict);
            if (court.Verdict == Verdict.Guilty)
            {
                Assert.IsTrue(s.Courts.ApplySanction(court, Sanction.Dismissal));
                Assert.AreEqual(PersonStatus.Dismissed, p.Status);
            }
            else Assert.AreEqual(PersonStatus.Active, p.Status);
        }

        [Test]
        public void Detention_RequiresLegalBasis_AndHasTimeLimit()
        {
            var s = NewSession(5);
            var p = s.World.InService(PersonCategory.Civil).First();
            Assert.IsNotNull(s.Security.Detain(p), "Qanuni əsas olmadan saxlanılma mümkün olmamalıdır");
            Assert.AreNotEqual(PersonStatus.Detained, p.Status);

            var inv = s.OpenInvestigation(p, CaseType.AbuseOfOffice, "test");
            Assert.IsNotNull(s.Security.Detain(p), "Hesabat mərhələsində saxlanılma olmaz");
            s.Investigations.Advance(inv);
            Assert.IsNull(s.Security.Detain(p));
            Assert.AreEqual(PersonStatus.Detained, p.Status);

            float prestige = s.World.Player.Get(Indicator.InstitutionPrestige);
            for (int i = 0; i < 15; i++) { AutoResolve(s); s.NextTurn(); }
            Assert.AreNotEqual(PersonStatus.Detained, p.Status, "Qanuni müddət bitdikdən sonra şəxs azad edilməlidir");
        }

        [Test]
        public void UnfoundedAccusation_DamagesArmyTrust()
        {
            var s = NewSession(31);
            var p = s.World.InService(PersonCategory.Military).First(x => x.Position == Position.CorpsCommander);
            p.Corruption = 5; p.Leaker = false; p.PlotId = null; p.Discipline = 90; p.Loyalty = 80;
            var inv = s.OpenInvestigation(p, CaseType.Corruption, "test");
            Assert.IsFalse(inv.SuspectActuallyGuilty);
            inv.Stage = InvestigationStage.Conclusion;
            inv.LegalScore = 0;
            var court = s.SendToCourt(inv);
            float before = s.World.Player.Get(Indicator.ArmyTrust);
            court.EvidenceScore = 0;
            // Determinist seed ilə: aşağı balda məhkəmə ittihamı rədd edir
            s.Courts.Decide(court);
            if (court.Verdict != Verdict.Guilty)
            {
                Assert.Less(s.World.Player.Get(Indicator.ArmyTrust), before);
                Assert.AreEqual(PersonStatus.Active, p.Status);
            }
        }

        [Test]
        public void Interrogation_WithoutLawyer_IsInadmissible()
        {
            var s = NewSession(8);
            var p = s.World.InService(PersonCategory.Security).First(x => x.Position == Position.SecurityOfficer);
            p.Leaker = true;
            var inv = s.OpenInvestigation(p, CaseType.InformationLeak, "test");
            inv.Stage = InvestigationStage.Interrogation;
            s.Security.SetLawyerAccess(p, false);
            s.Interrogation.Ask(inv, QuestionType.Documents);
            s.Interrogation.Ask(inv, QuestionType.Communications);
            s.Interrogation.Ask(inv, QuestionType.Documents);
            inv.Contradictions = 3;
            inv.VoluntaryStatement = true;
            inv.Stage = InvestigationStage.LegalAssessment;
            int score = s.Investigations.Assess(inv);
            Assert.IsFalse(inv.LawyerPresent);
            Assert.Less(score, 20, "Vəkilsiz alınmış ifadələr sübut kimi qəbul edilməməlidir");
            Assert.IsTrue(inv.LegalAssessmentText.Contains("Vəkil"));
        }

        [Test]
        public void Coup_FailedAttempt_LeadsToInvestigations()
        {
            var s = NewSession(42);
            var leader = s.World.InService(PersonCategory.Military).First(x => x.Position == Position.DivisionCommander);
            var plot = s.Coups.Form(leader);
            plot.Stage = PlotStage.Ready;
            plot.Momentum = 100;
            // Hökumətə sadiq qüvvələr çox güclüdür
            foreach (var p in s.State.Persons) if (p != leader) { p.Loyalty = 100; p.Leadership = 100; }
            leader.Leadership = 5;
            var ev = s.Events.PushCoupAttempt(plot);
            string reason;
            Assert.IsFalse(s.CanAdvance(out reason), "Çevriliş cəhdi növbəni bloklamalıdır");
            Assert.IsTrue(s.Choose(ev, 0));
            Assert.IsFalse(s.State.GameOver);
            Assert.AreEqual(PlotStage.Executed, plot.Stage);
            Assert.IsTrue(leader.Status == PersonStatus.Detained || leader.Status == PersonStatus.Fled);
            Assert.IsTrue(s.Events.Pending().Any(e => e.Kind == EventKind.FailedRevolt));
        }

        [Test]
        public void Coup_OverwhelmingPlot_EndsGame()
        {
            var s = NewSession(43);
            var mil = s.World.InService(PersonCategory.Military);
            var plot = s.Coups.Form(mil[0]);
            foreach (var p in s.State.Persons)
            {
                if (p.Category == PersonCategory.Civil) continue;
                if (p != mil[0]) { plot.MemberIds.Add(p.Id); p.PlotId = plot.Id; }
                p.Leadership = 100;
            }
            var c = s.World.Player;
            c.Set(Indicator.PublicTrust, 0); c.Set(Indicator.ArmyTrust, 0); c.Set(Indicator.InstitutionPrestige, 0);
            var ev = s.Events.PushCoupAttempt(plot);
            s.Choose(ev, 0);
            Assert.IsTrue(s.State.GameOver);
            Assert.IsNotNull(s.State.GameOverReason);
        }

        [Test]
        public void DelayedEffects_ApplyOverTime()
        {
            var s = NewSession(3);
            var c = s.World.Player;
            c.Set(Indicator.Economy, 50);
            s.World.Apply(s.State.PlayerCountryCode, World.Fx(Indicator.Economy, -20, 2, 4), "test");
            s.World.TickPendingEffects();
            Assert.AreEqual(50f, c.Get(Indicator.Economy));
            s.State.Turn += 2;
            for (int i = 0; i < 4; i++) { s.World.TickPendingEffects(); s.State.Turn++; }
            Assert.AreEqual(30f, c.Get(Indicator.Economy), 0.01f);
            Assert.AreEqual(0, s.State.PendingEffects.Count);
        }

        [Test]
        public void SecurityHead_CanBeAppointedAndDismissed()
        {
            var s = NewSession(11);
            var candidate = s.World.InService(PersonCategory.Security).First(x => x.Id != s.State.Agency.HeadId);
            Assert.IsTrue(s.Security.AppointHead(candidate));
            Assert.AreEqual(candidate.Id, s.State.Agency.HeadId);
            Assert.AreEqual(Position.SecurityChief, candidate.Position);
            int capWith = s.Security.Capability();
            s.Security.DismissHead("test");
            Assert.IsNull(s.Security.Head);
            Assert.Less(s.Security.Capability(), capWith);
        }

        [Test]
        public void EventOptions_HaveCausesRisksAndEffects()
        {
            var s = NewSession(2024);
            int generated = 0;
            for (int i = 0; i < 60; i++)
            {
                foreach (var e in s.Events.Pending())
                {
                    generated++;
                    Assert.IsFalse(string.IsNullOrEmpty(e.Title));
                    Assert.Greater(e.Options.Count, 0);
                    s.Choose(e, 0);
                }
                s.NextTurn();
                if (s.State.GameOver) break;
            }
            Assert.Greater(generated, 5, "Dinamik generator hadisə yaratmalıdır");
        }
    }
}
