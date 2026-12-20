using System;
using System.Collections.Generic;

namespace WorldDominion.Core.Model
{
    [Serializable]
    public class CountryDefinition
    {
        public string Code;
        public string Name;
        public string Region;
        public float PopulationMillions;
        public int Development; // 0-100
        public int Democracy;   // 0-100, idarəetmə modelinin açıqlığı
    }

    [Serializable]
    public class CountryState
    {
        public string Code;
        public string LeaderName;
        public float[] Values = new float[IndicatorCount];
        public int GovernmentChanges;
        public int LastCoupTurn = -1000;
        public int CrisisLevel; // AI ölkələri üçün abstrakt böhran səviyyəsi

        public const int IndicatorCount = 8;

        public float Get(Indicator i) { return Values[(int)i]; }

        public void Set(Indicator i, float v)
        {
            Values[(int)i] = Math.Max(0f, Math.Min(100f, v));
        }

        public void Add(Indicator i, float delta) { Set(i, Get(i) + delta); }

        public float Average()
        {
            float s = 0;
            for (int i = 0; i < IndicatorCount; i++) s += Values[i];
            return s / IndicatorCount;
        }
    }

    /// <summary>
    /// Oyunun bütün vəziyyəti. Bütün sahələr açıq və seriallaşdırıla biləndir
    /// (Unity JsonUtility, SQLite, gələcəkdə şəbəkə sinxronizasiyası).
    /// </summary>
    [Serializable]
    public class GameState
    {
        public int SchemaVersion = 1;
        public string SessionId;
        public string PlayerCountryCode;
        public int Turn;
        public int Day;          // 2026-01-01-dən keçən günlər
        public bool GameOver;
        public string GameOverReason;
        public long RngState;
        public int IdCounter;

        public List<CountryState> Countries = new List<CountryState>();
        public List<Person> Persons = new List<Person>();
        public SecurityAgency Agency = new SecurityAgency();
        public List<IntelReport> Intel = new List<IntelReport>();
        public List<Investigation> Investigations = new List<Investigation>();
        public List<CourtCase> CourtCases = new List<CourtCase>();
        public List<CoupPlot> Plots = new List<CoupPlot>();
        public List<GameEvent> Events = new List<GameEvent>();
        public List<PendingEffect> PendingEffects = new List<PendingEffect>();
        public List<LogEntry> Log = new List<LogEntry>();
        public List<CommandRecord> Commands = new List<CommandRecord>();
    }
}
