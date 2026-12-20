using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// Qayda əsaslı dinamik hadisə generatoru. Hadisələr hazır ssenari deyil:
    /// ölkənin göstəricilərindən, şəxslərin xarakterindən və münasibətlərindən yaranır.
    /// </summary>
    public class EventSystem
    {
        readonly World _w;
        public EventSystem(World w) { _w = w; }

        public const int MaxPending = 4;
        public const int DefaultExpiryTurns = 3;

        public List<GameEvent> Pending()
        {
            return _w.State.Events.FindAll(e => !e.Resolved);
        }

        public bool HasBlockingEvent()
        {
            foreach (var e in _w.State.Events) if (!e.Resolved && e.Kind == EventKind.CoupAttempt) return true;
            return false;
        }

        // ================================================================ generator

        delegate GameEvent Builder();

        public void Generate()
        {
            if (Pending().Count >= MaxPending) return;
            var c = _w.Player;
            var builders = new List<Builder>();
            var weights = new List<float>();

            Add(builders, weights, BuildResignation, 1.0f);
            Add(builders, weights, BuildRemovalDemand, 0.7f);
            Add(builders, weights, BuildDispute, 1.0f);
            Add(builders, weights, BuildCorruption, 1.0f);
            Add(builders, weights, BuildBudget, 0.8f);
            Add(builders, weights, BuildLeak, 0.7f);
            Add(builders, weights, BuildGovernmentCrisis, c.Get(Indicator.Stability) < 45 || c.Get(Indicator.PublicTrust) < 40 ? 2.0f : 0.15f);
            Add(builders, weights, BuildInsubordination, c.Get(Indicator.ArmyTrust) < 50 ? 1.2f : 0.4f);
            Add(builders, weights, BuildPowerStruggle, 0.6f);
            Add(builders, weights, BuildFragmentation, c.Get(Indicator.ArmyTrust) < 35 && c.Get(Indicator.MilitaryLeadership) < 45 ? 1.5f : 0f);
            Add(builders, weights, BuildOfficerPolitics, 0.6f);
            Add(builders, weights, BuildCommandCrisis, _w.Holder(Position.ChiefOfGeneralStaff) == null ? 3f : 0f);

            // Növbə başına 0-2 hadisə; böhran səviyyəsi yüksəldikcə tezlik artır
            double unrest = (100 - c.Get(Indicator.Stability)) / 100.0;
            int attempts = _w.Rng.Chance(0.55 + unrest * 0.3) ? (_w.Rng.Chance(0.25 + unrest * 0.3) ? 2 : 1) : 0;
            for (int a = 0; a < attempts && Pending().Count < MaxPending; a++)
            {
                for (int tries = 0; tries < 4; tries++)
                {
                    int idx = _w.Rng.WeightedIndex(weights);
                    if (idx < 0) return;
                    var ev = builders[idx]();
                    if (ev != null && !RecentlyHappened(ev.Kind)) { Push(ev); break; }
                    weights[idx] = 0; // şərt ödənmədi
                }
            }
        }

        /// <summary>Eyni növ hadisənin tez-tez təkrarlanmasının qarşısını alır (8 həftə).</summary>
        bool RecentlyHappened(EventKind kind)
        {
            var list = _w.State.Events;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (_w.State.Day - list[i].Day >= 56) break;
                if (list[i].Kind == kind) return true;
            }
            return false;
        }

        static void Add(List<Builder> b, List<float> w, Builder f, float weight) { b.Add(f); w.Add(weight); }

        public GameEvent Push(GameEvent e)
        {
            e.Id = _w.NewId("V");
            e.Day = _w.State.Day;
            if (e.ExpiresTurn == 0) e.ExpiresTurn = _w.State.Turn + DefaultExpiryTurns;
            _w.State.Events.Add(e);
            _w.Log(LogCategory.Event, e.Title, e.Description);
            if (_w.State.Events.Count > 400)
            {
                int removeCount = 0;
                for (int i = 0; i < _w.State.Events.Count && _w.State.Events.Count - removeCount > 400; i++)
                    if (_w.State.Events[i].Resolved) removeCount++;
                _w.State.Events.RemoveAll(x => x.Resolved && removeCount-- > 0);
            }
            return e;
        }

        GameEvent New(EventKind kind, string title, string desc)
        {
            return new GameEvent { Kind = kind, Title = title, Description = desc };
        }

        static EventOption Opt(string label, OptionAction action, string target, string hint, params Effect[] fx)
        {
            var o = new EventOption { Label = label, Action = action, TargetPersonId = target, Hint = hint };
            o.Effects.AddRange(fx);
            return o;
        }

        static Effect Fx(Indicator i, float d, int delay = 0, int dur = 1) { return World.Fx(i, d, delay, dur); }

        Person PickPerson(Func<Person, bool> filter, Func<Person, float> weight)
        {
            var list = new List<Person>();
            var w = new List<float>();
            foreach (var p in _w.State.Persons)
            {
                if (!p.IsInService || !filter(p)) continue;
                list.Add(p);
                w.Add(Math.Max(0.01f, weight(p)));
            }
            int i = _w.Rng.WeightedIndex(w);
            return i < 0 ? null : list[i];
        }

        bool BusyInEvent(Person p)
        {
            foreach (var e in _w.State.Events) if (!e.Resolved && e.ParticipantIds.Contains(p.Id)) return true;
            return false;
        }

        // ================================================================ hadisə qurucuları

        GameEvent BuildResignation()
        {
            var p = PickPerson(x => x.Category == PersonCategory.Military && x.Rank >= Rank.MajorGeneral && x.Loyalty < 40 && x.Position != Position.None && !BusyInEvent(x),
                               x => 45 - x.Loyalty);
            if (p == null) return null;
            var e = New(EventKind.GeneralResignation, "Generalın istefa ərizəsi",
                _w.TitleOf(p) + " (" + Loc.Name(p.Position) + ") istefa ərizəsi təqdim etdi.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Hökumətin hərbi siyasətindən narazılıq (sədaqət: " + Loc.TraitWord(p.Loyalty) + ")");
            if (p.Ambition > 60) e.Causes.Add("Şəxsi ambisiyalar və siyasi karyera planları");
            e.Risks.Add("İstefa digər generallar üçün siqnal ola bilər");
            if (p.Leadership > 65) e.Risks.Add("Bölmələrdə nüfuzlu komandirdir — getməsi əsgərlərin əhvalına təsir edər");
            e.Options.Add(Opt("İstefanı qəbul et", OptionAction.AcceptResignation, p.Id, "Vəzifə boşalır",
                Fx(Indicator.MilitaryLeadership, p.Leadership > 65 ? -3 : -1), Fx(Indicator.ArmyTrust, -1)));
            e.Options.Add(Opt("Şəxsi görüşdə qalmağa razı sal", OptionAction.RejectResignation, p.Id, "Sədaqət artar, ambisiyası qalır",
                Fx(Indicator.MilitaryLeadership, 1)));
            e.Options.Add(Opt("Fəxri məsləhətçi vəzifəsinə keçir", OptionAction.ReassignPerson, p.Id, "Komandanlıqdan uzaqlaşır, lakin xidmətdə qalır",
                Fx(Indicator.ArmyTrust, -0.5f)));
            return e;
        }

        GameEvent BuildRemovalDemand()
        {
            var p = PickPerson(x => x.Category == PersonCategory.Military && x.Position != Position.None && (x.Suspicion > 25 || x.Warnings.Count >= 2) && !BusyInEvent(x),
                               x => x.Suspicion + x.Warnings.Count * 10);
            if (p == null) return null;
            var e = New(EventKind.GeneralRemovalDemand, "Generalın vəzifədən uzaqlaşdırılması tələbi",
                "Parlament komissiyası və mətbuat " + _w.TitleOf(p) + " vəzifədən uzaqlaşdırılmasını tələb edir.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Xidməti pozuntular barədə ictimai məlumatlar");
            if (p.Suspicion > 25) e.Causes.Add("Təhlükəsizlik qurumunun hesabatları");
            e.Risks.Add("Əsassız uzaqlaşdırma ordunun etimadını zəiflədər");
            e.Risks.Add("Tələbə məhəl qoyulmaması əhalinin etimadını azaldar");
            e.Options.Add(Opt("Vəzifədən azad et", OptionAction.DismissPerson, p.Id, "İctimai tələb yerinə yetirilir",
                Fx(Indicator.PublicTrust, 2)));
            e.Options.Add(Opt("Rəsmi istintaq başlat", OptionAction.OpenInvestigation, p.Id, "Qanuni yol — nəticə sübutlardan asılıdır",
                Fx(Indicator.InstitutionPrestige, 1)));
            e.Options.Add(Opt("Generalı müdafiə et", OptionAction.None, p.Id, "Ordu dəstəkləyər, cəmiyyət narazı qalar",
                Fx(Indicator.PublicTrust, -2), Fx(Indicator.ArmyTrust, 2)));
            return e;
        }

        bool FindPair(Func<Person, Person, bool> cond, out Person a, out Person b)
        {
            a = null; b = null;
            var mil = _w.InService(PersonCategory.Military);
            int start = mil.Count == 0 ? 0 : _w.Rng.Range(0, mil.Count);
            for (int k = 0; k < mil.Count; k++)
            {
                var x = mil[(start + k) % mil.Count];
                if (BusyInEvent(x)) continue;
                foreach (var y in mil)
                {
                    if (y == x || BusyInEvent(y)) continue;
                    if (cond(x, y)) { a = x; b = y; return true; }
                }
            }
            return false;
        }

        GameEvent BuildDispute()
        {
            Person a, b;
            if (!FindPair((x, y) => x.GetRelation(y.Id) < -40 && PersonnelSystem.CommandWeight(x.Position) >= 4 && PersonnelSystem.CommandWeight(y.Position) >= 4, out a, out b)) return null;
            var e = New(EventKind.LeadershipDispute, "Hərbi rəhbərlikdə mübahisə",
                _w.TitleOf(a) + " və " + _w.TitleOf(b) + " arasında əməliyyat planları üzrə açıq qarşıdurma yaranıb.");
            e.ParticipantIds.Add(a.Id); e.ParticipantIds.Add(b.Id);
            e.Causes.Add("Şəxsi düşmənçilik (münasibət: " + a.GetRelation(b.Id) + ")");
            e.Causes.Add("Səlahiyyət bölgüsünün qeyri-müəyyənliyi");
            e.Risks.Add("Komandanlıq zəncirinin parçalanması");
            e.Options.Add(Opt("Vasitəçilik et", OptionAction.Mediate, a.Id, "Hər iki tərəfin münasibəti yaxşılaşa bilər",
                Fx(Indicator.MilitaryLeadership, 2)));
            e.Options.Add(Opt(a.LastName + " tərəfini tut", OptionAction.PromotePerson, a.Id, b.LastName + " narazı qalacaq",
                Fx(Indicator.MilitaryLeadership, -1)));
            e.Options.Add(Opt(b.LastName + " tərəfini tut", OptionAction.PromotePerson, b.Id, a.LastName + " narazı qalacaq",
                Fx(Indicator.MilitaryLeadership, -1)));
            e.Options.Add(Opt(a.LastName + " başqa vəzifəyə keçir", OptionAction.ReassignPerson, a.Id, "Münaqişə sönür, lakin " + a.LastName + " incikdir",
                Fx(Indicator.ArmyTrust, -0.5f)));
            return e;
        }

        GameEvent BuildCorruption()
        {
            var p = PickPerson(x => (x.Corruption > 55 || x.Suspicion > 30) && !BusyInEvent(x) && new InvestigationSystem(_w).ActiveFor(x) == null,
                               x => x.Corruption / 2f + x.Suspicion);
            if (p == null) return null;
            var e = New(EventKind.CorruptionSuspicion, "Dövlət məmuru korrupsiyada şübhəli bilinir",
                "Jurnalist araşdırması " + _w.TitleOf(p) + " (" + Loc.Name(p.Position) + ") ailəsinə məxsus bahalı əmlak barədə məlumat yayıb.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Bəyan edilmiş gəlirlərlə həyat tərzi arasında uyğunsuzluq");
            e.Risks.Add("Məsələnin ört-basdır edilməsi əhalinin etimadını azaldar");
            e.Risks.Add("İddialar yoxlanılmamışdır — əsassız ola bilər");
            bool truth = p.Corruption > 60;
            e.Options.Add(Opt("İstintaq başlat", OptionAction.OpenInvestigation, p.Id, "Antikorrupsiya qurumu işə cəlb olunur",
                Fx(Indicator.PublicTrust, 1.5f)));
            e.Options.Add(Opt("Daxili xəbərdarlıq et", OptionAction.ReprimandPerson, p.Id, "Səssiz həll",
                Fx(Indicator.PublicTrust, -0.5f)));
            e.Options.Add(Opt("Diqqət yetirmə", OptionAction.None, p.Id, "Riskli: fakt təsdiqlənsə nüfuz zədələnər",
                truth ? Fx(Indicator.PublicTrust, -5, 3, 3) : Fx(Indicator.PublicTrust, -0.5f)));
            return e;
        }

        GameEvent BuildBudget()
        {
            var p = PickPerson(x => (x.Position == Position.DefenseMinister || x.Position == Position.GroundForcesCommander
                                     || x.Position == Position.AirForceCommander || x.Position == Position.ChiefOfGeneralStaff) && !BusyInEvent(x),
                               x => 10 + x.Corruption);
            if (p == null || (p.Corruption < 50 && !_w.Rng.Chance(0.2))) return null;
            var e = New(EventKind.BudgetInvestigation, "Hərbi büdcə ilə bağlı araşdırma",
                "Hesablama Palatası hərbi satınalmalarda ciddi uyğunsuzluqlar aşkarlayıb. Sənədlər " + _w.TitleOf(p) + " tərəfindən imzalanıb.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Bazar qiymətindən yüksək müqavilələr");
            e.Causes.Add("Tender prosedurlarının pozulması");
            e.Risks.Add("Hərbi təchizatın gecikməsi");
            e.Options.Add(Opt("Cinayət istintaqı başlat", OptionAction.OpenInvestigation, p.Id, "Hüquqi araşdırma",
                Fx(Indicator.InstitutionPrestige, 1)));
            e.Options.Add(Opt("Müstəqil audit təyin et", OptionAction.None, p.Id, "Xərc tələb edir, şəffaflıq artır",
                Fx(Indicator.Economy, -1), Fx(Indicator.InstitutionPrestige, 3, 2, 3), Fx(Indicator.PublicTrust, 1)));
            e.Options.Add(Opt("Məsələni bağla", OptionAction.None, p.Id, "Uzunmüddətli nüfuz itkisi",
                Fx(Indicator.InstitutionPrestige, -4, 2, 4)));
            return e;
        }

        GameEvent BuildLeak()
        {
            Person leaker = null;
            foreach (var x in _w.State.Persons) if (x.IsInService && x.Leaker && !BusyInEvent(x)) { leaker = x; break; }
            if (leaker == null && !_w.Rng.Chance(0.25)) return null;
            int cap = new SecuritySystem(_w).Capability();
            // Zəif qurum səhv şəxsi şübhəli göstərə bilər
            Person suspect = leaker != null && _w.Rng.Chance(0.35 + cap / 200.0)
                ? leaker
                : PickPerson(x => x.Position != Position.None && !BusyInEvent(x), x => 1);
            if (suspect == null) return null;
            var e = New(EventKind.InformationLeak, "Məxfi məlumatların sızması",
                "Xarici mətbuatda Baş Qərargahın məxfi sənədlərindən fraqmentlər dərc olunub. Əks-kəşfiyyat ilkin olaraq " + _w.TitleOf(suspect) + " ehtimal olunan mənbə hesab edir.");
            e.ParticipantIds.Add(suspect.Id);
            e.Causes.Add("Sənədlərə giriş nəzarətinin zəifliyi");
            e.Risks.Add("Müttəfiqlərlə münasibətlərin pisləşməsi");
            e.Risks.Add("İlkin versiya səhv ola bilər (qurumun imkanı: " + cap + ")");
            e.Options.Add(Opt("Şübhəli barədə istintaq başlat", OptionAction.OpenInvestigation, suspect.Id, "Sübutlar yoxlanılacaq",
                Fx(Indicator.InternationalRelations, -1)));
            e.Options.Add(Opt("Məxfilik rejimini sərtləşdir", OptionAction.TightenSecurity, null, "Qurumun prioriteti dəyişir",
                Fx(Indicator.InternationalRelations, 1), Fx(Indicator.Economy, -0.5f)));
            e.Options.Add(Opt("Sızmanı rəsmən təkzib et", OptionAction.None, null, "Qısamüddətli sakitlik",
                Fx(Indicator.InternationalRelations, -2), Fx(Indicator.PublicTrust, -1)));
            if (leaker != null) leaker.Suspicion = World.Clamp(leaker.Suspicion + 5);
            return e;
        }

        GameEvent BuildGovernmentCrisis()
        {
            var c = _w.Player;
            if (c.Get(Indicator.Stability) > 55 && c.Get(Indicator.PublicTrust) > 50) return null;
            var pm = _w.Holder(Position.PrimeMinister);
            var e = New(EventKind.GovernmentCrisis, "Hökumət böhranı",
                "Parlamentdə hökumətə etimadsızlıq təşəbbüsü irəli sürülüb, paytaxtda etiraz aksiyaları keçirilir.");
            if (pm != null) e.ParticipantIds.Add(pm.Id);
            e.Causes.Add("Sabitlik: " + c.Get(Indicator.Stability).ToString("0") + ", əhalinin etimadı: " + c.Get(Indicator.PublicTrust).ToString("0"));
            if (c.Get(Indicator.Economy) < 45) e.Causes.Add("İqtisadi çətinliklər");
            e.Risks.Add("Böhranın uzanması ordunun siyasiləşməsinə səbəb ola bilər");
            e.Options.Add(Opt("Kabinetdə islahat apar", OptionAction.CabinetReshuffle, pm != null ? pm.Id : null, "Baş nazir dəyişir",
                Fx(Indicator.GovernmentDurability, -2), Fx(Indicator.PublicTrust, 6, 1, 3), Fx(Indicator.Stability, 4, 1, 3)));
            bool strong = c.Get(Indicator.PublicTrust) > 45;
            e.Options.Add(Opt("Etimad səsverməsinə get", OptionAction.None, null, strong ? "Dəstək kifayət qədər görünür" : "Risklidir",
                Fx(Indicator.GovernmentDurability, strong ? 4 : -6), Fx(Indicator.Stability, strong ? 3 : -3)));
            e.Options.Add(Opt("Sosial güzəştlər paketi elan et", OptionAction.None, null, "İqtisadiyyata yük",
                Fx(Indicator.Economy, -4), Fx(Indicator.Stability, 5), Fx(Indicator.PublicTrust, 3)));
            return e;
        }

        GameEvent BuildInsubordination()
        {
            var p = PickPerson(x => x.Category == PersonCategory.Military && (x.Position == Position.CorpsCommander || x.Position == Position.DivisionCommander
                                    || x.Position == Position.BorderTroopsCommander || x.Position == Position.CapitalGarrisonCommander)
                                    && x.Loyalty < 45 && !BusyInEvent(x),
                               x => 50 - x.Loyalty);
            if (p == null) return null;
            var e = New(EventKind.Insubordination, "Hərbi hissə əmrə tabe olmadı",
                _w.TitleOf(p) + " komandanlığındakı hissə Baş Qərargahın yerdəyişmə əmrini icra etməkdən imtina etdi.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Komandirin hökumətə münasibəti (sədaqət: " + Loc.TraitWord(p.Loyalty) + ")");
            e.Causes.Add("Şəxsi heyətin maddi təminatından narazılıq");
            e.Risks.Add("Presedent digər hissələrə yayıla bilər");
            e.Options.Add(Opt("Komandiri vəzifədən azad et", OptionAction.DismissPerson, p.Id, "Sərt, lakin qanuni",
                Fx(Indicator.ArmyTrust, -1), Fx(Indicator.MilitaryLeadership, 1)));
            e.Options.Add(Opt("İstintaq başlat (əmrə tabe olmama)", OptionAction.OpenInvestigation, p.Id, "Prosedura uyğun",
                Fx(Indicator.InstitutionPrestige, 1)));
            e.Options.Add(Opt("Danışıqlar apar, əmri dəyiş", OptionAction.None, p.Id, "Hökumətin nüfuzu zəifləyər",
                Fx(Indicator.GovernmentDurability, -3), Fx(Indicator.ArmyTrust, 1)));
            return e;
        }

        GameEvent BuildPowerStruggle()
        {
            Person a, b;
            if (!FindPair((x, y) => x.Ambition > 70 && y.Ambition > 70 && x.Rank >= Rank.LieutenantGeneral && y.Rank >= Rank.LieutenantGeneral, out a, out b)) return null;
            var e = New(EventKind.PowerStruggle, "Generallar arasında hakimiyyət mübarizəsi",
                _w.TitleOf(a) + " və " + _w.TitleOf(b) + " Baş Qərargahda təsir uğrunda mübarizə aparır, tərəfdarlar qruplaşır.");
            e.ParticipantIds.Add(a.Id); e.ParticipantIds.Add(b.Id);
            e.Causes.Add("Hər ikisinin yüksək ambisiyası");
            e.Causes.Add("Baş Qərargah rəisi vəzifəsinə gələcək namizədlik");
            e.Risks.Add("Orduda parçalanma, sui-qəsd riski");
            e.Options.Add(Opt(a.LastName + " irəli çək", OptionAction.PromotePerson, a.Id, b.LastName + " ilə gərginlik artar",
                Fx(Indicator.MilitaryLeadership, -1)));
            e.Options.Add(Opt(b.LastName + " irəli çək", OptionAction.PromotePerson, b.Id, a.LastName + " ilə gərginlik artar",
                Fx(Indicator.MilitaryLeadership, -1)));
            e.Options.Add(Opt("Hər ikisini xəbərdar et", OptionAction.ReprimandPerson, a.Id, "Hər ikisinin sədaqəti azalar",
                Fx(Indicator.ArmyTrust, -1), Fx(Indicator.Stability, 1)));
            return e;
        }

        GameEvent BuildFragmentation()
        {
            var e = New(EventKind.ArmyFragmentation, "Orduda parçalanma əlamətləri",
                "Kəşfiyyat bildirir ki, bir neçə hissənin komandirləri Baş Qərargahdan müstəqil hərəkət edir, zabitlər arasında qruplaşmalar yaranır.");
            e.Causes.Add("Ordunun hökumətə etimadı aşağıdır");
            e.Causes.Add("Hərbi rəhbərliyin münasibəti gərgindir");
            e.Risks.Add("Hərbi çevriliş riski kəskin artır");
            e.Options.Add(Opt("Hərbi islahat və maaş artımı", OptionAction.None, null, "Bahalı, lakin uzunmüddətli effektli",
                Fx(Indicator.Economy, -5), Fx(Indicator.ArmyTrust, 12, 1, 4), Fx(Indicator.MilitaryLeadership, 4, 1, 2)));
            e.Options.Add(Opt("Ən az sədaqətli komandirləri təqaüdə göndər", OptionAction.RetirePerson, null, "Sürətli, lakin sərt",
                Fx(Indicator.ArmyTrust, -4), Fx(Indicator.MilitaryLeadership, -3), Fx(Indicator.Stability, 2, 1, 2)));
            e.Options.Add(Opt("Milli birlik müraciəti", OptionAction.AppealToPublic, null, "Əhalinin etimadına əsaslanır",
                Fx(Indicator.PublicTrust, 2), Fx(Indicator.ArmyTrust, _w.Player.Get(Indicator.PublicTrust) > 55 ? 5 : 1)));
            return e;
        }

        GameEvent BuildOfficerPolitics()
        {
            var p = PickPerson(x => x.Category == PersonCategory.Military && x.Ambition > 65 && !BusyInEvent(x), x => x.Ambition - 60);
            if (p == null) return null;
            var e = New(EventKind.OfficerPolitics, "Yüksək rütbəli zabitin siyasi fəaliyyəti",
                _w.TitleOf(p) + " televiziya müsahibəsində hökumətin siyasətini tənqid edib, ordunun 'dövlət işlərində daha fəal rol oynamalı' olduğunu bildirib.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Yüksək ambisiya (" + Loc.TraitWord(p.Ambition) + ")");
            e.Risks.Add("Ordunun siyasiləşməsi qanunla qadağandır — cavabsız qalması presedent yaradar");
            e.Options.Add(Opt("Rəsmi xəbərdarlıq et", OptionAction.ReprimandPerson, p.Id, "Qanuni intizam tədbiri",
                Fx(Indicator.InstitutionPrestige, 1)));
            e.Options.Add(Opt("Vəzifədən azad et", OptionAction.DismissPerson, p.Id, "Sərt mesaj; tərəfdarları narazı qalar",
                Fx(Indicator.Stability, 1), Fx(Indicator.ArmyTrust, -1)));
            e.Options.Add(Opt("Məhəl qoyma", OptionAction.None, p.Id, "Ambisiyaları artacaq",
                Fx(Indicator.GovernmentDurability, -2)));
            return e;
        }

        GameEvent BuildCommandCrisis()
        {
            if (_w.Holder(Position.ChiefOfGeneralStaff) != null) return null;
            var candidates = _w.InService(PersonCategory.Military);
            candidates.Sort((a, b) => (b.Experience + b.Leadership).CompareTo(a.Experience + a.Leadership));
            if (candidates.Count == 0) return null;
            var e = New(EventKind.CommandCrisis, "Komandanlıq böhranı",
                "Baş Qərargah rəisi vəzifəsi boşdur. Ordu idarəetmədə qeyri-müəyyənlik yaşayır.");
            e.Causes.Add("Əsas komandanlıq vəzifəsinin vakant olması");
            e.Risks.Add("Hər həftə hərbi rəhbərliyin münasibəti pisləşir");
            for (int i = 0; i < Math.Min(3, candidates.Count); i++)
            {
                var c = candidates[i];
                e.ParticipantIds.Add(c.Id);
                e.Options.Add(Opt("Təyin et: " + _w.TitleOf(c), OptionAction.PromotePerson, c.Id,
                    "Təcrübə: " + c.Experience + ", liderlik: " + c.Leadership + ", qiymətləndirilən etibarlılıq: " + new PersonnelSystem(_w).AssessedReliability(c),
                    Fx(Indicator.MilitaryLeadership, 3)));
            }
            e.ExpiresTurn = _w.State.Turn + 2;
            return e;
        }

        // ------------------------------------------------------------ xüsusi hadisələr

        public GameEvent PushCoupAttempt(CoupPlot plot)
        {
            var leader = _w.Person(plot.LeaderId);
            var cs = new CoupSystem(_w);
            float r = cs.PlotStrength(plot), l = cs.LoyalStrength(plot);
            var e = New(EventKind.CoupAttempt, "HƏRBİ ÇEVRİLİŞ CƏHDİ",
                _w.TitleOf(leader) + " başçılığı ilə bir qrup hərbçi strateji obyektlərə nəzarəti ələ keçirməyə çalışır və hökumətin istefasını tələb edir.");
            e.PlotId = plot.Id;
            foreach (var id in plot.MemberIds) e.ParticipantIds.Add(id);
            e.Causes.Add("Ordunun etimadı: " + _w.Player.Get(Indicator.ArmyTrust).ToString("0") + ", sabitlik: " + _w.Player.Get(Indicator.Stability).ToString("0"));
            e.Causes.Add("Sui-qəsd iştirakçıları: " + plot.MemberIds.Count + " nəfər");
            e.Risks.Add("Qiyamçıların təxmini gücü: " + r.ToString("0") + ", hökumətə sadiq qüvvələr: " + l.ToString("0"));
            e.Risks.Add("Uğursuzluq halında hökumət devrilir — oyun bitir");
            e.Options.Add(Opt("Sadiq hissələrə müqavimət əmri ver", OptionAction.SuppressCoup, null, "Sadiq qüvvələrin gücü artır; ordu daxilində gərginlik",
                Fx(Indicator.ArmyTrust, -2)));
            e.Options.Add(Opt("Xalqa müraciət et", OptionAction.AppealToPublic, null, "Əhalinin etimadından asılıdır",
                Fx(Indicator.PublicTrust, 1)));
            e.Options.Add(Opt("Danışıqlara başla", OptionAction.NegotiateCoup, null, "Qiyamçıları zəiflədir, hökumətin davamlılığı azalır"));
            e.Options.Add(Opt("İstefa ver", OptionAction.StepDown, null, "Oyun bitir"));
            e.ExpiresTurn = int.MaxValue;
            return Push(e);
        }

        public GameEvent PushFailedRevolt(CoupPlot plot)
        {
            var e = New(EventKind.FailedRevolt, "Uğursuz qiyam",
                "Çevriliş cəhdi dəf edildi. İştirakçılar barəsində istintaq başlanıb. Hadisənin nəticələri barədə ictimaiyyətə nə açıqlanmalıdır?");
            e.PlotId = plot.Id;
            e.Causes.Add("Hökumətə sadiq qüvvələrin üstünlüyü");
            e.Risks.Add("Qisas kampaniyası beynəlxalq tənqidə səbəb ola bilər");
            e.Options.Add(Opt("Tam şəffaf məlumat ver", OptionAction.PublishFindings, null, "Etimad artar",
                Fx(Indicator.PublicTrust, 3), Fx(Indicator.InternationalRelations, 3)));
            e.Options.Add(Opt("Qısa rəsmi bəyanatla kifayətlən", OptionAction.KeepConfidential, null, "Spekulyasiyalar yayılar",
                Fx(Indicator.PublicTrust, -1)));
            return Push(e);
        }

        public GameEvent PushCourtProcess(CourtCase c)
        {
            var e = New(EventKind.CourtProcess, Loc.Name(c.Court) + ": hökm çıxarıldı",
                _w.NameOf(c.DefendantId) + " — " + Loc.Name(c.Charge) + ". Qərar: " + Loc.Name(c.Verdict) + ". " + c.Summary);
            e.ParticipantIds.Add(c.DefendantId);
            e.Causes.Add("İstintaqın hüquqi balı: " + c.EvidenceScore);
            e.Options.Add(Opt("Məlumat qəbul edildi", OptionAction.None, c.DefendantId,
                c.Verdict == Verdict.Guilty ? "Tədbiri «Hərbi Məhkəmə» bölməsində seçin" : ""));
            return Push(e);
        }

        public GameEvent PushIntelAlert(IntelReport r)
        {
            var p = _w.Person(r.PersonId);
            if (p == null) return null;
            var e = New(EventKind.PlotIntelligence, "Əks-kəşfiyyatın təcili hesabatı",
                _w.TitleOf(p) + " barədə: " + r.Text + " Etimad: " + r.Confidence + "%.");
            e.ParticipantIds.Add(p.Id);
            e.Causes.Add("Mövzu: " + Loc.Name(r.Topic));
            e.Risks.Add("Məlumat yanlış ola bilər — əsassız istintaq zərərlidir");
            e.Options.Add(Opt("İstintaq başlat", OptionAction.OpenInvestigation, p.Id, "Qanuni araşdırma"));
            e.Options.Add(Opt("Müşahidəni gücləndir", OptionAction.TightenSecurity, p.Id, "Əlavə məlumat toplanacaq",
                Fx(Indicator.Economy, -0.3f)));
            e.Options.Add(Opt("Hesabatı arxivə göndər", OptionAction.None, p.Id, ""));
            return Push(e);
        }

        public GameEvent PushDisclosure(Investigation inv)
        {
            var e = New(EventKind.InvestigationDisclosure, "İstintaq nəticələrinin açıqlanması",
                _w.NameOf(inv.SuspectId) + " barəsində " + Loc.Name(inv.Type) + " üzrə istintaq yekunlaşdı (" +
                (inv.Outcome == InvestigationOutcome.SentToCourt ? "məhkəməyə göndərildi" : "bağlandı") + "). Nəticələr ictimaiyyətə açıqlansınmı?");
            e.ParticipantIds.Add(inv.SuspectId);
            e.InvestigationId = inv.Id;
            e.Causes.Add("Hüquqi bal: " + Math.Max(0, inv.LegalScore));
            e.Risks.Add("Zəif sübutlarla açıqlama nüfuza zərər verə bilər");
            e.Options.Add(Opt("Nəticələri açıqla", OptionAction.PublishFindings, inv.SuspectId, "Şəffaflıq"));
            e.Options.Add(Opt("Məxfi saxla", OptionAction.KeepConfidential, inv.SuspectId, "Dövlət sirri rejimi",
                Fx(Indicator.PublicTrust, -0.5f)));
            return Push(e);
        }

        // ================================================================ qərarların icrası

        public bool Choose(GameEvent e, int optionIndex)
        {
            if (e == null || e.Resolved || optionIndex < 0 || optionIndex >= e.Options.Count) return false;
            var o = e.Options[optionIndex];
            e.Resolved = true;
            e.ChosenOption = optionIndex;
            _w.ApplyAll(o.Effects, e.Title);
            Execute(e, o);
            _w.Log(LogCategory.Decision, e.Title, "Qərar: " + o.Label);
            _w.Record("event_choice", e.Id, null, optionIndex);
            return true;
        }

        void Execute(GameEvent e, EventOption o)
        {
            var p = _w.Person(o.TargetPersonId);
            var pers = new PersonnelSystem(_w);
            var inv = new InvestigationSystem(_w);
            switch (o.Action)
            {
                case OptionAction.OpenInvestigation:
                    if (p != null) inv.Open(p, CaseFor(e.Kind), e.Title);
                    break;
                case OptionAction.DismissPerson:
                    if (p != null) pers.Dismiss(p, p.Suspicion > 30 || p.Loyalty < 35 || p.Corruption > 60, e.Title);
                    break;
                case OptionAction.AcceptResignation:
                    if (p != null)
                    {
                        p.Status = PersonStatus.Resigned;
                        p.Position = Position.None;
                        _w.AddService(p, "Öz xahişi ilə istefaya göndərilib");
                        if (!string.IsNullOrEmpty(p.PlotId)) new CoupSystem(_w).RemoveMember(p, "istefa verdi");
                        pers.ReactAllies(p, -3);
                        pers.FillVacancies();
                    }
                    break;
                case OptionAction.RejectResignation:
                    if (p != null) { p.Loyalty = World.Clamp(p.Loyalty + 12); _w.AddService(p, "İstefa ərizəsini geri götürüb"); }
                    break;
                case OptionAction.ReassignPerson:
                    if (p != null)
                    {
                        var old = p.Position;
                        p.Position = Position.None;
                        p.Loyalty = World.Clamp(p.Loyalty - 5);
                        _w.AddService(p, Loc.Name(old) + " vəzifəsindən fəxri məsləhətçi vəzifəsinə keçirilib");
                        foreach (var id in e.ParticipantIds)
                        {
                            var other = _w.Person(id);
                            if (other != null && other != p) other.Loyalty = World.Clamp(other.Loyalty + 4);
                        }
                        pers.FillVacancies();
                    }
                    break;
                case OptionAction.Mediate:
                    for (int i = 0; i < e.ParticipantIds.Count; i++)
                    {
                        var a = _w.Person(e.ParticipantIds[i]);
                        if (a == null) continue;
                        a.Loyalty = World.Clamp(a.Loyalty + 3);
                        foreach (var id in e.ParticipantIds)
                            if (id != a.Id) a.SetRelation(id, a.GetRelation(id) + _w.Rng.Range(10, 30));
                    }
                    break;
                case OptionAction.PromotePerson:
                    if (p != null)
                    {
                        if (e.Kind == EventKind.CommandCrisis) pers.Appoint(p, Position.ChiefOfGeneralStaff);
                        else { p.Loyalty = World.Clamp(p.Loyalty + 10); _w.AddService(p, "Prezident tərəfindən dəstəklənib"); }
                        foreach (var id in e.ParticipantIds)
                        {
                            var other = _w.Person(id);
                            if (other == null || other == p) continue;
                            other.Loyalty = World.Clamp(other.Loyalty - 10);
                            other.Ambition = World.Clamp(other.Ambition + 4);
                            other.SetRelation(p.Id, other.GetRelation(p.Id) - 15);
                        }
                    }
                    break;
                case OptionAction.ReprimandPerson:
                    foreach (var id in e.ParticipantIds)
                    {
                        var x = _w.Person(id);
                        if (x != null && x.IsInService) pers.Warn(x, e.Title);
                    }
                    break;
                case OptionAction.CabinetReshuffle:
                    if (p != null)
                    {
                        pers.Retire(p, "hökumət böhranı");
                        Person next = null;
                        foreach (var c in _w.InService(PersonCategory.Civil))
                            if (c != p && (next == null || c.Experience + c.Loyalty > next.Experience + next.Loyalty)) next = c;
                        if (next != null) pers.Appoint(next, Position.PrimeMinister);
                    }
                    break;
                case OptionAction.RetirePerson:
                    var mil = _w.InService(PersonCategory.Military);
                    mil.Sort((a, b) => pers.AssessedReliability(a).CompareTo(pers.AssessedReliability(b)));
                    for (int i = 0; i < Math.Min(2, mil.Count); i++) pers.Retire(mil[i], "orduda nizam-intizamın bərpası");
                    pers.FillVacancies();
                    break;
                case OptionAction.TightenSecurity:
                    if (p != null)
                    {
                        if (!string.IsNullOrEmpty(p.PlotId)) { var pl = _w.Plot(p.PlotId); if (pl != null) pl.Secrecy = World.Clamp(pl.Secrecy - 20); }
                        p.Suspicion = World.Clamp(p.Suspicion + 5);
                    }
                    else new SecuritySystem(_w).SetFocus(AgencyFocus.InformationProtection);
                    break;
                case OptionAction.SuppressCoup:
                case OptionAction.AppealToPublic:
                case OptionAction.NegotiateCoup:
                case OptionAction.StepDown:
                    if (e.Kind == EventKind.CoupAttempt)
                    {
                        var plot = _w.Plot(e.PlotId);
                        if (plot != null && new CoupSystem(_w).Resolve(plot, o.Action)) PushFailedRevolt(plot);
                    }
                    break;
                case OptionAction.PublishFindings:
                    if (!string.IsNullOrEmpty(e.InvestigationId))
                    {
                        var i = _w.Investigation(e.InvestigationId);
                        if (i != null)
                        {
                            i.Published = true;
                            if (i.LegalScore >= 50) { _w.ApplyPlayer(Indicator.PublicTrust, 3); _w.ApplyPlayer(Indicator.InstitutionPrestige, 2); }
                            else if (!i.SuspectActuallyGuilty && i.Outcome == InvestigationOutcome.SentToCourt)
                            { _w.ApplyPlayer(Indicator.InstitutionPrestige, -3); _w.ApplyPlayer(Indicator.ArmyTrust, -1); }
                            else _w.ApplyPlayer(Indicator.PublicTrust, 1);
                        }
                    }
                    break;
            }
        }

        static CaseType CaseFor(EventKind k)
        {
            switch (k)
            {
                case EventKind.CorruptionSuspicion: return CaseType.Corruption;
                case EventKind.BudgetInvestigation: return CaseType.BudgetViolation;
                case EventKind.InformationLeak: return CaseType.InformationLeak;
                case EventKind.Insubordination: return CaseType.Insubordination;
                case EventKind.PlotIntelligence: return CaseType.CoupConspiracy;
                case EventKind.GeneralRemovalDemand: return CaseType.AbuseOfOffice;
            }
            return CaseType.AbuseOfOffice;
        }

        /// <summary>Vaxtı keçmiş hadisələr avtomatik olaraq «tədbir görülmədi» variantı ilə bağlanır.</summary>
        public void ExpireOld()
        {
            foreach (var e in Pending())
            {
                if (e.Kind == EventKind.CoupAttempt || _w.State.Turn < e.ExpiresTurn) continue;
                int idx = e.Options.Count - 1;
                for (int i = 0; i < e.Options.Count; i++)
                    if (e.Options[i].Action == OptionAction.None) { idx = i; }
                if (e.Kind == EventKind.CommandCrisis) idx = 0;
                Choose(e, idx);
                _w.Log(LogCategory.System, "Vaxt bitdi", e.Title + " — qərar gözlənilmədən avtomatik bağlandı.");
            }
        }
    }
}
