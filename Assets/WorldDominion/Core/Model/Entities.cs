using System;
using System.Collections.Generic;

namespace WorldDominion.Core.Model
{
    [Serializable]
    public class ServiceEntry
    {
        public int Day;
        public string Text;
        public ServiceEntry() { }
        public ServiceEntry(int day, string text) { Day = day; Text = text; }
    }

    [Serializable]
    public class Relation
    {
        public string OtherId;
        public int Value; // -100..100
        public Relation() { }
        public Relation(string otherId, int value) { OtherId = otherId; Value = value; }
    }

    [Serializable]
    public class Person
    {
        public string Id;
        public string FirstName;
        public string LastName;
        public string Citizenship;
        public string CountryCode;
        public int BirthYear;
        public int PortraitSeed;
        public PersonCategory Category;
        public Rank Rank;
        public Position Position;
        public PersonStatus Status;

        // Xarakter (0-100)
        public int Loyalty;
        public int Ambition;
        public int Leadership;
        public int Experience;
        public int Discipline;
        public int Reliability;

        // Gizli vəziyyət (oyunçu birbaşa görmür)
        public int Corruption;
        public bool Leaker;
        public string PlotId;

        // Təhlükəsizlik qurumunun qiymətləndirməsi (oyunçu görür)
        public int Suspicion;
        public int DetainedSinceDay = -1;
        public bool LawyerAccess = true;

        public List<ServiceEntry> Service = new List<ServiceEntry>();
        public List<string> Awards = new List<string>();
        public List<ServiceEntry> Warnings = new List<ServiceEntry>();
        public List<string> InvestigationIds = new List<string>();
        public List<Relation> Relations = new List<Relation>();

        public string FullName { get { return FirstName + " " + LastName; } }

        public int Age(int currentYear) { return currentYear - BirthYear; }

        public bool IsInService
        {
            get
            {
                return Status == PersonStatus.Active || Status == PersonStatus.UnderInvestigation;
            }
        }

        public int GetRelation(string otherId)
        {
            for (int i = 0; i < Relations.Count; i++)
                if (Relations[i].OtherId == otherId) return Relations[i].Value;
            return 0;
        }

        public void SetRelation(string otherId, int value)
        {
            value = Math.Max(-100, Math.Min(100, value));
            for (int i = 0; i < Relations.Count; i++)
            {
                if (Relations[i].OtherId == otherId) { Relations[i].Value = value; return; }
            }
            Relations.Add(new Relation(otherId, value));
        }
    }

    [Serializable]
    public class SecurityAgency
    {
        public string Name = "Dövlət Təhlükəsizlik Xidməti";
        public string HeadId;
        public int Budget = 50; // 0-100
        public AgencyFocus Focus = AgencyFocus.Balanced;
        public int OperationsCompleted;
        public int LeaksPrevented;
        public int CorruptionCasesOpened;
    }

    [Serializable]
    public class IntelReport
    {
        public string Id;
        public int Day;
        public string PersonId;
        public CaseType Topic;
        public int Confidence; // 0-100
        public string Text;
        public bool Actioned;
    }

    [Serializable]
    public class Evidence
    {
        public string Id;
        public EvidenceTopic Topic;
        public string Description;
        public bool PointsToGuilt;   // gizli: həqiqətə uyğundurmu
        public int Weight;           // 1-30
        public EvidenceState State;
        public bool PresentedInInterrogation;
    }

    [Serializable]
    public class Testimony
    {
        public string WitnessId;
        public string Text;
        public int Credibility; // 0-100
        public bool Incriminating;
        public int Day;
    }

    [Serializable]
    public class Claim
    {
        public EvidenceTopic Topic;
        public bool Truthful;
        public string Text;
    }

    [Serializable]
    public class InterrogationLine
    {
        public QuestionType Question;
        public string QuestionText;
        public string Answer;
        public bool Contradiction;
        public string EvidenceId;
    }

    [Serializable]
    public class Investigation
    {
        public string Id;
        public string SuspectId;
        public CaseType Type;
        public InvestigationStage Stage;
        public InvestigationOutcome Outcome;
        public int OpenedDay;
        public int ClosedDay = -1;
        public string Source;
        public bool SuspectActuallyGuilty;   // açılış anında həqiqət (gizli)
        public bool LawyerPresent = true;
        public bool VoluntaryStatement;
        public bool SuspectSilent;
        public int Contradictions;
        public int LegalScore = -1;          // hüquqi qiymətləndirmədən sonra
        public string LegalAssessmentText;
        public string CourtCaseId;
        public bool Published;
        public List<Evidence> Evidence = new List<Evidence>();
        public List<Testimony> Testimonies = new List<Testimony>();
        public List<Claim> Claims = new List<Claim>();
        public List<InterrogationLine> Transcript = new List<InterrogationLine>();
        public List<string> InterviewedWitnessIds = new List<string>();
    }

    [Serializable]
    public class CourtCase
    {
        public string Id;
        public string InvestigationId;
        public string DefendantId;
        public CourtType Court;
        public CaseType Charge;
        public Verdict Verdict;
        public Sanction Sanction;
        public int FiledDay;
        public int HearingDay;
        public int DecidedDay = -1;
        public int EvidenceScore;
        public string Summary;
    }

    [Serializable]
    public class CoupPlot
    {
        public string Id;
        public string LeaderId;
        public List<string> MemberIds = new List<string>();
        public PlotStage Stage;
        public int FormedDay;
        public int Secrecy = 70;   // 0-100
        public int Momentum;       // 0-100
    }

    [Serializable]
    public class Effect
    {
        public Indicator Indicator;
        public float Delta;
        public int DelayTurns;   // 0 = dərhal
        public int Duration = 1; // uzunmüddətli təsirlər üçün neçə növbə
    }

    [Serializable]
    public class PendingEffect
    {
        public string CountryCode;
        public Indicator Indicator;
        public float DeltaPerTurn;
        public int StartTurn;
        public int TurnsLeft;
        public string Source;
    }

    [Serializable]
    public class EventOption
    {
        public string Label;
        public string Hint;
        public OptionAction Action;
        public string TargetPersonId;
        public List<Effect> Effects = new List<Effect>();
    }

    [Serializable]
    public class GameEvent
    {
        public string Id;
        public EventKind Kind;
        public int Day;
        public string Title;
        public string Description;
        public List<string> Causes = new List<string>();
        public List<string> Risks = new List<string>();
        public List<string> ParticipantIds = new List<string>();
        public List<EventOption> Options = new List<EventOption>();
        public string PlotId;
        public string InvestigationId;
        public bool Resolved;
        public int ChosenOption = -1;
        public int ExpiresTurn;
    }

    [Serializable]
    public class LogEntry
    {
        public int Day;
        public LogCategory Category;
        public string Title;
        public string Text;
        public string CountryCode;
    }

    [Serializable]
    public class CommandRecord
    {
        public int Turn;
        public string Command;
        public string Arg1;
        public string Arg2;
        public int Value;
    }
}
