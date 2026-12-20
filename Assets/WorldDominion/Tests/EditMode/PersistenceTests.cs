using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using WorldDominion.Core.Model;
using WorldDominion.Core.Simulation;
using WorldDominion.Runtime.Persistence;

namespace WorldDominion.Tests
{
    /// <summary>SQLite Save/Load testləri (yalnız Unity Test Runner-də işləyir).</summary>
    [TestFixture]
    public class PersistenceTests
    {
        [Test]
        public void SaveAndLoad_RoundTripsFullState()
        {
            string path = Path.Combine(Application.temporaryCachePath, "wd_test_" + Guid.NewGuid().ToString("N") + ".db");
            try
            {
                var s = GameSession.NewGame("AZ", 555);
                var p = s.World.InService(PersonCategory.Military)[0];
                var inv = s.OpenInvestigation(p, CaseType.Corruption, "test");
                s.Investigations.Advance(inv);
                s.Investigations.GatherEvidence(inv);
                for (int i = 0; i < 12; i++)
                {
                    foreach (var e in s.Events.Pending()) s.Choose(e, 0);
                    s.NextTurn();
                }

                int id;
                using (var repo = new SaveRepository(path))
                {
                    id = repo.Save(s.State, "Test", 0, false);
                    Assert.Greater(id, 0);
                    Assert.AreEqual(1, repo.ListSlots().Count);

                    var loaded = repo.Load(id);
                    Assert.IsNotNull(loaded);
                    Assert.AreEqual(s.State.Turn, loaded.Turn);
                    Assert.AreEqual(s.State.Day, loaded.Day);
                    Assert.AreEqual(s.State.RngState, loaded.RngState);
                    Assert.AreEqual(s.State.Persons.Count, loaded.Persons.Count);
                    Assert.AreEqual(s.State.Countries.Count, loaded.Countries.Count);
                    Assert.AreEqual(s.State.Log.Count, loaded.Log.Count);
                    Assert.AreEqual(s.State.Investigations.Count, loaded.Investigations.Count);
                    Assert.AreEqual(inv.Evidence.Count, loaded.Investigations.Find(x => x.Id == inv.Id).Evidence.Count);
                    for (int i = 0; i < CountryState.IndicatorCount; i++)
                        Assert.AreEqual(s.World.Player.Values[i], new World(loaded).Player.Values[i], 0.0001f);

                    // Yüklənmiş oyun eyni şəkildə davam etməlidir (determinizm)
                    var resumed = new GameSession(loaded);
                    foreach (var e in s.Events.Pending()) s.Choose(e, 0);
                    foreach (var e in resumed.Events.Pending()) resumed.Choose(e, 0);
                    s.NextTurn();
                    resumed.NextTurn();
                    Assert.AreEqual(s.State.RngState, resumed.State.RngState);

                    // Üzərinə yazma yeni slot yaratmır
                    repo.Save(s.State, "Test 2", id, false);
                    Assert.AreEqual(1, repo.ListSlots().Count);
                    repo.Delete(id);
                    Assert.AreEqual(0, repo.ListSlots().Count);
                }
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
