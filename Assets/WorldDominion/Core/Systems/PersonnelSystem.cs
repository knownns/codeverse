using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>Dövlət kadrlarının yaradılması və idarə olunması. Rütbə və vəzifə ayrıca idarə olunur.</summary>
    public class PersonnelSystem
    {
        readonly World _w;
        public PersonnelSystem(World w) { _w = w; }

        static readonly Position[] MilitaryPosts =
        {
            Position.ChiefOfGeneralStaff, Position.GroundForcesCommander, Position.AirForceCommander,
            Position.NavyCommander, Position.MilitaryIntelligenceChief, Position.BorderTroopsCommander,
            Position.CapitalGarrisonCommander, Position.CorpsCommander, Position.CorpsCommander,
            Position.CorpsCommander, Position.DivisionCommander, Position.DivisionCommander,
            Position.StaffOfficer, Position.StaffOfficer, Position.None
        };

        static readonly Position[] CivilPosts =
        {
            Position.PrimeMinister, Position.DefenseMinister, Position.InteriorMinister,
            Position.FinanceMinister, Position.ForeignMinister, Position.EconomyMinister,
            Position.JusticeMinister, Position.ChiefOfPresidentialStaff, Position.ProsecutorGeneral
        };

        static readonly Position[] SecurityPosts =
        {
            Position.SecurityChief, Position.CounterintelligenceChief, Position.InternalAffairsChief,
            Position.InformationProtectionChief, Position.SecurityOfficer, Position.SecurityOfficer
        };

        public static bool IsMilitaryPost(Position p) { return (int)p >= 1 && (int)p < 20; }
        public static bool IsCivilPost(Position p) { return (int)p >= 20 && (int)p < 40; }
        public static bool IsSecurityPost(Position p) { return (int)p >= 40; }

        /// <summary>Vəzifənin hərbi rəhbərlikdəki çəkisi (çevriliş gücü üçün).</summary>
        public static int CommandWeight(Position p)
        {
            switch (p)
            {
                case Position.ChiefOfGeneralStaff: return 10;
                case Position.CapitalGarrisonCommander: return 9;
                case Position.GroundForcesCommander: return 8;
                case Position.DefenseMinister: return 7;
                case Position.CorpsCommander: return 6;
                case Position.AirForceCommander: return 5;
                case Position.BorderTroopsCommander: return 5;
                case Position.MilitaryIntelligenceChief: return 5;
                case Position.InteriorMinister: return 5;
                case Position.SecurityChief: return 6;
                case Position.NavyCommander: return 4;
                case Position.DivisionCommander: return 4;
                case Position.CounterintelligenceChief: return 4;
                case Position.StaffOfficer: return 1;
                default: return 0;
            }
        }

        public void GenerateFor(CountryDefinition def)
        {
            int baseLoyalty = 55 + (int)(_w.Player.Get(Indicator.ArmyTrust) - 50) / 3;
            foreach (var pos in MilitaryPosts) Create(def, PersonCategory.Military, pos, baseLoyalty);
            foreach (var pos in CivilPosts) Create(def, PersonCategory.Civil, pos, baseLoyalty + 5);
            foreach (var pos in SecurityPosts) Create(def, PersonCategory.Security, pos, baseLoyalty + 8);

            // Defense minister in many countries is a general
            var dm = _w.Holder(Position.DefenseMinister);
            if (dm != null && _w.Rng.Chance(0.6))
            {
                dm.Category = PersonCategory.Military;
                dm.Rank = Rank.ColonelGeneral;
            }

            GenerateRelations();

            var head = _w.Holder(Position.SecurityChief);
            _w.State.Agency.HeadId = head != null ? head.Id : null;
            _w.State.Agency.Budget = 40 + def.Development / 4;
        }

        /// <summary>Kadr ehtiyatının bərpası: yeni zabit xidmətə qəbul olunur.</summary>
        public Person CreateRecruit(PersonCategory cat)
        {
            var def = _w.PlayerDef;
            var p = Create(def, cat, cat == PersonCategory.Security ? Position.SecurityOfficer : Position.StaffOfficer,
                45 + (int)_w.Player.Get(Indicator.ArmyTrust) / 4);
            foreach (var o in _w.State.Persons)
            {
                if (o == p || !o.IsInService || !_w.Rng.Chance(0.15)) continue;
                int v = _w.Rng.Range(-40, 60);
                p.SetRelation(o.Id, v);
                o.SetRelation(p.Id, v);
            }
            _w.Log(LogCategory.Personnel, "Yeni kadr", _w.TitleOf(p) + " xidmətə qəbul edildi.");
            return p;
        }

        Person Create(CountryDefinition def, PersonCategory cat, Position pos, int baseLoyalty)
        {
            var r = _w.Rng;
            string first, last;
            NameGenerator.Generate(r, def.Code, def.Region, out first, out last);
            int weight = CommandWeight(pos);
            var p = new Person
            {
                Id = _w.NewId("P"),
                FirstName = first,
                LastName = last,
                Citizenship = def.Name,
                CountryCode = def.Code,
                Category = cat,
                Position = pos,
                Status = PersonStatus.Active,
                PortraitSeed = r.Range(1, int.MaxValue),
                Loyalty = r.Trait(baseLoyalty, 45),
                Ambition = r.Trait(45 + weight * 2, 50),
                Leadership = r.Trait(50 + weight * 2, 40),
                Experience = r.Trait(50 + weight * 3, 40),
                Discipline = r.Trait(60, 45),
                Reliability = r.Trait(60, 45),
                Corruption = r.Trait(70 - def.Development / 2, 60),
            };
            p.Leaker = r.Chance(0.06);

            if (cat == PersonCategory.Military)
            {
                p.Rank = weight >= 8 ? Rank.ColonelGeneral
                    : weight >= 5 ? Rank.LieutenantGeneral
                    : weight >= 4 ? Rank.MajorGeneral
                    : pos == Position.None ? Rank.MajorGeneral
                    : Rank.Colonel;
                p.BirthYear = _w.Year - r.Range(44, 63);
            }
            else if (cat == PersonCategory.Security)
            {
                p.Rank = weight >= 6 ? Rank.LieutenantGeneral : weight >= 4 ? Rank.MajorGeneral : Rank.Colonel;
                p.BirthYear = _w.Year - r.Range(40, 60);
            }
            else
            {
                p.Rank = Rank.None;
                p.BirthYear = _w.Year - r.Range(38, 68);
            }

            int years = Math.Max(5, _w.Year - p.BirthYear - 22);
            p.Service.Add(new ServiceEntry(-years * 365, "Dövlət xidmətinə qəbul olunub"));
            if (cat != PersonCategory.Civil)
                p.Service.Add(new ServiceEntry(-years * 180, "Komandanlıq kursunu bitirib"));
            p.Service.Add(new ServiceEntry(-r.Range(60, 1400), Loc.Name(pos) + " vəzifəsinə təyin edilib"));
            if (r.Chance(0.6)) p.Awards.Add(r.Pick(AwardNames));
            if (r.Chance(0.25)) p.Awards.Add(r.Pick(AwardNames));
            if (p.Discipline < 30) p.Warnings.Add(new ServiceEntry(-r.Range(30, 700), "İntizam xəbərdarlığı (arxiv)"));

            _w.State.Persons.Add(p);
            return p;
        }

        public static readonly string[] AwardNames =
        {
            "«Hərbi xidmətlərə görə» medalı", "«Vətənə xidmətə görə» ordeni", "«Şöhrət» ordeni",
            "«Qüsursuz xidmətə görə» medalı", "«Şərəf» ordeni", "Fəxri fərman"
        };

        void GenerateRelations()
        {
            var all = _w.State.Persons;
            for (int i = 0; i < all.Count; i++)
            {
                for (int j = i + 1; j < all.Count; j++)
                {
                    if (!_w.Rng.Chance(0.22)) continue;
                    int v = _w.Rng.Range(-70, 80);
                    all[i].SetRelation(all[j].Id, v);
                    all[j].SetRelation(all[i].Id, v + _w.Rng.Range(-15, 15));
                }
            }
        }

        public List<Person> Related(Person p, int minAbs = 20)
        {
            var r = new List<Person>();
            foreach (var rel in p.Relations)
            {
                if (Math.Abs(rel.Value) < minAbs) continue;
                var o = _w.Person(rel.OtherId);
                if (o != null) r.Add(o);
            }
            return r;
        }

        /// <summary>Etibarlılıq göstəricisi: qurumun qiymətləndirməsi (gizli sədaqəti tam əks etdirmir).</summary>
        public int AssessedReliability(Person p)
        {
            int cap = new SecuritySystem(_w).Capability();
            // Zəif təhlükəsizlik qurumu daha qeyri-dəqiq qiymətləndirir
            int noise = (p.PortraitSeed % 31) - 15;
            float acc = cap / 100f;
            float estimate = p.Reliability * 0.4f + p.Loyalty * 0.6f;
            float shown = estimate * acc + (60 + noise) * (1 - acc);
            shown -= p.Suspicion * 0.3f;
            shown -= p.Warnings.Count * 3;
            return World.Clamp((int)shown);
        }

        public string DisciplineState(Person p)
        {
            int recent = 0;
            foreach (var w in p.Warnings) if (_w.State.Day - w.Day < 365) recent++;
            if (recent >= 3 || p.Discipline < 25) return "Ciddi pozuntular";
            if (recent >= 1 || p.Discipline < 45) return "Qeydlər var";
            if (p.Discipline > 75) return "Nümunəvi";
            return "Qənaətbəxş";
        }

        // ------------------------------------------------------------ əməliyyatlar

        public bool Appoint(Person p, Position pos)
        {
            if (p == null || !p.IsInService) return false;
            if (pos != Position.None && pos != Position.CorpsCommander && pos != Position.DivisionCommander
                && pos != Position.StaffOfficer && pos != Position.SecurityOfficer)
            {
                var current = _w.Holder(pos);
                if (current != null && current != p)
                {
                    current.Position = Position.None;
                    _w.AddService(current, Loc.Name(pos) + " vəzifəsindən ehtiyata keçirilib");
                    current.Loyalty = World.Clamp(current.Loyalty - 12);
                    current.Ambition = World.Clamp(current.Ambition + 5);
                    if (CommandWeight(pos) >= 6) _w.ApplyPlayer(Indicator.MilitaryLeadership, -2);
                }
            }
            var old = p.Position;
            p.Position = pos;
            _w.AddService(p, Loc.Name(pos) + " vəzifəsinə təyin edilib");
            if (CommandWeight(pos) > CommandWeight(old)) p.Loyalty = World.Clamp(p.Loyalty + 8);
            if (pos == Position.SecurityChief) _w.State.Agency.HeadId = p.Id;
            else if (old == Position.SecurityChief && _w.State.Agency.HeadId == p.Id) _w.State.Agency.HeadId = null;
            _w.Log(LogCategory.Personnel, "Təyinat", _w.TitleOf(p) + " — " + Loc.Name(pos));
            _w.Record("appoint", p.Id, pos.ToString());
            return true;
        }

        public bool ChangeRank(Person p, int steps)
        {
            if (p == null || p.Category == PersonCategory.Civil) return false;
            int nr = Math.Max(1, Math.Min((int)Rank.ArmyGeneral, (int)p.Rank + steps));
            if (nr == (int)p.Rank) return false;
            var old = p.Rank;
            p.Rank = (Rank)nr;
            if (steps > 0)
            {
                p.Loyalty = World.Clamp(p.Loyalty + 6 * steps);
                _w.AddService(p, "Rütbəsi artırılıb: " + Loc.Name(p.Rank));
                // Sürətli yüksəliş digər generalların qısqanclığına səbəb olur
                foreach (var o in _w.InService(PersonCategory.Military))
                    if (o != p && o.Rank >= p.Rank && o.Ambition > 60) o.SetRelation(p.Id, o.GetRelation(p.Id) - 8);
            }
            else
            {
                p.Loyalty = World.Clamp(p.Loyalty - 15);
                p.Ambition = World.Clamp(p.Ambition + 5);
                _w.AddService(p, "Rütbəsi aşağı salınıb: " + Loc.Name(p.Rank));
            }
            _w.Log(LogCategory.Personnel, "Rütbə dəyişikliyi", _w.TitleOf(p) + " (" + Loc.Name(old) + " → " + Loc.Name(p.Rank) + ")");
            _w.Record("rank", p.Id, null, steps);
            return true;
        }

        public void Award(Person p, string award)
        {
            p.Awards.Add(award);
            p.Loyalty = World.Clamp(p.Loyalty + 5);
            _w.AddService(p, award + " ilə təltif edilib");
            _w.Log(LogCategory.Personnel, "Təltif", _w.TitleOf(p) + " — " + award);
            _w.Record("award", p.Id, award);
        }

        public void Warn(Person p, string reason)
        {
            p.Warnings.Add(new ServiceEntry(_w.State.Day, reason));
            p.Loyalty = World.Clamp(p.Loyalty - 4);
            p.Discipline = World.Clamp(p.Discipline + 4);
            _w.Log(LogCategory.Personnel, "Xəbərdarlıq", _w.TitleOf(p) + ": " + reason);
            _w.Record("warn", p.Id, reason);
        }

        /// <summary>Vəzifədən azad etmə. Əsassız olarsa ordunun etimadı azalır.</summary>
        public void Dismiss(Person p, bool justified, string reason)
        {
            if (p == null) return;
            int weight = CommandWeight(p.Position);
            p.Position = Position.None;
            p.Status = PersonStatus.Dismissed;
            _w.AddService(p, "Vəzifədən azad edilib: " + reason);
            ReactAllies(p, justified ? -4 : -10);
            if (!justified)
            {
                _w.ApplyPlayer(Indicator.ArmyTrust, -1.5f - weight * 0.4f);
                _w.ApplyPlayer(Indicator.InstitutionPrestige, -1.5f);
            }
            if (p.Category == PersonCategory.Military && p.Leadership > 70)
                _w.ApplyPlayer(Indicator.MilitaryLeadership, -2);
            if (!string.IsNullOrEmpty(p.PlotId)) new CoupSystem(_w).RemoveMember(p, "vəzifədən azad edildi");
            if (_w.State.Agency.HeadId == p.Id) _w.State.Agency.HeadId = null;
            _w.Log(LogCategory.Personnel, "Vəzifədən azad edilmə", _w.TitleOf(p) + " — " + reason);
            _w.Record("dismiss", p.Id, reason);
        }

        public void Retire(Person p, string reason)
        {
            if (p == null) return;
            p.Position = Position.None;
            p.Status = PersonStatus.Retired;
            _w.AddService(p, "Təqaüdə göndərilib: " + reason);
            ReactAllies(p, -3);
            if (!string.IsNullOrEmpty(p.PlotId)) new CoupSystem(_w).RemoveMember(p, "təqaüdə göndərildi");
            if (_w.State.Agency.HeadId == p.Id) _w.State.Agency.HeadId = null;
            _w.Log(LogCategory.Personnel, "Təqaüd", _w.TitleOf(p) + " — " + reason);
            _w.Record("retire", p.Id, reason);
        }

        /// <summary>Şəxsin yaxın tərəfdarlarının reaksiyası.</summary>
        public void ReactAllies(Person p, int loyaltyDelta)
        {
            foreach (var rel in p.Relations)
            {
                if (rel.Value < 40) continue;
                var o = _w.Person(rel.OtherId);
                if (o == null || !o.IsInService) continue;
                o.Loyalty = World.Clamp(o.Loyalty + loyaltyDelta);
            }
        }

        /// <summary>Boş qalmış əsas vəzifələrə ehtiyatdan avtomatik müvəqqəti icraçı təyin edir.</summary>
        public void FillVacancies()
        {
            Position[] key = { Position.GroundForcesCommander, Position.CapitalGarrisonCommander, Position.SecurityChief };
            foreach (var pos in key)
            {
                if (_w.Holder(pos) != null) continue;
                Person best = null;
                foreach (var p in _w.State.Persons)
                {
                    if (!p.IsInService || p.Status == PersonStatus.UnderInvestigation) continue;
                    bool fits = IsSecurityPost(pos) ? p.Category == PersonCategory.Security : p.Category == PersonCategory.Military;
                    if (!fits || CommandWeight(p.Position) >= CommandWeight(pos)) continue;
                    if (best == null || p.Experience + p.Loyalty > best.Experience + best.Loyalty) best = p;
                }
                if (best == null) continue;
                best.Position = pos;
                _w.AddService(best, Loc.Name(pos) + " vəzifəsini müvəqqəti icra edir");
                if (pos == Position.SecurityChief) _w.State.Agency.HeadId = best.Id;
                _w.Log(LogCategory.Personnel, "Müvəqqəti icraçı", _w.TitleOf(best) + " — " + Loc.Name(pos));
            }
        }
    }
}
