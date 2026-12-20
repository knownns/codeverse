using System;
using System.Collections.Generic;
using System.IO;
using SQLite;
using UnityEngine;
using WorldDominion.Core.Model;

namespace WorldDominion.Runtime.Persistence
{
    // ------------------------------------------------------------------ cədvəllər

    [Table("save_slot")]
    public class SaveSlotRow
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public string Name { get; set; }
        public string CountryCode { get; set; }
        public string SessionId { get; set; }
        public int SchemaVersion { get; set; }
        public int Turn { get; set; }
        public int Day { get; set; }
        public bool GameOver { get; set; }
        public string GameOverReason { get; set; }
        public long RngState { get; set; }
        public int IdCounter { get; set; }
        public bool IsAutosave { get; set; }
        public long SavedUtcTicks { get; set; }
    }

    /// <summary>Strukturlaşdırılmış bölmələr (JSON) — ölkələr, istintaqlar, məhkəmələr və s.</summary>
    [Table("save_section")]
    public class SaveSectionRow
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        [Indexed] public int SlotId { get; set; }
        public string Section { get; set; }
        public string Json { get; set; }
    }

    /// <summary>Şəxsi dosyelər ayrıca sətirlərdə saxlanılır (axtarış və gələcək sinxronizasiya üçün).</summary>
    [Table("person")]
    public class PersonRow
    {
        [PrimaryKey, AutoIncrement] public int RowId { get; set; }
        [Indexed] public int SlotId { get; set; }
        [Indexed] public string PersonId { get; set; }
        public string FullName { get; set; }
        public int Category { get; set; }
        public int Rank { get; set; }
        public int Position { get; set; }
        public int Status { get; set; }
        public string Json { get; set; }
    }

    /// <summary>Hadisələr arxivi (jurnal) — normallaşdırılmış cədvəl.</summary>
    [Table("archive")]
    public class ArchiveRow
    {
        [PrimaryKey, AutoIncrement] public int RowId { get; set; }
        [Indexed] public int SlotId { get; set; }
        public int Seq { get; set; }
        public int Day { get; set; }
        public int Category { get; set; }
        public string Title { get; set; }
        public string Text { get; set; }
        public string CountryCode { get; set; }
    }

    // ------------------------------------------------------------------ JSON sarğıları

    [Serializable] class CountriesWrap { public List<CountryState> Items = new List<CountryState>(); }
    [Serializable] class IntelWrap { public List<IntelReport> Items = new List<IntelReport>(); }
    [Serializable] class InvestigationsWrap { public List<Investigation> Items = new List<Investigation>(); }
    [Serializable] class CourtWrap { public List<CourtCase> Items = new List<CourtCase>(); }
    [Serializable] class PlotsWrap { public List<CoupPlot> Items = new List<CoupPlot>(); }
    [Serializable] class EventsWrap { public List<GameEvent> Items = new List<GameEvent>(); }
    [Serializable] class EffectsWrap { public List<PendingEffect> Items = new List<PendingEffect>(); }
    [Serializable] class CommandsWrap { public List<CommandRecord> Items = new List<CommandRecord>(); }

    /// <summary>SQLite əsaslı Save/Load anbarı.</summary>
    public class SaveRepository : IDisposable
    {
        readonly SQLiteConnection _db;
        public const string AutosaveName = "Avtomatik yadda saxlama";

        public SaveRepository(string path = null)
        {
            if (string.IsNullOrEmpty(path)) path = Path.Combine(Application.persistentDataPath, "world_dominion.db");
            _db = new SQLiteConnection(path);
            _db.CreateTable<SaveSlotRow>();
            _db.CreateTable<SaveSectionRow>();
            _db.CreateTable<PersonRow>();
            _db.CreateTable<ArchiveRow>();
        }

        public void Dispose() { _db.Close(); }

        public List<SaveSlotRow> ListSlots()
        {
            var list = _db.Table<SaveSlotRow>().ToList();
            list.Sort((a, b) => b.SavedUtcTicks.CompareTo(a.SavedUtcTicks));
            return list;
        }

        /// <summary>Vəziyyəti saxlayır. slotId göstərilibsə həmin slotun üzərinə yazılır.</summary>
        public int Save(GameState s, string name, int slotId = 0, bool autosave = false)
        {
            int resultId = 0;
            _db.RunInTransaction(() =>
            {
                if (autosave && slotId == 0)
                {
                    foreach (var existing in _db.Table<SaveSlotRow>().ToList())
                        if (existing.IsAutosave && existing.SessionId == s.SessionId) slotId = existing.Id;
                }

                SaveSlotRow slot = slotId > 0 ? _db.Find<SaveSlotRow>(slotId) : null;
                if (slot == null) slot = new SaveSlotRow();
                slot.Name = name;
                slot.CountryCode = s.PlayerCountryCode;
                slot.SessionId = s.SessionId;
                slot.SchemaVersion = s.SchemaVersion;
                slot.Turn = s.Turn;
                slot.Day = s.Day;
                slot.GameOver = s.GameOver;
                slot.GameOverReason = s.GameOverReason;
                slot.RngState = s.RngState;
                slot.IdCounter = s.IdCounter;
                slot.IsAutosave = autosave;
                slot.SavedUtcTicks = DateTime.UtcNow.Ticks;
                if (slot.Id == 0) _db.Insert(slot); else _db.Update(slot);
                resultId = slot.Id;

                ClearChildren(slot.Id);

                var sections = new List<SaveSectionRow>
                {
                    Section(slot.Id, "countries", new CountriesWrap { Items = s.Countries }),
                    Section(slot.Id, "agency", s.Agency),
                    Section(slot.Id, "intel", new IntelWrap { Items = s.Intel }),
                    Section(slot.Id, "investigations", new InvestigationsWrap { Items = s.Investigations }),
                    Section(slot.Id, "court", new CourtWrap { Items = s.CourtCases }),
                    Section(slot.Id, "plots", new PlotsWrap { Items = s.Plots }),
                    Section(slot.Id, "events", new EventsWrap { Items = s.Events }),
                    Section(slot.Id, "effects", new EffectsWrap { Items = s.PendingEffects }),
                    Section(slot.Id, "commands", new CommandsWrap { Items = s.Commands }),
                };
                _db.InsertAll(sections);

                var persons = new List<PersonRow>(s.Persons.Count);
                foreach (var p in s.Persons)
                {
                    persons.Add(new PersonRow
                    {
                        SlotId = slot.Id,
                        PersonId = p.Id,
                        FullName = p.FullName,
                        Category = (int)p.Category,
                        Rank = (int)p.Rank,
                        Position = (int)p.Position,
                        Status = (int)p.Status,
                        Json = JsonUtility.ToJson(p)
                    });
                }
                _db.InsertAll(persons);

                var archive = new List<ArchiveRow>(s.Log.Count);
                for (int i = 0; i < s.Log.Count; i++)
                {
                    var l = s.Log[i];
                    archive.Add(new ArchiveRow
                    {
                        SlotId = slot.Id, Seq = i, Day = l.Day, Category = (int)l.Category,
                        Title = l.Title, Text = l.Text, CountryCode = l.CountryCode
                    });
                }
                _db.InsertAll(archive);
            });
            return resultId;
        }

        static SaveSectionRow Section(int slotId, string name, object data)
        {
            return new SaveSectionRow { SlotId = slotId, Section = name, Json = JsonUtility.ToJson(data) };
        }

        void ClearChildren(int slotId)
        {
            _db.Execute("DELETE FROM save_section WHERE SlotId = ?", slotId);
            _db.Execute("DELETE FROM person WHERE SlotId = ?", slotId);
            _db.Execute("DELETE FROM archive WHERE SlotId = ?", slotId);
        }

        public GameState Load(int slotId)
        {
            var slot = _db.Find<SaveSlotRow>(slotId);
            if (slot == null) return null;
            var s = new GameState
            {
                SchemaVersion = slot.SchemaVersion,
                SessionId = slot.SessionId,
                PlayerCountryCode = slot.CountryCode,
                Turn = slot.Turn,
                Day = slot.Day,
                GameOver = slot.GameOver,
                GameOverReason = slot.GameOverReason,
                RngState = slot.RngState,
                IdCounter = slot.IdCounter
            };

            var sections = new Dictionary<string, string>();
            foreach (var row in _db.Table<SaveSectionRow>().Where(x => x.SlotId == slotId).ToList())
                sections[row.Section] = row.Json;

            string json;
            if (sections.TryGetValue("countries", out json)) s.Countries = JsonUtility.FromJson<CountriesWrap>(json).Items;
            if (sections.TryGetValue("agency", out json)) s.Agency = JsonUtility.FromJson<SecurityAgency>(json);
            if (sections.TryGetValue("intel", out json)) s.Intel = JsonUtility.FromJson<IntelWrap>(json).Items;
            if (sections.TryGetValue("investigations", out json)) s.Investigations = JsonUtility.FromJson<InvestigationsWrap>(json).Items;
            if (sections.TryGetValue("court", out json)) s.CourtCases = JsonUtility.FromJson<CourtWrap>(json).Items;
            if (sections.TryGetValue("plots", out json)) s.Plots = JsonUtility.FromJson<PlotsWrap>(json).Items;
            if (sections.TryGetValue("events", out json)) s.Events = JsonUtility.FromJson<EventsWrap>(json).Items;
            if (sections.TryGetValue("effects", out json)) s.PendingEffects = JsonUtility.FromJson<EffectsWrap>(json).Items;
            if (sections.TryGetValue("commands", out json)) s.Commands = JsonUtility.FromJson<CommandsWrap>(json).Items;

            s.Persons = new List<Person>();
            foreach (var row in _db.Table<PersonRow>().Where(x => x.SlotId == slotId).ToList())
                s.Persons.Add(JsonUtility.FromJson<Person>(row.Json));

            var archive = _db.Table<ArchiveRow>().Where(x => x.SlotId == slotId).ToList();
            archive.Sort((a, b) => a.Seq.CompareTo(b.Seq));
            s.Log = new List<LogEntry>(archive.Count);
            foreach (var a in archive)
                s.Log.Add(new LogEntry { Day = a.Day, Category = (LogCategory)a.Category, Title = a.Title, Text = a.Text, CountryCode = a.CountryCode });

            return s;
        }

        public void Delete(int slotId)
        {
            _db.RunInTransaction(() =>
            {
                ClearChildren(slotId);
                _db.Delete<SaveSlotRow>(slotId);
            });
        }
    }
}
