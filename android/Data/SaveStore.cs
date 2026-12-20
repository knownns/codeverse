using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using SQLite;
using WorldDominion.Core.Model;

namespace WorldDominion.Android.Data
{
    [Table("save_slot")]
    public class SaveSlotRow
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        public string Name { get; set; }
        public string CountryCode { get; set; }
        public string SessionId { get; set; }
        public int Turn { get; set; }
        public int Day { get; set; }
        public bool GameOver { get; set; }
        public bool IsAutosave { get; set; }
        public long SavedUtcTicks { get; set; }
    }

    /// <summary>Vəziyyətin strukturlaşdırılmış bölmələri (JSON).</summary>
    [Table("save_section")]
    public class SaveSectionRow
    {
        [PrimaryKey, AutoIncrement] public int Id { get; set; }
        [Indexed] public int SlotId { get; set; }
        public string Section { get; set; }
        public string Json { get; set; }
    }

    /// <summary>Şəxsi dosyelər — hər şəxs ayrıca sətir.</summary>
    [Table("person")]
    public class PersonRow
    {
        [PrimaryKey, AutoIncrement] public int RowId { get; set; }
        [Indexed] public int SlotId { get; set; }
        public string PersonId { get; set; }
        public string FullName { get; set; }
        public int Category { get; set; }
        public int Rank { get; set; }
        public int Position { get; set; }
        public int Status { get; set; }
        public string Json { get; set; }
    }

    /// <summary>Hadisələr arxivi.</summary>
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

    /// <summary>SQLite əsaslı Save/Load.</summary>
    public class SaveStore : IDisposable
    {
        public const string AutosaveName = "Avtomatik yadda saxlama";
        static readonly JsonSerializerOptions Json = new JsonSerializerOptions { IncludeFields = true };

        readonly SQLiteConnection _db;

        public SaveStore(string folder)
        {
            string path = Path.Combine(folder, "world_dominion.db");
            _db = new SQLiteConnection(path);
            _db.CreateTable<SaveSlotRow>();
            _db.CreateTable<SaveSectionRow>();
            _db.CreateTable<PersonRow>();
            _db.CreateTable<ArchiveRow>();
        }

        public void Dispose() { _db.Close(); }

        public List<SaveSlotRow> List()
        {
            var list = _db.Table<SaveSlotRow>().ToList();
            list.Sort((a, b) => b.SavedUtcTicks.CompareTo(a.SavedUtcTicks));
            return list;
        }

        public int Save(GameState s, string name, int slotId, bool autosave)
        {
            int result = 0;
            _db.RunInTransaction(() =>
            {
                if (autosave && slotId == 0)
                    foreach (var ex in _db.Table<SaveSlotRow>().ToList())
                        if (ex.IsAutosave && ex.SessionId == s.SessionId) slotId = ex.Id;

                var slot = slotId > 0 ? _db.Find<SaveSlotRow>(slotId) : null;
                if (slot == null) slot = new SaveSlotRow();
                slot.Name = name;
                slot.CountryCode = s.PlayerCountryCode;
                slot.SessionId = s.SessionId;
                slot.Turn = s.Turn;
                slot.Day = s.Day;
                slot.GameOver = s.GameOver;
                slot.IsAutosave = autosave;
                slot.SavedUtcTicks = DateTime.UtcNow.Ticks;
                if (slot.Id == 0) _db.Insert(slot); else _db.Update(slot);
                result = slot.Id;

                _db.Execute("DELETE FROM save_section WHERE SlotId = ?", slot.Id);
                _db.Execute("DELETE FROM person WHERE SlotId = ?", slot.Id);
                _db.Execute("DELETE FROM archive WHERE SlotId = ?", slot.Id);

                // Şəxslər və jurnal ayrıca saxlanılır, qalan vəziyyət bir bölmədə
                var persons = s.Persons;
                var log = s.Log;
                s.Persons = new List<Person>();
                s.Log = new List<LogEntry>();
                string core;
                try { core = JsonSerializer.Serialize(s, Json); }
                finally { s.Persons = persons; s.Log = log; }
                _db.Insert(new SaveSectionRow { SlotId = slot.Id, Section = "state", Json = core });

                var prow = new List<PersonRow>(persons.Count);
                foreach (var p in persons)
                    prow.Add(new PersonRow
                    {
                        SlotId = slot.Id, PersonId = p.Id, FullName = p.FullName, Category = (int)p.Category,
                        Rank = (int)p.Rank, Position = (int)p.Position, Status = (int)p.Status,
                        Json = JsonSerializer.Serialize(p, Json)
                    });
                _db.InsertAll(prow, false);

                var arows = new List<ArchiveRow>(log.Count);
                for (int i = 0; i < log.Count; i++)
                {
                    var l = log[i];
                    arows.Add(new ArchiveRow
                    {
                        SlotId = slot.Id, Seq = i, Day = l.Day, Category = (int)l.Category,
                        Title = l.Title, Text = l.Text, CountryCode = l.CountryCode
                    });
                }
                _db.InsertAll(arows, false);
            });
            return result;
        }

        public GameState Load(int slotId)
        {
            var sec = _db.Table<SaveSectionRow>().Where(x => x.SlotId == slotId).ToList();
            SaveSectionRow stateRow = null;
            foreach (var r in sec) if (r.Section == "state") stateRow = r;
            if (stateRow == null) return null;
            var s = JsonSerializer.Deserialize<GameState>(stateRow.Json, Json);
            s.Persons = new List<Person>();
            foreach (var r in _db.Table<PersonRow>().Where(x => x.SlotId == slotId).ToList())
                s.Persons.Add(JsonSerializer.Deserialize<Person>(r.Json, Json));
            var arch = _db.Table<ArchiveRow>().Where(x => x.SlotId == slotId).ToList();
            arch.Sort((a, b) => a.Seq.CompareTo(b.Seq));
            s.Log = new List<LogEntry>(arch.Count);
            foreach (var a in arch)
                s.Log.Add(new LogEntry { Day = a.Day, Category = (LogCategory)a.Category, Title = a.Title, Text = a.Text, CountryCode = a.CountryCode });
            return s;
        }

        public void Delete(int slotId)
        {
            _db.RunInTransaction(() =>
            {
                _db.Execute("DELETE FROM save_section WHERE SlotId = ?", slotId);
                _db.Execute("DELETE FROM person WHERE SlotId = ?", slotId);
                _db.Execute("DELETE FROM archive WHERE SlotId = ?", slotId);
                _db.Delete<SaveSlotRow>(slotId);
            });
        }
    }
}
