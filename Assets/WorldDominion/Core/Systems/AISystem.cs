using System;
using System.Collections.Generic;
using WorldDominion.Core.Data;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;

namespace WorldDominion.Core.Systems
{
    /// <summary>
    /// Qayda əsaslı AI:
    /// 1) Digər ölkələrin daxili vəziyyətini müstəqil idarə edir (abstrakt səviyyədə).
    /// 2) Oyunçunun ölkəsindəki generalların, nazirlərin davranışını xarakterlərinə görə dəyişir.
    /// 3) Oyunçu ölkəsinin göstəricilərinin təbii dinamikasını hesablayır.
    /// </summary>
    public class AISystem
    {
        readonly World _w;
        public AISystem(World w) { _w = w; }

        // ------------------------------------------------------------ dünya

        public void TickWorld()
        {
            foreach (var c in _w.State.Countries)
            {
                if (c.Code == _w.State.PlayerCountryCode) continue;
                var def = WorldCountries.Find(c.Code);
                if (def == null) continue;
                TickCountry(c, def);
            }
        }

        void TickCountry(CountryState c, CountryDefinition def)
        {
            var r = _w.Rng;
            // Struktur balansa doğru dreyf + təsadüfi şoklar
            float econTarget = 30 + def.Development * 0.6f;
            c.Add(Indicator.Economy, (econTarget - c.Get(Indicator.Economy)) * 0.05f + r.Range(-1.5f, 1.5f));
            float stabTarget = c.Get(Indicator.Economy) * 0.4f + c.Get(Indicator.PublicTrust) * 0.3f + c.Get(Indicator.ArmyTrust) * 0.3f;
            c.Add(Indicator.Stability, (stabTarget - c.Get(Indicator.Stability)) * 0.08f + r.Range(-1.2f, 1.2f));
            c.Add(Indicator.PublicTrust, (c.Get(Indicator.Economy) - c.Get(Indicator.PublicTrust)) * 0.03f + r.Range(-1f, 1f));
            c.Add(Indicator.ArmyTrust, (55 - c.Get(Indicator.ArmyTrust)) * 0.02f + r.Range(-1f, 1f));
            c.Add(Indicator.GovernmentDurability, (c.Get(Indicator.Stability) - c.Get(Indicator.GovernmentDurability)) * 0.05f);
            c.Add(Indicator.InternationalRelations, (35 + def.Democracy * 0.4f - c.Get(Indicator.InternationalRelations)) * 0.03f);

            // Nadir böhran şoku
            if (r.Chance(0.004))
            {
                c.Add(Indicator.Stability, -12);
                c.Add(Indicator.Economy, -6);
                c.CrisisLevel = Math.Min(5, c.CrisisLevel + 2);
            }

            // AI hökumətinin qərarı: rejim tipindən asılı reaksiya
            if (c.Get(Indicator.Stability) < 40) c.CrisisLevel = Math.Min(5, c.CrisisLevel + 1);
            else if (c.CrisisLevel > 0 && r.Chance(0.2)) c.CrisisLevel--;

            if (c.CrisisLevel >= 3 && r.Chance(0.2))
            {
                if (def.Democracy < 40)
                {
                    // Sərt rejim: təzyiqlər — qısamüddətli sabitlik, beynəlxalq imic itkisi
                    c.Add(Indicator.Stability, 6);
                    c.Add(Indicator.PublicTrust, -3);
                    c.Add(Indicator.InternationalRelations, -4);
                    if (r.Chance(0.15)) News(def, def.Name + " hökuməti fövqəladə tədbirlər elan etdi", "Hakimiyyət etirazlara qarşı sərt tədbirlər görür.");
                }
                else
                {
                    // Açıq sistem: islahat və ya hökumət dəyişikliyi
                    c.Add(Indicator.Economy, -2);
                    c.Add(Indicator.PublicTrust, 5);
                    c.Add(Indicator.Stability, 3);
                    if (r.Chance(0.25))
                    {
                        c.LeaderName = NameGenerator.LeaderName(r, def.Code, def.Region);
                        c.GovernmentChanges++;
                        c.Add(Indicator.GovernmentDurability, 20);
                        c.CrisisLevel = 1;
                        News(def, def.Name + ": hökumət dəyişdi", "Növbədənkənar seçkilərdən sonra yeni hökumətə " + c.LeaderName + " rəhbərlik edir.");
                    }
                }
            }

            // Hərbi çevriliş riski
            float coupRisk = (40 - c.Get(Indicator.Stability)) / 100f * (45 - c.Get(Indicator.ArmyTrust)) / 100f * (1 - def.Democracy / 120f);
            if (coupRisk > 0 && _w.State.Turn - c.LastCoupTurn > 26 && r.Chance(coupRisk * 0.25))
            {
                bool success = r.Chance(0.45 + (35 - c.Get(Indicator.ArmyTrust)) / 100.0);
                c.LastCoupTurn = _w.State.Turn;
                if (success)
                {
                    c.LeaderName = NameGenerator.LeaderName(r, def.Code, def.Region);
                    c.GovernmentChanges++;
                    c.Set(Indicator.ArmyTrust, 60);
                    c.Add(Indicator.Stability, 10);
                    c.Add(Indicator.InternationalRelations, -15);
                    News(def, def.Name + ": hərbi çevriliş", "Ordu hakimiyyəti ələ keçirdi. Hərbi şuraya " + c.LeaderName + " rəhbərlik edir.");
                    var pdef = _w.PlayerDef;
                    if (pdef != null && pdef.Region == def.Region) _w.ApplyPlayer(Indicator.InternationalRelations, -1);
                }
                else
                {
                    c.Add(Indicator.Stability, -8);
                    c.Add(Indicator.ArmyTrust, -5);
                    News(def, def.Name + ": uğursuz qiyam", "Hərbçilərin bir qrupunun çevriliş cəhdi dəf edildi.");
                }
            }
        }

        void News(CountryDefinition def, string title, string text)
        {
            _w.Log(LogCategory.World, title, text, def.Code);
        }

        // ------------------------------------------------------------ oyunçunun ölkəsi

        public void TickPlayerIndicators()
        {
            var c = _w.Player;
            var def = _w.PlayerDef;
            var r = _w.Rng;
            float econTarget = 30 + def.Development * 0.6f - (_w.State.Agency.Budget - 50) * 0.05f;
            c.Add(Indicator.Economy, (econTarget - c.Get(Indicator.Economy)) * 0.03f + r.Range(-0.6f, 0.6f));
            float stabTarget = c.Get(Indicator.Economy) * 0.3f + c.Get(Indicator.PublicTrust) * 0.25f + c.Get(Indicator.ArmyTrust) * 0.25f + c.Get(Indicator.InstitutionPrestige) * 0.2f;
            c.Add(Indicator.Stability, (stabTarget - c.Get(Indicator.Stability)) * 0.05f);
            c.Add(Indicator.PublicTrust, (c.Get(Indicator.Economy) * 0.5f + c.Get(Indicator.InstitutionPrestige) * 0.5f - c.Get(Indicator.PublicTrust)) * 0.02f);
            c.Add(Indicator.GovernmentDurability, ((c.Get(Indicator.Stability) + c.Get(Indicator.PublicTrust)) / 2 - c.Get(Indicator.GovernmentDurability)) * 0.04f);
            c.Add(Indicator.InternationalRelations, (35 + def.Democracy * 0.4f - c.Get(Indicator.InternationalRelations)) * 0.015f);
            c.Add(Indicator.InstitutionPrestige, (30 + def.Development * 0.3f + def.Democracy * 0.25f - c.Get(Indicator.InstitutionPrestige)) * 0.02f);

            // Ordu və hərbi rəhbərlik: generalların real sədaqətinin ortalaması
            var mil = _w.InService(PersonCategory.Military);
            if (mil.Count > 0)
            {
                float loyalty = 0, weightSum = 0;
                foreach (var p in mil)
                {
                    float wgt = 1 + PersonnelSystem.CommandWeight(p.Position);
                    loyalty += p.Loyalty * wgt;
                    weightSum += wgt;
                }
                loyalty /= weightSum;
                c.Add(Indicator.MilitaryLeadership, (loyalty - c.Get(Indicator.MilitaryLeadership)) * 0.06f);
                c.Add(Indicator.ArmyTrust, (loyalty * 0.5f + c.Get(Indicator.Economy) * 0.2f + c.Get(Indicator.MilitaryLeadership) * 0.3f - c.Get(Indicator.ArmyTrust)) * 0.03f);
            }
            if (_w.Holder(Position.ChiefOfGeneralStaff) == null) c.Add(Indicator.MilitaryLeadership, -1);
        }

        public void TickPersons()
        {
            var c = _w.Player;
            var r = _w.Rng;
            var agency = _w.State.Agency;
            int militaryCount = 0, securityCount = 0;
            var toRetire = new List<Person>();

            foreach (var p in _w.State.Persons)
            {
                if (!p.IsInService) continue;
                if (p.Category == PersonCategory.Military) militaryCount++;
                if (p.Category == PersonCategory.Security) securityCount++;

                float climate = p.Category == PersonCategory.Civil ? c.Get(Indicator.PublicTrust) : c.Get(Indicator.ArmyTrust);
                float target = 30 + climate * 0.35f + p.Reliability * 0.25f - p.Ambition * 0.1f;
                if (p.Status == PersonStatus.UnderInvestigation) target -= 10;
                if (r.Chance(0.5)) p.Loyalty = World.Clamp(p.Loyalty + Math.Sign((int)(target - p.Loyalty)));

                // Ambisiya: yüksək vəzifədə olmayan güclü liderlər daha ambisiyalı olur
                if (p.Leadership > 65 && PersonnelSystem.CommandWeight(p.Position) < 5 && r.Chance(0.12)) p.Ambition = World.Clamp(p.Ambition + 1);
                else if (r.Chance(0.05)) p.Ambition = World.Clamp(p.Ambition + r.Range(-1, 2));

                // Korrupsiya mühiti
                if (agency.Focus == AgencyFocus.AntiCorruption) { if (r.Chance(0.15)) p.Corruption = World.Clamp(p.Corruption - 1); }
                else if (c.Get(Indicator.InstitutionPrestige) < 40 && r.Chance(0.08)) p.Corruption = World.Clamp(p.Corruption + 1);

                if (p.Leaker && agency.Focus == AgencyFocus.InformationProtection && r.Chance(0.05)) p.Leaker = false;
                if (p.Suspicion > 0 && r.Chance(0.2)) p.Suspicion--;

                // Münasibətlərin dinamikası
                if (p.Relations.Count > 0 && r.Chance(0.1))
                {
                    var rel = p.Relations[r.Range(0, p.Relations.Count)];
                    rel.Value = Math.Max(-100, Math.Min(100, rel.Value + r.Range(-5, 6)));
                }

                if (p.Category != PersonCategory.Civil && p.Age(_w.Year) >= 65 && r.Chance(0.03)) toRetire.Add(p);
            }

            var pers = new PersonnelSystem(_w);
            foreach (var p in toRetire) pers.Retire(p, "yaş həddinə çatdığına görə");

            // Kadr ehtiyatı
            if (militaryCount < 12 && r.Chance(0.3)) pers.CreateRecruit(PersonCategory.Military);
            if (securityCount < 4 && r.Chance(0.3)) pers.CreateRecruit(PersonCategory.Security);
            if (toRetire.Count > 0) pers.FillVacancies();
        }
    }
}
