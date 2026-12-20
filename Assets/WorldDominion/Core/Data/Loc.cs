using System;
using WorldDominion.Core.Model;

namespace WorldDominion.Core.Data
{
    /// <summary>Domen terminlərinin Azərbaycan dilində adları.</summary>
    public static class Loc
    {
        public static readonly DateTime StartDate = new DateTime(2026, 1, 1);

        public static string Date(int day)
        {
            var d = StartDate.AddDays(day);
            return d.Day.ToString("00") + " " + Months[d.Month - 1] + " " + d.Year;
        }

        public static int Year(int day) { return StartDate.AddDays(day).Year; }

        static readonly string[] Months =
        {
            "yanvar", "fevral", "mart", "aprel", "may", "iyun",
            "iyul", "avqust", "sentyabr", "oktyabr", "noyabr", "dekabr"
        };

        public static string Name(Indicator i)
        {
            switch (i)
            {
                case Indicator.Stability: return "Siyasi sabitlik";
                case Indicator.ArmyTrust: return "Ordunun etimadı";
                case Indicator.PublicTrust: return "Əhalinin etimadı";
                case Indicator.MilitaryLeadership: return "Hərbi rəhbərliyin münasibəti";
                case Indicator.InstitutionPrestige: return "İnstitutların nüfuzu";
                case Indicator.Economy: return "İqtisadi vəziyyət";
                case Indicator.InternationalRelations: return "Beynəlxalq münasibətlər";
                case Indicator.GovernmentDurability: return "Hökumətin davamlılığı";
            }
            return i.ToString();
        }

        public static string Short(Indicator i)
        {
            switch (i)
            {
                case Indicator.Stability: return "Sabitlik";
                case Indicator.ArmyTrust: return "Ordu";
                case Indicator.PublicTrust: return "Əhali";
                case Indicator.MilitaryLeadership: return "Generallar";
                case Indicator.InstitutionPrestige: return "İnstitut";
                case Indicator.Economy: return "İqtisadiyyat";
                case Indicator.InternationalRelations: return "Xarici";
                case Indicator.GovernmentDurability: return "Hökumət";
            }
            return i.ToString();
        }

        public static string Name(PersonCategory c)
        {
            switch (c)
            {
                case PersonCategory.Military: return "Hərbi";
                case PersonCategory.Civil: return "Mülki";
                case PersonCategory.Security: return "Təhlükəsizlik";
            }
            return c.ToString();
        }

        public static string Name(Rank r)
        {
            switch (r)
            {
                case Rank.None: return "Rütbəsiz";
                case Rank.Lieutenant: return "Leytenant";
                case Rank.SeniorLieutenant: return "Baş leytenant";
                case Rank.Captain: return "Kapitan";
                case Rank.Major: return "Mayor";
                case Rank.LieutenantColonel: return "Polkovnik-leytenant";
                case Rank.Colonel: return "Polkovnik";
                case Rank.MajorGeneral: return "General-mayor";
                case Rank.LieutenantGeneral: return "General-leytenant";
                case Rank.ColonelGeneral: return "General-polkovnik";
                case Rank.ArmyGeneral: return "Ordu generalı";
            }
            return r.ToString();
        }

        public static string Name(Position p)
        {
            switch (p)
            {
                case Position.None: return "Vəzifəsiz (ehtiyat)";
                case Position.ChiefOfGeneralStaff: return "Baş Qərargah rəisi";
                case Position.GroundForcesCommander: return "Quru Qoşunları komandanı";
                case Position.AirForceCommander: return "Hərbi Hava Qüvvələri komandanı";
                case Position.NavyCommander: return "Hərbi Dəniz Qüvvələri komandanı";
                case Position.MilitaryIntelligenceChief: return "Hərbi kəşfiyyat rəisi";
                case Position.BorderTroopsCommander: return "Sərhəd qoşunları komandanı";
                case Position.CorpsCommander: return "Korpus komandiri";
                case Position.DivisionCommander: return "Diviziya komandiri";
                case Position.StaffOfficer: return "Qərargah zabiti";
                case Position.CapitalGarrisonCommander: return "Paytaxt qarnizonunun komandiri";
                case Position.PrimeMinister: return "Baş nazir";
                case Position.DefenseMinister: return "Müdafiə naziri";
                case Position.InteriorMinister: return "Daxili işlər naziri";
                case Position.FinanceMinister: return "Maliyyə naziri";
                case Position.ForeignMinister: return "Xarici işlər naziri";
                case Position.EconomyMinister: return "İqtisadiyyat naziri";
                case Position.JusticeMinister: return "Ədliyyə naziri";
                case Position.ChiefOfPresidentialStaff: return "Prezident Administrasiyasının rəhbəri";
                case Position.ProsecutorGeneral: return "Baş prokuror";
                case Position.SecurityChief: return "Təhlükəsizlik xidmətinin rəisi";
                case Position.CounterintelligenceChief: return "Hərbi əks-kəşfiyyat rəisi";
                case Position.InternalAffairsChief: return "Daxili araşdırmalar idarəsinin rəisi";
                case Position.InformationProtectionChief: return "Məxfi məlumatların mühafizəsi rəisi";
                case Position.SecurityOfficer: return "Təhlükəsizlik əməkdaşı";
            }
            return p.ToString();
        }

        public static string Name(PersonStatus s)
        {
            switch (s)
            {
                case PersonStatus.Active: return "Xidmətdə";
                case PersonStatus.UnderInvestigation: return "İstintaq altında";
                case PersonStatus.Detained: return "Saxlanılıb";
                case PersonStatus.Dismissed: return "Vəzifədən azad edilib";
                case PersonStatus.Retired: return "Təqaüddə";
                case PersonStatus.Resigned: return "İstefada";
                case PersonStatus.Convicted: return "Məhkum edilib";
                case PersonStatus.Fled: return "Ölkədən qaçıb";
            }
            return s.ToString();
        }

        public static string Name(AgencyFocus f)
        {
            switch (f)
            {
                case AgencyFocus.Balanced: return "Balanslı";
                case AgencyFocus.StateSecurity: return "Dövlət təhlükəsizliyi";
                case AgencyFocus.Counterintelligence: return "Hərbi əks-kəşfiyyat";
                case AgencyFocus.InternalInvestigations: return "Daxili araşdırmalar";
                case AgencyFocus.InformationProtection: return "Məxfi məlumatların qorunması";
                case AgencyFocus.AntiCorruption: return "Korrupsiyaya qarşı mübarizə";
            }
            return f.ToString();
        }

        public static string Name(CaseType c)
        {
            switch (c)
            {
                case CaseType.CoupConspiracy: return "Hakimiyyəti zorla ələ keçirməyə sui-qəsd";
                case CaseType.Corruption: return "Korrupsiya";
                case CaseType.BudgetViolation: return "Hərbi büdcə pozuntusu";
                case CaseType.InformationLeak: return "Məxfi məlumatın sızdırılması";
                case CaseType.AbuseOfOffice: return "Vəzifə səlahiyyətlərindən sui-istifadə";
                case CaseType.Insubordination: return "Əmrə tabe olmama";
            }
            return c.ToString();
        }

        public static string Name(InvestigationStage s)
        {
            switch (s)
            {
                case InvestigationStage.Report: return "1. Şübhə haqqında məlumat";
                case InvestigationStage.Preliminary: return "2. İlkin araşdırma";
                case InvestigationStage.EvidenceReview: return "3. Sübutların yoxlanılması";
                case InvestigationStage.Witnesses: return "4. Şahid ifadələri";
                case InvestigationStage.Interrogation: return "5. Dindirmə";
                case InvestigationStage.LegalAssessment: return "6. Hüquqi qiymətləndirmə";
                case InvestigationStage.Conclusion: return "7. Yekunlaşdırma";
                case InvestigationStage.Finished: return "8. Məhkəmə / işin bağlanması";
            }
            return s.ToString();
        }

        public static string Name(EvidenceTopic t)
        {
            switch (t)
            {
                case EvidenceTopic.Finances: return "Maliyyə";
                case EvidenceTopic.Communications: return "Rabitə";
                case EvidenceTopic.Meetings: return "Görüşlər";
                case EvidenceTopic.Documents: return "Sənədlər";
                case EvidenceTopic.Orders: return "Əmrlər";
            }
            return t.ToString();
        }

        public static string Name(EvidenceState s)
        {
            switch (s)
            {
                case EvidenceState.Unchecked: return "Yoxlanılmayıb";
                case EvidenceState.Verified: return "Təsdiqlənib";
                case EvidenceState.Unreliable: return "Etibarsız";
            }
            return s.ToString();
        }

        public static string Name(CourtType c)
        {
            return c == CourtType.Military ? "Hərbi məhkəmə" : "Mülki məhkəmə";
        }

        public static string Name(Verdict v)
        {
            switch (v)
            {
                case Verdict.Pending: return "Baxılır";
                case Verdict.Acquittal: return "Bəraət";
                case Verdict.ChargesDismissed: return "İttiham rədd edildi";
                case Verdict.Guilty: return "Təqsirli bilindi";
            }
            return v.ToString();
        }

        public static string Name(Sanction s)
        {
            switch (s)
            {
                case Sanction.None: return "Seçilməyib";
                case Sanction.Dismissal: return "Vəzifədən azad edilmə";
                case Sanction.Demotion: return "Rütbənin aşağı salınması";
                case Sanction.Retirement: return "Təqaüdə göndərilmə";
                case Sanction.Disciplinary: return "İntizam tədbiri";
                case Sanction.CourtSentence: return "Qanuni məhkəmə cəzası";
            }
            return s.ToString();
        }

        public static string Name(PlotStage s)
        {
            switch (s)
            {
                case PlotStage.Forming: return "Formalaşır";
                case PlotStage.Recruiting: return "Tərəfdar toplanır";
                case PlotStage.Ready: return "Hərəkətə hazırdır";
                case PlotStage.Executed: return "Həyata keçirilib";
                case PlotStage.Exposed: return "İfşa olunub";
                case PlotStage.Abandoned: return "Dağılıb";
            }
            return s.ToString();
        }

        public static string Name(LogCategory c)
        {
            switch (c)
            {
                case LogCategory.Event: return "Hadisə";
                case LogCategory.Decision: return "Qərar";
                case LogCategory.Investigation: return "İstintaq";
                case LogCategory.Court: return "Məhkəmə";
                case LogCategory.Personnel: return "Kadr";
                case LogCategory.Security: return "Təhlükəsizlik";
                case LogCategory.World: return "Dünya";
                case LogCategory.System: return "Sistem";
            }
            return c.ToString();
        }

        public static string Name(QuestionType q)
        {
            switch (q)
            {
                case QuestionType.Alibi: return "Hadisə günü harada idiniz?";
                case QuestionType.Finances: return "Gəlirləriniz və əmlakınız haqqında danışın.";
                case QuestionType.Communications: return "Kimlərlə müntəzəm əlaqə saxlayırsınız?";
                case QuestionType.Meetings: return "Son aylarda hansı qeyri-rəsmi görüşlərdə olmusunuz?";
                case QuestionType.Documents: return "Məxfi sənədlərə çıxışınız necə tənzimlənir?";
                case QuestionType.Orders: return "Son verdiyiniz əmrləri izah edin.";
                case QuestionType.PresentEvidence: return "Sübut təqdim et";
                case QuestionType.OfferCooperation: return "Könüllü ifadə və əməkdaşlıq imkanını izah et";
                case QuestionType.DirectAccusation: return "İttihamı açıq şəkildə bildir";
            }
            return q.ToString();
        }

        public static string Category(LogCategory c) { return Name(c); }

        public static string Signed(float v)
        {
            return (v >= 0 ? "+" : "") + v.ToString("0");
        }

        public static string TraitWord(int v)
        {
            if (v >= 80) return "çox yüksək";
            if (v >= 60) return "yüksək";
            if (v >= 40) return "orta";
            if (v >= 20) return "aşağı";
            return "çox aşağı";
        }
    }
}
