namespace WorldDominion.Core.Model
{
    /// <summary>Dövlət göstəriciləri (0-100).</summary>
    public enum Indicator
    {
        Stability = 0,
        ArmyTrust = 1,
        PublicTrust = 2,
        MilitaryLeadership = 3,
        InstitutionPrestige = 4,
        Economy = 5,
        InternationalRelations = 6,
        GovernmentDurability = 7
    }

    public enum PersonCategory { Military = 0, Civil = 1, Security = 2 }

    /// <summary>Rütbə vəzifədən müstəqildir.</summary>
    public enum Rank
    {
        None = 0,
        Lieutenant = 1,
        SeniorLieutenant = 2,
        Captain = 3,
        Major = 4,
        LieutenantColonel = 5,
        Colonel = 6,
        MajorGeneral = 7,
        LieutenantGeneral = 8,
        ColonelGeneral = 9,
        ArmyGeneral = 10
    }

    public enum Position
    {
        None = 0,
        // Hərbi
        ChiefOfGeneralStaff = 1,
        GroundForcesCommander = 2,
        AirForceCommander = 3,
        NavyCommander = 4,
        MilitaryIntelligenceChief = 5,
        BorderTroopsCommander = 6,
        CorpsCommander = 7,
        DivisionCommander = 8,
        StaffOfficer = 9,
        CapitalGarrisonCommander = 10,
        // Mülki
        PrimeMinister = 20,
        DefenseMinister = 21,
        InteriorMinister = 22,
        FinanceMinister = 23,
        ForeignMinister = 24,
        EconomyMinister = 25,
        JusticeMinister = 26,
        ChiefOfPresidentialStaff = 27,
        ProsecutorGeneral = 28,
        // Təhlükəsizlik
        SecurityChief = 40,
        CounterintelligenceChief = 41,
        InternalAffairsChief = 42,
        InformationProtectionChief = 43,
        SecurityOfficer = 44
    }

    public enum PersonStatus
    {
        Active = 0,
        UnderInvestigation = 1,
        Detained = 2,
        Dismissed = 3,
        Retired = 4,
        Resigned = 5,
        Convicted = 6,
        Fled = 7
    }

    public enum AgencyFocus
    {
        Balanced = 0,
        StateSecurity = 1,
        Counterintelligence = 2,
        InternalInvestigations = 3,
        InformationProtection = 4,
        AntiCorruption = 5
    }

    public enum CaseType
    {
        CoupConspiracy = 0,
        Corruption = 1,
        BudgetViolation = 2,
        InformationLeak = 3,
        AbuseOfOffice = 4,
        Insubordination = 5
    }

    public enum InvestigationStage
    {
        Report = 0,
        Preliminary = 1,
        EvidenceReview = 2,
        Witnesses = 3,
        Interrogation = 4,
        LegalAssessment = 5,
        Conclusion = 6,
        Finished = 7
    }

    public enum InvestigationOutcome { Open = 0, SentToCourt = 1, Closed = 2 }

    public enum EvidenceTopic { Finances = 0, Communications = 1, Meetings = 2, Documents = 3, Orders = 4 }

    public enum EvidenceState { Unchecked = 0, Verified = 1, Unreliable = 2 }

    public enum QuestionType
    {
        Alibi = 0,
        Finances = 1,
        Communications = 2,
        Meetings = 3,
        Documents = 4,
        Orders = 5,
        PresentEvidence = 6,
        OfferCooperation = 7,
        DirectAccusation = 8
    }

    public enum CourtType { Military = 0, Civil = 1 }

    public enum Verdict
    {
        Pending = 0,
        Acquittal = 1,
        ChargesDismissed = 2,
        Guilty = 3
    }

    public enum Sanction
    {
        None = 0,
        Dismissal = 1,
        Demotion = 2,
        Retirement = 3,
        Disciplinary = 4,
        CourtSentence = 5
    }

    public enum PlotStage { Forming = 0, Recruiting = 1, Ready = 2, Executed = 3, Exposed = 4, Abandoned = 5 }

    public enum EventKind
    {
        GeneralResignation = 0,
        GeneralRemovalDemand = 1,
        LeadershipDispute = 2,
        CorruptionSuspicion = 3,
        BudgetInvestigation = 4,
        InformationLeak = 5,
        GovernmentCrisis = 6,
        CoupAttempt = 7,
        FailedRevolt = 8,
        CourtProcess = 9,
        InvestigationDisclosure = 10,
        Insubordination = 11,
        PowerStruggle = 12,
        ArmyFragmentation = 13,
        OfficerPolitics = 14,
        PlotIntelligence = 15,
        WorldNews = 16,
        CommandCrisis = 17
    }

    public enum OptionAction
    {
        None = 0,
        OpenInvestigation = 1,
        DismissPerson = 2,
        AcceptResignation = 3,
        RejectResignation = 4,
        ReassignPerson = 5,
        PublishFindings = 6,
        KeepConfidential = 7,
        SuppressCoup = 8,
        NegotiateCoup = 9,
        AppealToPublic = 10,
        StepDown = 11,
        ReprimandPerson = 12,
        PromotePerson = 13,
        Mediate = 14,
        CabinetReshuffle = 15,
        RetirePerson = 16,
        TightenSecurity = 17
    }

    public enum LogCategory { Event = 0, Decision = 1, Investigation = 2, Court = 3, Personnel = 4, Security = 5, World = 6, System = 7 }
}
